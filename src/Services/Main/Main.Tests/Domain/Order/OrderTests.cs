using Domain.CommonEntities.History;
using Exceptions;
using FluentAssertions;
using Main.Entities.Order.Enums.Orders;
using Main.Entities.Order.Order;
using DomainOrder = Main.Entities.Order.Order.Order;

namespace Tests.Domain.Order;

public class OrderTests
{
	[Fact]
	public void Confirm_SetsConfirmationData()
	{
		var order = Create();
		order.AddItem(1, 1, 10m);
		var confirmingUserId = Guid.NewGuid();

		order.Confirm(confirmingUserId);

		order.Status.Should().Be(OrderStatus.Confirmed);
		order.ConfirmedByUserId.Should().Be(confirmingUserId);
		order.ConfirmedAt.Should().NotBeNull();
		order.FulfillmentStatus.Should().Be(OrderFulfillmentStatus.None);
	}

	[Fact]
	public void Confirm_WithoutItems_IsRejected()
	{
		var order = Create();

		var confirm = () => order.Confirm(null);

		confirm.Should().Throw<InvalidInputException>();
		order.Status.Should().Be(OrderStatus.Pending);
	}

	[Fact]
	public void Confirm_WithUnpricedItem_IsRejected()
	{
		var order = Create();
		order.AddItem(1, 1, 10m);
		order.AddItem(2, 1);

		var confirm = () => order.Confirm(null);

		confirm.Should().Throw<InvalidInputException>();
		order.Status.Should().Be(OrderStatus.Pending);
	}

	[Fact]
	public void Cancel_FromPendingOrConfirmed_Works()
	{
		var pending = Create();
		pending.Cancel();
		pending.Status.Should().Be(OrderStatus.Cancelled);

		var confirmed = Confirmed(out _);
		confirmed.Cancel();
		confirmed.Status.Should().Be(OrderStatus.Cancelled);
	}

	[Fact]
	public void CancelledOrder_CannotBeChanged()
	{
		var order = Create();
		var item = order.AddItem(1, 2, 10m);
		order.Cancel();

		Action[] changes =
		[
			() => order.Confirm(null), order.Cancel, () => order.AddItem(2, 1),
			() => order.RemoveItem(item), () => order.ChangeItemCount(item, 3),
			() => order.ChangeItemPrice(item, 5m, null), () => order.ChangeItemProduct(item, 2),
			() => order.ChangeStorage("main"), () => order.Issue(item, 1, 1)
		];

		foreach (var change in changes)
			change.Should().Throw<InvalidInputException>();
	}

	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public void PendingOrConfirmedOrder_CanChangeItems(bool confirmed)
	{
		var order = Create();
		var item = order.AddItem(1, 1, 10m);
		if (confirmed) order.Confirm(null);

		order.ChangeItemCount(item, 2);
		order.ChangeItemPrice(item, 12m, 11m);
		order.ChangeItemProduct(item, 3);
		order.ChangeStorage(" main ");

		item.Count.Should().Be(2);
		item.UnitPrice.Should().Be(12m);
		item.DiscountedPrice.Should().Be(11m);
		item.EffectivePrice.Should().Be(11m);
		item.PriceOrigin.Should().Be(PriceOrigin.Manual);
		item.ProductId.Should().Be(3);
		order.StorageCode.Should().Be("main");
	}

	[Fact]
	public void ConfirmedOrder_RequiresPrices()
	{
		var order = Confirmed(out var item);

		var addUnpriced = () => order.AddItem(2, 1);
		var clearPrice = () => order.ChangeItemPrice(item, null, null);

		addUnpriced.Should().Throw<InvalidInputException>();
		clearPrice.Should().Throw<InvalidInputException>();
		order.Items.Should().ContainSingle();
		item.UnitPrice.Should().Be(10m);
	}

	[Fact]
	public void ChangeItemPrice_DiscountAboveUnitPrice_IsRejected()
	{
		var order = Create();
		var item = order.AddItem(1, 1, 10m);

		var change = () => order.ChangeItemPrice(item, 10m, 11m);

		change.Should().Throw<InvalidInputException>();
	}

