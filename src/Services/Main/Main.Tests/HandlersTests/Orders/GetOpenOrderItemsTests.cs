using Enums;
using FluentAssertions;
using FluentValidation.TestHelper;
using Main.Entities;
using Main.Entities.Auth;
using Main.Entities.Storage.Enums;
using Main.Modules.Order.Application.Queries.Orders.GetOpenOrderItems;
using Microsoft.Extensions.DependencyInjection;
using Security.Core.Interfaces;
using Tests.Abstractions.Test;
using Tests.Extensions;
using Tests.Stubs;
using Tests.TestContexts.Order;
using Tests.TestContexts.Storage;
using DomainOrder = Main.Entities.Order.Order.Order;

namespace Tests.HandlersTests.Orders;

public sealed class GetOpenOrderItemsTests(ReadScenarioFixture<GetOpenOrderItemsTests.OpenOrdersScenario> fixture)
	: ReadScenarioTest<GetOpenOrderItemsTests.OpenOrdersScenario>(fixture)
{
	private OrderTestContext Orders => Scenario.Get<OrderTestContext>();

	private int Product => Orders.ConfirmedOrder.Items[0].ProductId;

	[Fact]
	public async Task ReturnsOpenItemsOfConfirmedOrdersOldestFirst()
	{
		var result = await Send(new GetOpenOrderItemsQuery(Orders.OtherOrganization.Id, [Product], null));

		result.Items.Select(item => item.OrderId).Should().Equal(Orders.ConfirmedOrder.Id, Scenario.StoredOrder.Id);
		result.Items[0].RemainingQuantity.Should().Be(Orders.ConfirmedOrder.Items[0].Count);
	}

	[Fact]
	public async Task Storage_MatchesOrdersWithThatStorageOrWithoutStorage()
	{
		var sameStorage = await Send(new GetOpenOrderItemsQuery(Orders.OtherOrganization.Id, [Product], Scenario.StorageCode));
		var otherStorage = await Send(new GetOpenOrderItemsQuery(Orders.OtherOrganization.Id, [Product], "OTHER"));

		sameStorage.Items.Should().HaveCount(2);
		otherStorage.Items.Should().ContainSingle().Which.OrderId.Should().Be(Orders.ConfirmedOrder.Id);
	}

	[Fact]
	public async Task PendingOrders_AreNotOpen()
	{
		var result = await Send(new GetOpenOrderItemsQuery(
			Orders.ManualOrder.OrganizationId,
			[Orders.ManualOrder.Items[0].ProductId],
			null));

		result.Items.Should().BeEmpty();
	}

	[Fact]
	public async Task OtherProduct_ReturnsEmpty()
	{
		var result = await Send(new GetOpenOrderItemsQuery(Orders.OtherOrganization.Id, [int.MaxValue], null));

		result.Items.Should().BeEmpty();
	}

	private Task<GetOpenOrderItemsResult> Send(GetOpenOrderItemsQuery query)
	{
		((UserContextMock)Services.GetRequiredService<IUserContext>())
			.SetPermissions([Permission.ToNormalizedPermission(PermissionCodes.ORDERS_GET)]);
		return Mediator.Send(query, CancellationToken);
	}

	public sealed class OpenOrdersScenario : ReadScenario
	{
		public OpenOrdersScenario()
		{
			RegisterBasicContext<OrderTestContext>();
			RegisterBasicContext<StorageTestContext>();
		}

		public DomainOrder StoredOrder { get; private set; } = null!;

		public string StorageCode { get; private set; } = null!;

		protected override async Task PrepareAsync()
		{
			var orders = Get<OrderTestContext>();
			var source = orders.ConfirmedOrder;
			StorageCode = Get<StorageTestContext>().Storages.First(x => x.Type == StorageType.Warehouse).Code;
			StoredOrder = DomainOrder.CreateManual(source.OrganizationId, null, source.CurrencyId);
			StoredOrder.AddItem(source.Items[0].ProductId, 2, 50m);
			StoredOrder.ChangeStorage(StorageCode);
			StoredOrder.Confirm(null);
			await Context.AddAsync(StoredOrder, CancellationToken);
			await Context.SaveChangesInTransactionAsync(CancellationToken);
		}

		protected override IEnumerable<object> Seed() => [];
	}
}

public sealed class GetOpenOrderItemsValidationTests : ValidationTest<GetOpenOrderItemsValidation, GetOpenOrderItemsQuery>
{
	private static GetOpenOrderItemsQuery Valid => new(Guid.NewGuid(), [1], null);

	[Fact]
	public async Task Valid_IsAccepted()
		=> (await ValidateAsync(Valid)).ShouldNotHaveAnyValidationErrors();

	[Fact]
	public async Task EmptyOrganization_IsRejected()
		=> (await ValidateAsync(Valid with { OrganizationId = Guid.Empty }))
			.ShouldHaveValidationErrorFor(x => x.OrganizationId)
			.WithErrorCode(OrderFilterInvalidMessage.Instance.MessageKey);

	[Fact]
	public async Task EmptyProducts_AreRejected()
		=> (await ValidateAsync(Valid with { ProductIds = [] }))
			.ShouldHaveValidationErrorFor(x => x.ProductIds)
			.WithErrorCode(OrderFilterInvalidMessage.Instance.MessageKey);

	[Fact]
	public async Task TooManyProducts_AreRejected()
		=> (await ValidateAsync(Valid with { ProductIds = Enumerable.Range(1, 101).ToArray() }))
			.ShouldHaveValidationErrorFor(x => x.ProductIds.Count)
			.WithErrorCode(OrderFilterInvalidMessage.Instance.MessageKey);
}
