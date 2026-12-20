using Enums;
using FluentAssertions;
using Main.Entities.Auth;
using Main.Entities.Product.Stock;
using Main.Entities.Sale.Sale;
using Main.Entities.Storage.Enums;
using Main.Modules.Order.Application.Commands.Orders.IssueOrders;
using Main.Modules.Order.Application.Orders.Dtos;
using Main.Modules.Order.Application.Queries.Orders;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Security.Core.Interfaces;
using Tests.DataBuilders.Storage;
using Tests.Extensions;
using Tests.Stubs;
using Tests.TestContexts.Currency;
using Tests.TestContexts.Order;
using Tests.TestContexts.Storage;

namespace Tests.HandlersTests.Orders;

public sealed class GetFulfillmentsTests(
	ReadScenarioFixture<GetFulfillmentsTests.IssuedOrderScenario> fixture)
	: ReadScenarioTest<GetFulfillmentsTests.IssuedOrderScenario>(fixture)
{
	[Fact]
	public async Task IssuedSaleContent_ReturnsItsFulfillment()
	{
		var order = Scenario.Get<OrderTestContext>().ConfirmedOrder;

		var result = await Send(GetFulfillmentsQuery.ForSaleContents([Scenario.SaleContentId, int.MaxValue]));

		result.Fulfillments.Should().ContainSingle().Which.Should().BeEquivalentTo(
			new OrderFulfillmentDto
			{
				OrderId = order.Id,
				OrderItemId = order.Items[0].Id,
				SaleContentId = Scenario.SaleContentId,
				Quantity = 1,
				MaxQuantity = order.Items[0].Count
			});
	}

	[Fact]
	public async Task ForItems_ReturnsItemFulfillments()
	{
		var item = Scenario.Get<OrderTestContext>().ConfirmedOrder.Items[0];

		var result = await Send(GetFulfillmentsQuery.ForItems([item.Id]));

		result.Fulfillments.Should().ContainSingle().Which.SaleContentId.Should().Be(Scenario.SaleContentId);
	}

	[Fact]
	public async Task OwnPermission_HidesOtherUsersOrders()
	{
		var result = await Send(GetFulfillmentsQuery.ForSaleContents([Scenario.SaleContentId]), PermissionCodes.ORDERS_GET_OWN);

		result.Fulfillments.Should().BeEmpty();
	}

	[Fact]
	public async Task EmptyBatch_ReturnsEmpty()
	{
		var result = await Send(GetFulfillmentsQuery.ForSaleContents([]));

		result.Fulfillments.Should().BeEmpty();
	}

	private Task<GetFulfillmentsResult> Send(GetFulfillmentsQuery query, PermissionCodes permission = PermissionCodes.ORDERS_GET)
	{
		((UserContextMock)Services.GetRequiredService<IUserContext>())
			.SetPermissions([Permission.ToNormalizedPermission(permission)]);
		return Mediator.Send(query, CancellationToken);
	}

	public sealed class IssuedOrderScenario : ReadScenario
	{
		public IssuedOrderScenario()
		{
			RegisterBasicContext<OrderTestContext>();
			RegisterBasicContext<StorageTestContext>();
			RegisterBasicContext<CurrencyRatesTestContext>();
		}

		public int SaleContentId { get; private set; }

		protected override async Task PrepareAsync()
		{
			var order = Get<OrderTestContext>().ConfirmedOrder;
			var item = order.Items[0];
			var warehouse = Get<StorageTestContext>().Storages.First(x => x.Type == StorageType.Warehouse).Code;
			var content = new StorageContentBuilder(Faker)
				.WithProductIds(item.ProductId)
				.WithCount(10)
				.WithStorageCode(warehouse)
				.WithCurrencyId(Get<CurrencyTestContext>().Currencies[0].Id)
				.Build();
			await Context.AddAsync(content, CancellationToken);
			await Context.AddAsync(ProductStock.Create(warehouse, item.ProductId, 10), CancellationToken);
			await Context.SaveChangesInTransactionAsync(CancellationToken);

			var result = await Scope.ServiceProvider.GetRequiredService<IMediator>().Send(
				new IssueOrdersCommand(
					order.OrganizationId,
					Get<OrderTestContext>().OtherUser.Id,
					warehouse,
					DateTime.UtcNow,
					[new IssueOrderDto { OrderId = order.Id, RowVersion = order.RowVersion, Items = [new IssueOrderItemDto { OrderItemId = item.Id, Quantity = 1 }] }],
					[],
					ForcePayment: true),
				CancellationToken);
			SaleContentId = await Context.Set<SaleContent>()
				.Where(x => x.SaleId == result.SaleId)
				.Select(x => x.Id)
				.SingleAsync(CancellationToken);
		}

		protected override IEnumerable<object> Seed() => [];
	}
}
