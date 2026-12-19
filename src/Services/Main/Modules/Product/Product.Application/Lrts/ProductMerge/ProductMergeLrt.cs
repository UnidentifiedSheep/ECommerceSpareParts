using System.Globalization;
using Application.Common.Attributes;
using Application.Common.Exceptions;
using Application.Common.Interfaces;
using Application.Common.Interfaces.Events;
using Application.Common.Interfaces.Persistence;
using Application.Common.Interfaces.Repositories;
using Application.Common.LRT;
using Exceptions.Interfaces;
using Locan.Core.Interfaces;
using Locan.Core.Interfaces.Localizers;
using Main.Entities.Product;
using Main.Entities.Product.DomainEvents.Product;
using Main.Entities.Product.Enums;
using Main.Entities.Product.Exceptions;
using Main.Modules.Product.Abstractions;
using Main.Modules.Product.Application.Interfaces.Persistence;
using Main.Modules.Product.Application.Interfaces.Services;
using Main.Modules.Product.Application.Notifications;
using Main.Modules.Product.Application.Products.Interfaces;
using Microsoft.Extensions.Logging;
using NamedObject.Core.Interfaces;
using Notification.Core.Interfaces.Notification;
using Notification.Core.Recipients;
using ProductEntity = Main.Entities.Product.Product.Product;

namespace Main.Modules.Product.Application.Lrts.ProductMerge;

