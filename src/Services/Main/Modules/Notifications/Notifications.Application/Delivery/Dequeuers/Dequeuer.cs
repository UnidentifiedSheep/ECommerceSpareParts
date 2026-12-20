using System.Runtime.ExceptionServices;
using System.Text.Json;
using Application.Common.Attributes;
using Application.Common.Extensions;
using Application.Common.Interfaces.Persistence;
using Main.Modules.Notifications.Application.Delivery.Options;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using NamedObject.Core.Interfaces;
using Notification.Core.Interfaces.Notification;
using Notification.Core.Interfaces.Recipient;
using Notification.Core.Interfaces.Repositories;
using DeliveryEntity = Main.Entities.Notification.NotificationDelivery;
using NotificationRequest = Notification.Core.NotificationDelivery;
using SendResult = Notification.Core.SendResult;

namespace Main.Modules.Notifications.Application.Delivery.Dequeuers;

public class Dequeuer<TRecipient>(
	string systemName,
	ILogger<Dequeuer<TRecipient>> logger,
	ChannelOptionsBase options,
	IServiceScopeFactory scopeFactory
) : BackgroundService, INamedObject
	where TRecipient : INotificationRecipient
{
	private readonly SemaphoreSlim _wakeUp = new(0, 1);

	public string SystemName { get; } = !string.IsNullOrWhiteSpace(systemName)
		? systemName.Trim()
		: throw new ArgumentException("Channel system name must not be empty.", nameof(systemName));

	protected override async Task ExecuteAsync(CancellationToken stoppingToken)
	{
		while (!stoppingToken.IsCancellationRequested)
		{
			try
			{
				if (await DequeueAsync(stoppingToken))
					continue;
			}
			catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
			{
				break;
			}
			catch (Exception exception)
			{
				logger.LogError(
					exception,
					"Error dequeuing notifications for channel {ChannelSystemName}.",
					SystemName);
			}

			await _wakeUp.WaitAsync(options.DelayBeforeBatch, stoppingToken);
		}
	}

	/// <returns>True when another batch should be attempted without waiting.</returns>
	private async Task<bool> DequeueAsync(CancellationToken cancellationToken)
	{
		await using var scope = scopeFactory.CreateAsyncScope();
		var provider = scope.ServiceProvider;
		var repository = provider.GetRequiredService<INotificationDeliveryRepository>();
		var transactionService = provider.GetRequiredService<IApplicationTransaction>();
		var recipientResolver = provider.GetRequiredService<IRecipientResolver>();
		var definitions = provider.GetRequiredService<INamedObjectRegistry<INotificationDefinition>>();
		var channel = provider
			.GetRequiredService<INamedObjectRegistry<INotificationChannel>>()
			.GetBySystemName(SystemName);

		var (hasNext, processingError) = await transactionService
			.WithSettingsIfIdle(TransactionalAttribute.ReadCommitted(0, 0))
			.ExecuteAsync(
				async (transactionContext, ct) =>
				{
					var batch = await repository
						.GetPendingBatchForUpdateAsync(
							SystemName,
							options.BatchSize,
							ct);

					if (batch.Count == 0) return (HasNext: false, Error: null);

					var userIdsToResolve = batch
						.Where(delivery => delivery.RecipientJson is null)
						.Select(delivery => delivery.Notification.UserId)
						.Distinct()
						.ToArray();
					var recipientsByUser = userIdsToResolve.Length == 0
						? new Dictionary<Guid, TRecipient>()
						: await recipientResolver.ResolveAsync<TRecipient>(userIdsToResolve, ct);

					var error = await ProcessAsync(
						batch,
						recipientsByUser,
						definitions,
						channel,
						ct);

					await transactionContext.UnitOfWork.SaveChangesAsync(ct);

					return (HasNext: await repository.HasNextAsync(SystemName, ct), Error: error);
				},
				cancellationToken);

		if (processingError is not null)
			ExceptionDispatchInfo.Capture(processingError).Throw();

		return hasNext;
	}

	private async Task<Exception?> ProcessAsync(
		IReadOnlyList<DeliveryEntity> deliveries,
		IReadOnlyDictionary<Guid, TRecipient> recipients,
		INamedObjectRegistry<INotificationDefinition> definitions,
		INotificationChannel channel,
		CancellationToken cancellationToken)
	{
		var requests = new List<NotificationRequest>();
		var owners = new List<DeliveryEntity>();
		Exception? processingError = null;

		foreach (var delivery in deliveries)
		{
			cancellationToken.ThrowIfCancellationRequested();
			try
			{
				var notification = definitions
					.GetBySystemName(delivery.Notification.NotificationSystemName)
					.FromEntity(delivery.Notification);
				var destination = delivery.RecipientJson != null
					? JsonSerializer.Deserialize<TRecipient>(delivery.RecipientJson)
					: recipients.GetValueOrDefault(delivery.Notification.UserId);

				if (destination is not null && destination.ChannelSystemName != SystemName)
					throw new InvalidOperationException("Stored recipient does not match delivery channel.");

				if (destination is null)
				{
					RecordFailure(delivery, $"No recipient found for channel '{SystemName}'.");
					continue;
				}

				requests.Add(new NotificationRequest(notification, destination));
				owners.Add(delivery);
			}
			catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
			{
				throw;
			}
			catch (Exception exception)
			{
				processingError ??= exception;
				logger.LogError(
					exception,
					"Unable to prepare notification {NotificationId} for channel {ChannelSystemName}.",
					delivery.NotificationId,
					SystemName);
				RecordFailure(delivery, exception.Message);
			}
		}

		if (requests.Count == 0) return processingError;

		IReadOnlyList<SendResult> results;
		try
		{
			results = await channel.SendBatchAsync(requests, cancellationToken);
			if (results.Count != requests.Count)
				throw new InvalidOperationException(
					$"Channel '{SystemName}' returned {results.Count} results for {requests.Count} deliveries.");
		}
		catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
		{
			throw;
		}
		catch (Exception exception)
		{
			processingError ??= exception;
			logger.LogError(
				exception,
				"Channel {ChannelSystemName} failed to send a batch.",
				SystemName);
			foreach (var delivery in owners.Distinct())
				RecordFailure(delivery, exception.Message);
			return processingError;
		}

		foreach (var group in owners
					.Select((delivery, index) => (delivery, result: results[index]))
					.GroupBy(item => item.delivery))
		{
			var failure = group.FirstOrDefault(item => !item.result.Succeeded).result;
			if (failure is null)
				group.Key.MarkDelivered();
			else
				RecordFailure(group.Key, failure.Error);
		}

		return processingError;
	}

	private void RecordFailure(DeliveryEntity delivery, string? error)
		=> delivery.Fail(
			string.IsNullOrWhiteSpace(error) ? "Notification delivery failed." : error,
			options.MaxAttempts);

	public void SkipDelay()
	{
		try
		{
			_wakeUp.Release();
		}
		catch (SemaphoreFullException)
		{
			// A wake-up is already pending.
		}
	}
}
