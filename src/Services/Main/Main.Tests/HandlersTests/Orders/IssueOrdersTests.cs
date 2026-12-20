using Application.Common.Models;
using Enums;
using Exceptions;
using FluentAssertions;
using FluentValidation.TestHelper;
using Main.Entities;
using Main.Entities.Auth;
using Main.Entities.Order.Enums.Orders;
using Main.Entities.Order.Exceptions;
using Main.Entities.Order.Order;
using DomainOrder = Main.Entities.Order.Order.Order;
using Main.Entities.Product.Stock;
using Main.Entities.Sale.Sale;
using Main.Entities.Storage.Enums;
using Main.Modules.Order.Application.Commands.Orders.IssueOrders;
using Main.Modules.Order.Application.Orders.Dtos;
using Main.Modules.Order.Application.Queries.Orders;
using Main.Modules.Sale.Abstractions.Models;
using Main.Modules.Sale.Application.Commands.Sales;
using Main.Modules.Sale.Application.Commands.Sales.EditSale;
using Main.Modules.Sale.Application.Dtos.Sale;
using Main.Modules.Sale.Application.Queries.Sales;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Security.Core.Interfaces;
using Tests.Abstractions.Test;
using Tests.DataBuilders.Storage;
using Tests.Extensions;
using Tests.Stubs;
using Tests.TestContainers.Combined;
using Tests.TestContexts;
using Tests.TestContexts.Currency;
using Tests.TestContexts.Order;
using Tests.TestContexts.Storage;

namespace Tests.HandlersTests.Orders;

public class IssueOrdersTests : IntegrationTest
{
	public IssueOrdersTests(CombinedContainerFixture fixture) : base(fixture)
	{
		RegisterBasicContext<OrderTestContext>();
		RegisterBasicContext<StorageTestContext>();
		RegisterBasicContext<CurrencyRatesTestContext>();
	}

	private OrderTestContext Orders => GetContext<OrderTestContext>();

	private string Warehouse
		=> GetContext<StorageTestContext>().Storages.First(x => x.Type == StorageType.Warehouse).Code;

	[Fact]
	public async Task PartialIssue_CreatesSaleByOrderPriceAndKeepsOrderConfirmed()
	{
		var order = Orders.ConfirmedOrder;
		var item = order.Items[0];
		await SeedStockAsync(item.ProductId, 10);

		var result = await IssueAsync(order, item, 1);

		var sale = await Context.Set<Sale>()
			.AsNoTracking()
			.Include(x => x.Contents)
			.SingleAsync(x => x.Id == result.SaleId, CancellationToken);
		sale.UserId.Should().Be(Orders.OtherUser.Id);
		sale.OrganizationId.Should().Be(order.OrganizationId);
		sale.CurrencyId.Should().Be(order.CurrencyId);
		var content = sale.Contents.Should().ContainSingle().Subject;
		content.ProductId.Should().Be(item.ProductId);
		content.Count.Should().Be(1);
		content.OriginalPrice.Should().Be(80m);
		content.DiscountedPrice.Should().Be(80m);

		var saved = await LoadOrderAsync(order.Id);
		saved.Status.Should().Be(OrderStatus.Confirmed);
		saved.FulfillmentStatus.Should().Be(OrderFulfillmentStatus.Partial);
		saved.Items[0].Fulfillments.Should().ContainSingle()
			.Which.Should().Match<OrderFulfillment>(x => x.SaleContentId == content.Id && x.Quantity == 1);
	}

	[Fact]
	public async Task FullIssue_CompletesOrder()
	{
		var order = Orders.ConfirmedOrder;
		var item = order.Items[0];
		await SeedStockAsync(item.ProductId, 10);

		await IssueAsync(order, item, item.Count);

		var saved = await LoadOrderAsync(order.Id);
		saved.Status.Should().Be(OrderStatus.Completed);
		saved.FulfillmentStatus.Should().Be(OrderFulfillmentStatus.Full);
	}

	[Fact]
	public async Task IssueAboveRemaining_IsRejectedWithoutSale()
	{
		var order = Orders.ConfirmedOrder;
		var item = order.Items[0];
		await SeedStockAsync(item.ProductId, 10);

		await Assert.ThrowsAsync<InvalidInputException>(() => IssueAsync(order, item, item.Count + 1));

		(await Context.Set<Sale>().AnyAsync(CancellationToken)).Should().BeFalse();
	}