public class ProductMergeLrt(
	IApplicationTransactionFactory transactions,
	IContextualLocalizer localizer,
	ILocalizer notificationLocalizer,
	ILogger<ProductMergeLrt> logger)
	: LrtBase<ProductMergeInputState, ProductMergeState>(transactions, logger)
{
	public const string Name = nameof(ProductMergeLrt);

	public const string QuotaName = "product-merge";

	public override string SystemName => Name;

	public override string QuotaSystemName => QuotaName;

	public override bool IsUserLaunchable => false;

	public override ILocalizableMessage NameLocalizationMessage => LrtProductMergeNameMessage.Instance;

	public override ILocalizableMessage DescriptionLocalizationMessage
		=> LrtProductMergeDescriptionMessage.Instance;

	protected override ProductMergeState CreateInitialState(ProductMergeInputState inputState) => new();

	protected override Task DoWork(ProductMergeInputState inputState)
		=> ExecuteInTransactionAsync(
			TransactionalAttribute.ReadCommitted(100, 3),
			(context, cancellationToken) => MergeAsync(context, inputState, cancellationToken),
			CancellationToken);

	protected override async Task OnFailedAsync(
		IApplicationTransactionContext context,
		Exception exception,
		CancellationToken cancellationToken)
	{
		if (InputState.NotifyUserId is not { } userId)
			return;

		var culture = ResolveCulture(InputState.Culture);
		var reason = exception switch
		{
			LrtInterruptedException interrupted => interrupted.Reason,
			ILocalizableException localizable => notificationLocalizer.Get(localizable.LocalizableMessage, culture),
			_ => notificationLocalizer.Get(
				new NotificationsProductMergeFailedUnexpectedMessage().WithJobId(JobId.ToString()),
				culture)
		};

		await context.GetRequiredService<INotificationService>()
			.QueueAsync(
				userId,
				new ProductMergeFailedNotification(
					new ProductMergeFailedNotificationData(
						notificationLocalizer,
						culture,
						JobId,
						InputState.SourceId,
						InputState.TargetId,
						reason)),
				[new InAppRecipient(userId)],
				cancellationToken);
	}

	private async Task MergeAsync(
		IApplicationTransactionContext context,
		ProductMergeInputState inputState,
		CancellationToken cancellationToken)
	{
		var (source, target) = await LockAsync(context, inputState, cancellationToken);
		var sourceSnapshot = CreateSnapshot(source);
		var targetSnapshot = CreateSnapshot(target);

		var mergedRows = await MergeParticipantsAsync(context, source.Id, target.Id, cancellationToken);

		if (await context.GetRequiredService<IProductDeletionBlockerResolver>()
				.GetAsync(source.Id, cancellationToken) is { } blocker)
			throw new ProductDeletionNotAllowedException(blocker);

		context.UnitOfWork.Remove(source);

		var events = context.GetRequiredService<IDomainEventScope>();
		events.Add(new ProductUpdatedDomainEvent(target.Id));
		events.Add(new ProductLinkageUpdatedDomainEvent(target.Id));

		await context.UnitOfWork.SaveChangesAsync(cancellationToken);

		await context.GetRequiredService<IProductEventPublisher>()
			.PublishAsync([target.Id], ProductEventParts.All, cancellationToken);

		await QueueCompletedNotificationAsync(context, inputState, source, cancellationToken);

		await SaveStateAsync(
			State with
			{
				Source = sourceSnapshot,
				Target = targetSnapshot,
				MergedRows = mergedRows
			});

		await context.UnitOfWork.SaveChangesAsync(cancellationToken);
	}

	private async Task<(ProductEntity Source, ProductEntity Target)> LockAsync(
		IApplicationTransactionContext context,
		ProductMergeInputState inputState,
		CancellationToken cancellationToken)
	{
		var ids = new[] { inputState.SourceId, inputState.TargetId };
		var products = await context.GetRequiredService<IProductRepository>()
			.ListAsync(
				Criteria<ProductEntity>.New()
					.Where(product => ids.Contains(product.Id))
					.Include(product => product.Producer)
					.OrderByAsc(product => product.Id)
					.Track()
					.ForUpdate()
					.Build(),
				cancellationToken);

		var source = products.FirstOrDefault(product => product.Id == inputState.SourceId);
		if (source is null)
			Interrupt(NotFound(inputState.SourceId));

		var target = products.FirstOrDefault(product => product.Id == inputState.TargetId);
		if (target is null)
			Interrupt(NotFound(inputState.TargetId));

		return (source!, target!);
	}

	private static ProductMergeSnapshot CreateSnapshot(ProductEntity product)
		=> new()
		{
			Sku = product.Sku.Value,
			Name = product.Name.Value,
			Producer = product.Producer.Name
		};

	private static async Task<Dictionary<string, int>> MergeParticipantsAsync(
		IApplicationTransactionContext context,
		int sourceId,
		int targetId,
		CancellationToken cancellationToken)
	{
		var mergedRows = new Dictionary<string, int>();
		var participants = context
			.GetRequiredService<INamedObjectRegistry<IProductMergeParticipant>>()
			.All
			.OrderBy(participant => participant.Order);

		foreach (var participant in participants)
		{
			mergedRows[participant.SystemName] = await participant.CountAsync(sourceId, cancellationToken);
			await participant.MergeAsync(sourceId, targetId, cancellationToken);
		}

		return mergedRows;
	}

	private async Task QueueCompletedNotificationAsync(
		IApplicationTransactionContext context,
		ProductMergeInputState inputState,
		ProductEntity source,
		CancellationToken cancellationToken)
	{
		if (inputState.NotifyUserId is not { } userId)
			return;

		await context.GetRequiredService<INotificationService>()
			.QueueAsync(
				userId,
				new ProductMergeCompletedNotification(
					new ProductMergeCompletedNotificationData(
						notificationLocalizer,
						ResolveCulture(inputState.Culture),
						JobId,
						source.Id,
						source.Sku.Value,
						inputState.TargetId)),
				[new InAppRecipient(userId)],
				cancellationToken);
	}

	private string NotFound(int productId)
		=> localizer.Get(new LrtProductMergeProductNotFoundMessage().WithProductId(productId));

	private static CultureInfo ResolveCulture(string? culture)
	{
		if (string.IsNullOrWhiteSpace(culture)) return CultureInfo.CurrentUICulture;
		try
		{
			return CultureInfo.GetCultureInfo(culture);
		}
		catch (CultureNotFoundException)
		{
		}

		return CultureInfo.CurrentUICulture;
	}
}
