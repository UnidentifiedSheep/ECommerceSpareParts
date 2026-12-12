using System.Text.Json;
using Domain.CommonEntities.Job;
using Domain.CommonEnums;
using FluentAssertions;
using Main.Entities.Product;
using Main.Entities.Product.Exceptions;
using Main.Entities.Product.Producer;
using Main.Entities.Product.Product;
using Main.Entities.Product.Stock;
using Main.Entities.Sale.Sale;
using Main.Entities.Storage.Storage;
using Main.Modules.Product.Abstractions;
using Main.Modules.Product.Application.Commands.Products.MergeProducts;
using Main.Modules.Product.Application.Lrts.ProductMerge;
using Main.Modules.Product.Application.Notifications;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NamedObject.Core.Interfaces;
using Persistence.Context;
using Tests.DataBuilders;
using Tests.Extensions;
using Tests.TestContainers.Combined;
using Tests.TestContexts;
using Tests.TestContexts.Sale;
using NotificationEntity = Main.Entities.Notification.Notification;

namespace Tests.ProductMergeTests;

public sealed class ProductMergeLrtTests
	: LrtIntegrationTest<ProductMergeLrt, ProductMergeInputState, ProductMergeState>
{
	private static readonly JsonSerializerOptions ModelOptions = new() { PropertyNameCaseInsensitive = true };

	public ProductMergeLrtTests(CombinedContainerFixture fixture) : base(fixture)
		=> RegisterBasicContext<SaleTestContext>();

	private SaleTestContext Sales => GetContext<SaleTestContext>();

	private IReadOnlyList<Product> Products => GetContext<ProductTestContext>().Products;

	private Guid UserId => GetContext<UserContextTestContext>().SystemUser.Id;

	[Fact]
	public async Task Merge_MovesEverythingToTarget_DeletesSourceAndNotifies()
	{
		var source = Sales.Product;
		var target = Products.First(product => product.Id != source.Id);
		source.SetDescription("Source description");
		target.SetDescription(null);
		await Context.AddAsync(ProductEan.Create(source.Id, "4600000000123"), CancellationToken);
		await Context.SaveChangesAsync(CancellationToken);
		DiscardPendingDomainEvents();

		var saleContents = (await LoadAsync<SaleContent>()).Count(x => x.ProductId == source.Id);
		var storageContents = (await LoadAsync<StorageContent>()).Count(x => x.ProductId == source.Id);
		saleContents.Should().BePositive();
		storageContents.Should().BePositive();

		var command = await Mediator.Send(new MergeProductsCommand(source.Id, target.Id, UserId), CancellationToken);
		var execution = await ExecuteJob(command.JobId);

		execution.ShouldSucceed();
		(await LoadAsync<Product>()).Should().NotContain(x => x.Id == source.Id);
		(await LoadAsync<Product>()).Single(x => x.Id == target.Id).Description.Should().Be("Source description");
		(await LoadAsync<ProductEan>()).Should().Contain(x => x.ProductId == target.Id && x.Ean == "4600000000123");
		(await LoadAsync<SaleContent>()).Should().NotContain(x => x.ProductId == source.Id);
		(await LoadAsync<StorageContent>()).Should().NotContain(x => x.ProductId == source.Id);
		(await LoadAsync<ProductStock>()).Should().NotContain(x => x.ProductId == source.Id);

		var state = execution.State;
		var producers = (await LoadAsync<Producer>()).ToDictionary(x => x.Id, x => x.Name);
		state.Source.Should()
			.BeEquivalentTo(
				new ProductMergeSnapshot
				{
					Sku = source.Sku.Value,
					Name = source.Name.Value,
					Producer = producers[source.ProducerId]
				});
		state.Target.Should()
			.BeEquivalentTo(
				new ProductMergeSnapshot
				{
					Sku = target.Sku.Value,
					Name = target.Name.Value,
					Producer = producers[target.ProducerId]
				});
		state.MergedRows.Keys.Should().BeEquivalentTo(
			Scope.ServiceProvider.GetRequiredService<INamedObjectRegistry<IProductMergeParticipant>>()
				.All
				.Select(participant => participant.SystemName));
		state.MergedRows["eans"].Should().Be(1);
		state.MergedRows["sales"].Should().Be(saleContents);
		state.MergedRows["storageContents"].Should().Be(storageContents);

		var notification = (await LoadNotificationsAsync()).Should().ContainSingle().Subject;
		notification.NotificationSystemName.Should().Be(ProductMergeCompletedNotification.NotificationSystemName);
		var model = JsonSerializer.Deserialize<ProductMergeCompletedNotificationData>(notification.Model, ModelOptions)!;
		model.JobId.Should().Be(command.JobId);
		model.SourceId.Should().Be(source.Id);
		model.SourceSku.Should().Be(source.Sku.Value);
		model.TargetId.Should().Be(target.Id);
	}

	[Fact]
	public async Task Merge_WithoutNotify_DoesNotQueueNotification()
	{
		var (source, target) = await CreatePairAsync();

		var command = await Mediator.Send(new MergeProductsCommand(source.Id, target.Id, null), CancellationToken);
		var execution = await ExecuteJob(command.JobId);

		execution.ShouldSucceed();
		(await LoadAsync<Product>()).Should().NotContain(x => x.Id == source.Id);
		(await LoadNotificationsAsync()).Should().BeEmpty();
	}

	[Fact]
	public async Task ProductDeletedBeforeRun_InterruptsWithoutChangesAndNotifiesFailure()
	{
		var (source, target) = await CreatePairAsync();
		await Context.AddAsync(ProductEan.Create(source.Id, "4600000000456"), CancellationToken);
		await Context.SaveChangesAsync(CancellationToken);
		DiscardPendingDomainEvents();

		var command = await Mediator.Send(new MergeProductsCommand(source.Id, target.Id, UserId), CancellationToken);
		await Context.Set<Product>().Where(x => x.Id == target.Id).ExecuteDeleteAsync(CancellationToken);

		var execution = await ExecuteJob(command.JobId);

		execution.ShouldBeInterrupted();
		execution.Job.ErrorMessage.Should().Contain(target.Id.ToString());
		(await LoadAsync<Product>()).Should().Contain(x => x.Id == source.Id);
		(await LoadAsync<ProductEan>()).Should().Contain(x => x.ProductId == source.Id && x.Ean == "4600000000456");

		var notification = (await LoadNotificationsAsync()).Should().ContainSingle().Subject;
		notification.NotificationSystemName.Should().Be(ProductMergeFailedNotification.NotificationSystemName);
		var model = JsonSerializer.Deserialize<ProductMergeFailedNotificationData>(notification.Model, ModelOptions)!;
		model.JobId.Should().Be(command.JobId);
		model.SourceId.Should().Be(source.Id);
		model.TargetId.Should().Be(target.Id);
		model.Reason.Should().Be(execution.Job.ErrorMessage);
	}

	[Fact]
	public async Task SamePairQueuedTwice_InAnyOrder_IsRejected()
	{
		var (source, target) = await CreatePairAsync();
		await Mediator.Send(new MergeProductsCommand(source.Id, target.Id, null), CancellationToken);

		var act = () => Mediator.Send(new MergeProductsCommand(target.Id, source.Id, null), CancellationToken);

		await act.Should().ThrowAsync<ProductMergeAlreadyQueuedException>();
		(await LoadAsync<Job>())
			.Count(job => job.SystemName == ProductMergeLrt.Name && job.Status == JobStatus.Pending)
			.Should()
			.Be(1);
	}

	[Fact]
	public async Task SameProduct_IsRejected()
	{
		var product = Products[0];

		var act = () => Mediator.Send(new MergeProductsCommand(product.Id, product.Id, null), CancellationToken);

		await act.Should().ThrowAsync<ProductMergeSelfException>();
	}

	[Fact]
	public async Task MissingProduct_IsRejected()
	{
		var act = () => Mediator.Send(new MergeProductsCommand(Products[0].Id, int.MaxValue, null), CancellationToken);

		await act.Should().ThrowAsync<BulkValidation.Core.Exceptions.ValidationException>();
	}

	private async Task<(Product Source, Product Target)> CreatePairAsync()
	{
		var source = await new ProductBuilder(Faker).WithProducerId(Products[0].ProducerId)
			.BuildAndAddToDb(Context, CancellationToken);
		var target = await new ProductBuilder(Faker).WithProducerId(Products[0].ProducerId)
			.BuildAndAddToDb(Context, CancellationToken);
		DiscardPendingDomainEvents();
		return (source, target);
	}

	private Task<List<NotificationEntity>> LoadNotificationsAsync()
		=> LoadAsync<NotificationEntity>(notification => notification.UserId == UserId);

	private async Task<List<T>> LoadAsync<T>(System.Linq.Expressions.Expression<Func<T, bool>>? filter = null)
		where T : class
	{
		using var scope = Sp.CreateScope();
		var query = scope.ServiceProvider.GetRequiredService<UnifiedDbContext>().Set<T>().AsNoTracking();
		return await (filter is null ? query : query.Where(filter)).ToListAsync(CancellationToken);
	}
}