	[Fact]
	public async Task SecondIssue_InFreshScope_SeesPreviousIssue()
	{
		var order = Orders.ConfirmedOrder;
		var item = order.Items[0];
		await SeedStockAsync(item.ProductId, 10);
		await IssueAsync(order, item, item.Count - 1);
		var rowVersion = (await LoadOrderAsync(order.Id)).RowVersion;
		using var scope = Sp.CreateScope();

		await Assert.ThrowsAsync<InvalidInputException>(() => scope.ServiceProvider
			.GetRequiredService<IMediator>()
			.Send(
				Command(order.OrganizationId, [Issue(order, (item, 2)) with { RowVersion = rowVersion }]),
				CancellationToken));
	}

	[Fact]
	public async Task UnknownBuyer_IsRejectedBySaleValidation()
	{
		var order = Orders.ConfirmedOrder;
		await SeedStockAsync(order.Items[0].ProductId, 10);

		await Assert.ThrowsAsync<DbValidationException>(() => Mediator.Send(
			Command(order, order.Items[0], 1) with { BuyerUserId = Guid.NewGuid() },
			CancellationToken));

		(await LoadOrderAsync(order.Id)).Items[0].Fulfillments.Should().BeEmpty();
	}

	[Fact]
	public async Task DecreasingIssuedSaleLine_ReturnsPartially()
	{
		var order = Orders.ConfirmedOrder;
		var item = order.Items[0];
		await SeedStockAsync(item.ProductId, 10);
		var result = await IssueAsync(order, item, 2);

		await EditIssuedLineAsync(result.SaleId, count: 1);

		(await LoadSaleAsync(result.SaleId)).Contents.Single().Count.Should().Be(1);
		(await LoadOrderAsync(order.Id)).Items[0].Fulfillments.Single().Quantity.Should().Be(1);
	}

	[Fact]
	public async Task IncreasingIssuedSaleLine_WithinRemaining_IssuesMoreAndCompletesOrder()
	{
		var order = Orders.ConfirmedOrder;
		var item = order.Items[0];
		await SeedStockAsync(item.ProductId, 10);
		var result = await IssueAsync(order, item, 2);

		await EditIssuedLineAsync(result.SaleId, count: item.Count);

		var saved = await LoadOrderAsync(order.Id);
		saved.Items[0].Fulfillments.Single().Quantity.Should().Be(item.Count);
		saved.Status.Should().Be(OrderStatus.Completed);
	}

	[Fact]
	public async Task IncreasingIssuedSaleLine_AboveRemaining_IsRejected()
	{
		var order = Orders.ConfirmedOrder;
		var item = order.Items[0];
		await SeedStockAsync(item.ProductId, 10);
		var result = await IssueAsync(order, item, 2);

		await Assert.ThrowsAsync<InvalidInputException>(() => EditIssuedLineAsync(result.SaleId, count: item.Count + 1));

		(await LoadSaleAsync(result.SaleId)).Contents.Single().Count.Should().Be(2);
	}

	[Fact]
	public async Task ChangingIssuedSaleLinePrice_IsRejected()
	{
		var order = Orders.ConfirmedOrder;
		var item = order.Items[0];
		await SeedStockAsync(item.ProductId, 10);
		var result = await IssueAsync(order, item, 2);

		await Assert.ThrowsAsync<InvalidInputException>(() => EditIssuedLineAsync(result.SaleId, price: 99m));
	}

	[Fact]
	public async Task DeletingSale_ReturnsIssueAndReopensOrder()
	{
		var order = Orders.ConfirmedOrder;
		var item = order.Items[0];
		await SeedStockAsync(item.ProductId, 10);
		var result = await IssueAsync(order, item, item.Count);
		var sale = await LoadSaleAsync(result.SaleId);

		await Mediator.Send(new DeleteSaleCommand(sale.Id, sale.RowVersion), CancellationToken);

		var saved = await LoadOrderAsync(order.Id);
		saved.Status.Should().Be(OrderStatus.Confirmed);
		saved.FulfillmentStatus.Should().Be(OrderFulfillmentStatus.None);
		saved.Items[0].Fulfillments.Should().BeEmpty();
	}