	[Fact]
	public void RemoveItem_DeletesItFromOrder()
	{
		var order = Create();
		var item = order.AddItem(1, 2);
		order.AddItem(2, 1);

		order.RemoveItem(item);

		order.Items.Should().NotContain(item).And.ContainSingle();
	}

	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public void ChangeCurrency_WhileNothingIssued_IsAllowed(bool confirmed)
	{
		var order = Create();
		order.AddItem(1, 1, 10m);
		if (confirmed) order.Confirm(null);

		order.ChangeCurrency(order.CurrencyId + 1);

		order.CurrencyId.Should().Be(2);
	}

	[Fact]
	public void ChangeCurrency_AfterIssue_IsRejected()
	{
		var order = Confirmed(out var item, 2);
		order.Issue(item, 10, 1);

		var change = () => order.ChangeCurrency(order.CurrencyId + 1);

		change.Should().Throw<InvalidInputException>();
		order.CurrencyId.Should().Be(1);
	}

	[Fact]
	public void ChangeCurrency_OnCancelledOrder_IsRejected()
	{
		var order = Create();
		order.Cancel();

		var change = () => order.ChangeCurrency(order.CurrencyId + 1);

		change.Should().Throw<InvalidInputException>();
	}

	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public void ChangeOrganization_IsAlwaysRejected(bool confirmed)
	{
		var order = Create();
		order.AddItem(1, 1, 10m);
		if (confirmed) order.Confirm(null);
		var organizationId = order.OrganizationId;

		var change = () => order.ChangeOrganization(Guid.NewGuid(), order.UserId);

		change.Should().Throw<InvalidInputException>();
		order.OrganizationId.Should().Be(organizationId);
	}

	[Fact]
	public void ChangeUser_IsOnlyAllowedWhilePending()
	{
		var order = Create();
		order.AddItem(1, 1, 10m);
		var userId = Guid.NewGuid();

		order.ChangeOrganization(order.OrganizationId, userId);
		order.UserId.Should().Be(userId);

		order.Confirm(null);
		var change = () => order.ChangeOrganization(order.OrganizationId, Guid.NewGuid());
		change.Should().Throw<InvalidInputException>();
	}

	[Fact]
	public void Issue_Partially_KeepsOrderConfirmed()
	{
		var order = Confirmed(out var item, 3);

		var fulfillment = order.Issue(item, 10, 2);

		fulfillment.SaleContentId.Should().Be(10);
		fulfillment.Quantity.Should().Be(2);
		item.IssuedQuantity.Should().Be(2);
		item.RemainingQuantity.Should().Be(1);
		order.FulfillmentStatus.Should().Be(OrderFulfillmentStatus.Partial);
		order.Status.Should().Be(OrderStatus.Confirmed);
	}

	[Fact]
	public void Issue_Everything_CompletesOrder()
	{
		var order = Confirmed(out var item, 3);
		order.FlushHistoryReasons();

		order.Issue(item, 10, 1);
		order.Issue(item, 11, 2);

		order.FulfillmentStatus.Should().Be(OrderFulfillmentStatus.Full);
		order.Status.Should().Be(OrderStatus.Completed);
		order.FlushHistoryReasons().Should().Equal(new EntityHistoryReason("order.completed.auto"));
	}

	[Fact]
	public void Issue_RecordsSaleContentReason()
	{
		var order = Confirmed(out var item, 2);

		var fulfillment = order.Issue(item, 10, 1);

		fulfillment.FlushHistoryReasons()
			.Should()
			.Equal(new EntityHistoryReason("order.issued", "SaleContent", "[10]"));
	}

	[Fact]
	public void Issue_MoreThanRemaining_IsRejected()
	{
		var order = Confirmed(out var item, 2);
		order.Issue(item, 10, 1);

		var issue = () => order.Issue(item, 11, 2);

		issue.Should().Throw<InvalidInputException>();
		item.IssuedQuantity.Should().Be(1);
	}