	[Fact]
	public async Task IssuedItem_IsExposedThroughItemsAndFulfillments()
	{
		var order = Orders.ConfirmedOrder;
		var item = order.Items[0];
		await SeedStockAsync(item.ProductId, 10);
		var result = await IssueAsync(order, item, 2);
		var saleContentId = (await LoadSaleAsync(result.SaleId)).Contents.Single().Id;
		GrantReadPermission(PermissionCodes.ORDERS_GET);

		var items = await Mediator.Send(new GetOrderItemsByOrderIdsQuery(order.Id), CancellationToken);
		var fulfillments = await Mediator.Send(
			GetFulfillmentsQuery.ForItems([item.Id]),
			CancellationToken);
		var contents = await Mediator.Send(
			new GetSaleContentsByContentIdsQuery([saleContentId]),
			CancellationToken);

		var dto = items.Items[order.Id].Single();
		dto.IssuedQuantity.Should().Be(2);
		dto.RemainingQuantity.Should().Be(item.Count - 2);
		dto.EffectivePrice.Should().Be(80m);
		dto.TotalPrice.Should().Be(80m * item.Count);
		fulfillments.Fulfillments
			.Should()
			.ContainSingle()
			.Which.Should()
			.Match<OrderFulfillmentDto>(x => x.SaleContentId == saleContentId && x.Quantity == 2);
		contents.Contents[saleContentId].SaleId.Should().Be(result.SaleId);
	}

	[Fact]
	public async Task OwnPermission_HidesFulfillmentsOfOtherUsersOrders()
	{
		var order = Orders.ConfirmedOrder;
		var item = order.Items[0];
		await SeedStockAsync(item.ProductId, 10);
		await IssueAsync(order, item, 1);
		GrantReadPermission(PermissionCodes.ORDERS_GET_OWN);

		var fulfillments = await Mediator.Send(
			GetFulfillmentsQuery.ForItems([item.Id]),
			CancellationToken);

		fulfillments.Fulfillments.Should().BeEmpty();
	}

	[Fact]
	public async Task TwoOrders_AreIssuedInOneSale()
	{
		var first = Orders.ConfirmedOrder;
		var firstItem = first.Items[0];
		var second = await CreateConfirmedOrderAsync(firstItem.ProductId, first.CurrencyId);
		await SeedStockAsync(firstItem.ProductId, 10);

		var result = await Mediator.Send(
			Command(first.OrganizationId, [Issue(first, (firstItem, 1)), Issue(second, (second.Items[0], 2))]),
			CancellationToken);

		(await LoadSaleAsync(result.SaleId)).Contents.Should().HaveCount(2);
		(await LoadOrderAsync(first.Id)).Items[0].Fulfillments.Single().Quantity.Should().Be(1);
		var saved = await LoadOrderAsync(second.Id);
		saved.Items[0].Fulfillments.Single().Quantity.Should().Be(2);
		saved.Status.Should().Be(OrderStatus.Completed);
	}

	[Fact]
	public async Task ExtraLines_AreAddedToTheSameSaleWithoutFulfillments()
	{
		var order = Orders.ConfirmedOrder;
		var item = order.Items[0];
		var extraProduct = Orders.ManualOrder.Items[0].ProductId;
		await SeedStockAsync(item.ProductId, 10);
		await SeedStockAsync(extraProduct, 10);

		var result = await Mediator.Send(
			Command(
				order.OrganizationId,
				[Issue(order, (item, 1))],
				new NewSaleContentDto { ProductId = extraProduct, Count = 3, OriginalPrice = 15m, DiscountedPrice = 12m }),
			CancellationToken);

		var sale = await LoadSaleAsync(result.SaleId);
		sale.Contents.Should().HaveCount(2);
		sale.Contents.Should().ContainSingle(content => content.ProductId == extraProduct && content.Count == 3);
		(await LoadOrderAsync(order.Id)).Items[0].Fulfillments.Should().ContainSingle();
	}

	[Fact]
	public async Task IssuedItemComment_IsCopiedToSaleContent()
	{
		var order = Orders.ConfirmedOrder;
		var item = order.Items[0];
		await SeedStockAsync(item.ProductId, 10);

		var result = await Mediator.Send(
			Command(
				order.OrganizationId,
				[
					new IssueOrderDto
					{
						OrderId = order.Id,
						RowVersion = order.RowVersion,
						Items = [new IssueOrderItemDto { OrderItemId = item.Id, Quantity = 1, Comment = "под заказ" }]
					}
				]),
			CancellationToken);

		var sale = await LoadSaleAsync(result.SaleId);
		sale.Contents.Should().ContainSingle().Which.Comment.Should().Be("под заказ");
	}

	[Fact]
	public async Task OrdersInDifferentCurrencies_AreRejected()
	{
		var first = Orders.ConfirmedOrder;
		var otherCurrency = GetContext<CurrencyTestContext>().Currencies.First(x => x.Id != first.CurrencyId).Id;
		var second = await CreateConfirmedOrderAsync(first.Items[0].ProductId, otherCurrency);
		await SeedStockAsync(first.Items[0].ProductId, 10);

		await Assert.ThrowsAsync<InvalidInputException>(() => Mediator.Send(
			Command(first.OrganizationId, [Issue(first, (first.Items[0], 1)), Issue(second, (second.Items[0], 1))]),
			CancellationToken));
	}

	[Fact]
	public async Task OrderOfAnotherOrganization_IsRejected()
	{
		var order = Orders.ConfirmedOrder;
		await SeedStockAsync(order.Items[0].ProductId, 10);

		await Assert.ThrowsAsync<InvalidInputException>(() => Mediator.Send(
			Command(Guid.NewGuid(), [Issue(order, (order.Items[0], 1))]),
			CancellationToken));
	}

	private void GrantReadPermission(PermissionCodes permission)
		=> ((UserContextMock)Scope.ServiceProvider.GetRequiredService<IUserContext>())
			.SetPermissions([Permission.ToNormalizedPermission(permission)]);

	private IssueOrdersCommand Command(DomainOrder order, OrderItem item, int quantity)
		=> Command(order.OrganizationId, [Issue(order, (item, quantity))]);

	private IssueOrdersCommand Command(
		Guid organizationId,
		IReadOnlyCollection<IssueOrderDto> orders,
		params NewSaleContentDto[] extraLines)
		=> new(organizationId, Orders.OtherUser.Id, Warehouse, DateTime.UtcNow, orders, extraLines, ForcePayment: true);

	private static IssueOrderDto Issue(DomainOrder order, params (OrderItem Item, int Quantity)[] items)
		=> new()
		{
			OrderId = order.Id,
			RowVersion = order.RowVersion,
			Items = items.Select(x => new IssueOrderItemDto { OrderItemId = x.Item.Id, Quantity = x.Quantity }).ToArray()
		};

	private async Task<DomainOrder> CreateConfirmedOrderAsync(int productId, int currencyId)
	{
		var order = DomainOrder.CreateManual(Orders.ConfirmedOrder.OrganizationId, null, currencyId);
		order.AddItem(productId, 2, 70m);
		order.Confirm(null);
		await Context.AddAsync(order, CancellationToken);
		await Context.SaveChangesInTransactionAsync(CancellationToken);
		return order;
	}

	private async Task EditIssuedLineAsync(Guid saleId, int? count = null, decimal? price = null)
	{
		var sale = await LoadSaleAsync(saleId);
		var content = sale.Contents.Single();
		await Mediator.Send(
			new EditSaleCommand(
				sale.Id,
				sale.RowVersion,
				[
					new EditSaleContentDto
					{
						Id = content.Id, ProductId = content.ProductId, Count = count ?? content.Count,
						Price = price ?? content.OriginalPrice, PriceWithDiscount = price ?? content.DiscountedPrice
					}
				],
				sale.CurrencyId,
				sale.SaleDatetime,
				null,
				true),
			CancellationToken);
	}

	private Task<IssueOrdersResult> IssueAsync(DomainOrder order, OrderItem item, int quantity)
		=> Mediator.Send(Command(order, item, quantity), CancellationToken);

	private async Task SeedStockAsync(int productId, int count)
	{
		var content = new StorageContentBuilder(Faker)
			.WithProductIds(productId)
			.WithCount(count)
			.WithStorageCode(Warehouse)
			.WithCurrencyId(GetContext<CurrencyTestContext>().Currencies[0].Id)
			.Build();
		await Context.AddAsync(content, CancellationToken);
		await Context.AddAsync(ProductStock.Create(Warehouse, productId, count), CancellationToken);
		await Context.SaveChangesInTransactionAsync(CancellationToken);
	}

	private Task<DomainOrder> LoadOrderAsync(Guid id)
		=> Context.Set<DomainOrder>()
			.AsNoTracking()
			.Include(x => x.Items)
			.ThenInclude(x => x.Fulfillments)
			.SingleAsync(x => x.Id == id, CancellationToken);

	private Task<Sale> LoadSaleAsync(Guid id)
		=> Context.Set<Sale>()
			.AsNoTracking()
			.Include(x => x.Contents)
			.SingleAsync(x => x.Id == id, CancellationToken);
}

public class IssueOrdersValidationTests : ValidationTest<IssueOrdersValidation, IssueOrdersCommand>
{
	private static readonly Guid OrderId = Guid.NewGuid();

	private static IssueOrdersCommand Valid
		=> new(
			Guid.NewGuid(),
			Guid.NewGuid(),
			"MAIN",
			DateTime.UtcNow,
			[Order(OrderId, new IssueOrderItemDto { OrderItemId = 1, Quantity = 1 })],
			[]);

	[Fact]
	public async Task Valid_IsAccepted()
		=> (await ValidateAsync(Valid)).ShouldNotHaveAnyValidationErrors();