	[Fact]
	public void Issue_WhilePending_IsRejected()
	{
		var order = Create();
		var item = order.AddItem(1, 1, 10m);

		var issue = () => order.Issue(item, 10, 1);

		issue.Should().Throw<InvalidInputException>();
	}

	[Fact]
	public void Issue_SameSaleContentTwice_IsSystemError()
	{
		var order = Confirmed(out var item, 3);
		order.Issue(item, 10, 1);

		var issue = () => order.Issue(item, 10, 1);

		issue.Should().Throw<InvalidOperationException>();
	}

	[Fact]
	public void IssuedItem_PriceProductAndRemoval_AreLocked()
	{
		var order = Confirmed(out var item, 2);
		order.Issue(item, 10, 1);

		Action[] changes =
		[
			() => order.ChangeItemPrice(item, 5m, null), () => order.ChangeItemProduct(item, 99),
			() => order.RemoveItem(item)
		];

		foreach (var change in changes)
			change.Should().Throw<InvalidInputException>();
		order.Items.Should().Contain(item);
	}

	[Fact]
	public void ChangeItemCount_BelowIssued_IsRejected()
	{
		var order = Confirmed(out var item, 3);
		order.Issue(item, 10, 2);

		var change = () => order.ChangeItemCount(item, 1);

		change.Should().Throw<InvalidInputException>();
		item.Count.Should().Be(3);
	}

	[Fact]
	public void ChangeItemCount_DownToIssued_CompletesOrder()
	{
		var order = Confirmed(out var item, 3);
		order.Issue(item, 10, 2);

		order.ChangeItemCount(item, 2);

		order.Status.Should().Be(OrderStatus.Completed);
		order.FulfillmentStatus.Should().Be(OrderFulfillmentStatus.Full);
	}

	[Fact]
	public void RemoveUnissuedItem_WhenRestIsIssued_CompletesOrder()
	{
		var order = Confirmed(out var item, 1);
		var other = order.AddItem(2, 1, 5m);
		order.Issue(item, 10, 1);

		order.RemoveItem(other);

		order.Status.Should().Be(OrderStatus.Completed);
	}

	[Fact]
	public void Return_ReopensCompletedOrder()
	{
		var order = Confirmed(out var item, 1);
		var fulfillment = order.Issue(item, 10, 1);
		fulfillment.FlushHistoryReasons();
		order.FlushHistoryReasons();

		order.Return(10).Should().BeTrue();

		item.Fulfillments.Should().BeEmpty();
		order.Status.Should().Be(OrderStatus.Confirmed);
		order.FulfillmentStatus.Should().Be(OrderFulfillmentStatus.None);
		order.FlushHistoryReasons().Should().Equal(new EntityHistoryReason("order.reopened.auto"));
		fulfillment.FlushHistoryReasons()
			.Should()
			.Equal(new EntityHistoryReason("order.returned", "SaleContent", "[10]"));
	}

	[Fact]
	public void Return_OnCancelledOrder_KeepsStatus()
	{
		var order = Confirmed(out var item, 2);
		order.Issue(item, 10, 1);
		order.Cancel();

		order.Return(10).Should().BeTrue();

		order.Status.Should().Be(OrderStatus.Cancelled);
		order.FulfillmentStatus.Should().Be(OrderFulfillmentStatus.None);
	}

	[Fact]
	public void Return_UnknownSaleContent_DoesNothing()
	{
		var order = Confirmed(out var item, 1);
		order.Issue(item, 10, 1);

		order.Return(11).Should().BeFalse();

		order.Status.Should().Be(OrderStatus.Completed);
	}

	private static DomainOrder Create() => DomainOrder.CreateManual(Guid.NewGuid(), null, 1);

	private static DomainOrder Confirmed(out OrderItem item, int count = 1)
	{
		var order = Create();
		item = order.AddItem(1, count, 10m);
		order.Confirm(null);
		return order;
	}
}