	[Fact]
	public async Task EmptyBuyer_IsRejected()
		=> (await ValidateAsync(Valid with { BuyerUserId = Guid.Empty }))
			.ShouldHaveValidationErrorFor(x => x.BuyerUserId)
			.WithErrorCode(OrderIssueBuyerRequiredMessage.Instance.MessageKey)
			.Only();

	[Fact]
	public async Task EmptyStorage_IsRejected()
		=> (await ValidateAsync(Valid with { StorageCode = "" }))
			.ShouldHaveValidationErrorFor(x => x.StorageCode)
			.WithErrorCode(OrderStorageRequiredMessage.Instance.MessageKey)
			.Only();

	[Fact]
	public async Task EmptyOrders_AreRejected()
		=> (await ValidateAsync(Valid with { Orders = [] }))
			.ShouldHaveValidationErrorFor(x => x.Orders)
			.WithErrorCode(OrderItemsInvalidMessage.Instance.MessageKey);

	[Fact]
	public async Task DuplicateOrders_AreRejected()
		=> (await ValidateAsync(Valid with
			{
				Orders =
				[
					Order(OrderId, new IssueOrderItemDto { OrderItemId = 1, Quantity = 1 }),
					Order(OrderId, new IssueOrderItemDto { OrderItemId = 2, Quantity = 1 })
				]
			}))
			.ShouldHaveValidationErrorFor(x => x.Orders)
			.WithErrorCode(OrderItemsInvalidMessage.Instance.MessageKey);

	[Fact]
	public async Task DuplicateItems_AreRejected()
		=> (await ValidateAsync(Valid with
			{
				Orders =
				[
					Order(OrderId,
						new IssueOrderItemDto { OrderItemId = 1, Quantity = 1 },
						new IssueOrderItemDto { OrderItemId = 1, Quantity = 2 })
				]
			}))
			.ShouldHaveValidationErrorFor(x => x.Orders)
			.WithErrorCode(OrderItemsInvalidMessage.Instance.MessageKey)
			.Only();

	[Theory]
	[InlineData(0)]
	[InlineData(-1)]
	public async Task NonPositiveQuantity_IsRejected(int quantity)
		=> (await ValidateAsync(Valid with
			{
				Orders = [Order(OrderId, new IssueOrderItemDto { OrderItemId = 1, Quantity = quantity })]
			}))
			.ShouldHaveValidationErrorFor("Orders[0].Items[0].Quantity")
			.WithErrorCode(OrderItemInvalidMessage.Instance.MessageKey)
			.Only();

	[Fact]
	public async Task ExtraLineWithDiscountAbovePrice_IsRejected()
		=> (await ValidateAsync(Valid with
			{
				ExtraLines = [new NewSaleContentDto { ProductId = 1, Count = 1, OriginalPrice = 10m, DiscountedPrice = 11m }]
			}))
			.ShouldHaveValidationErrorFor("ExtraLines[0].DiscountedPrice")
			.WithErrorCode(OrderItemInvalidMessage.Instance.MessageKey)
			.Only();

	[Fact]
	public async Task ItemCommentAboveMaxLength_IsRejected()
		=> (await ValidateAsync(Valid with
			{
				Orders =
				[
					Order(OrderId, new IssueOrderItemDto { OrderItemId = 1, Quantity = 1, Comment = new string('a', 257) })
				]
			}))
			.ShouldHaveValidationErrorFor("Orders[0].Items[0].Comment")
			.WithErrorCode(OrderIssueCommentMaxMessage.Instance.MessageKey)
			.Only();

	[Fact]
	public async Task ItemCommentAtMaxLength_IsAccepted()
		=> (await ValidateAsync(Valid with
			{
				Orders =
				[
					Order(OrderId, new IssueOrderItemDto { OrderItemId = 1, Quantity = 1, Comment = new string('a', 256) })
				]
			}))
			.ShouldNotHaveAnyValidationErrors();

	[Fact]
	public async Task ExtraLineCommentAboveMaxLength_IsRejected()
		=> (await ValidateAsync(Valid with
			{
				ExtraLines =
				[
					new NewSaleContentDto
					{
						ProductId = 1, Count = 1, OriginalPrice = 10m, DiscountedPrice = 10m, Comment = new string('a', 257)
					}
				]
			}))
			.ShouldHaveValidationErrorFor("ExtraLines[0].Comment")
			.WithErrorCode(OrderIssueCommentMaxMessage.Instance.MessageKey)
			.Only();

	private static IssueOrderDto Order(Guid orderId, params IssueOrderItemDto[] items)
		=> new() { OrderId = orderId, RowVersion = 1, Items = items };
}
