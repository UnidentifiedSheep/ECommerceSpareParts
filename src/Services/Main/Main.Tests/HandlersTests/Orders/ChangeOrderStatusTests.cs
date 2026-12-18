using Exceptions;
using FluentAssertions;
using FluentValidation.TestHelper;
using Main.Entities.Order.Enums.Orders;
using Main.Entities.Order.Exceptions;
using Main.Entities.Order.Order;
using Main.Modules.Order.Application.Commands.Orders.ChangeOrderStatus;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Tests.Abstractions.Test;
using Tests.TestContainers.Combined;
using Tests.TestContexts.Order;

namespace Tests.HandlersTests.Orders;

public class ChangeOrderStatusTests : IntegrationTest
{
	public ChangeOrderStatusTests(CombinedContainerFixture fixture) : base(fixture)
		=> RegisterBasicContext<OrderTestContext>();
	private OrderTestContext Orders => GetContext<OrderTestContext>();

	[Theory]
	[InlineData(OrderStatus.Confirmed)]
	[InlineData(OrderStatus.Cancelled)]
	public async Task AllowedTransition_PersistsStatusAndUsesProvidedActor(OrderStatus status)
	{
		var actorId = Orders.OtherUser.Id;
		var order = Orders.ManualOrder;
		await Mediator.Send(
			new ChangeOrderStatusCommand(
				order.Id,
				actorId,
				status,
				order.RowVersion),
			CancellationToken);
		var saved = await Context.Set<Order>()
			.AsNoTracking()
			.SingleAsync(x => x.Id == order.Id, CancellationToken);
		saved.Status.Should().Be(status);
		if (status == OrderStatus.Confirmed)
		{
			saved.ConfirmedByUserId.Should().Be(actorId);
			saved.ConfirmedAt.Should().NotBeNull();
		}
	}

	[Fact]
	public async Task Confirm_InFreshScope_LoadsItems()
	{
		var order = Orders.ManualOrder;
		using var scope = Sp.CreateScope();

		await scope.ServiceProvider.GetRequiredService<IMediator>()
			.Send(
				new ChangeOrderStatusCommand(
					order.Id,
					Orders.OtherUser.Id,
					OrderStatus.Confirmed,
					order.RowVersion),
				CancellationToken);

		(await Context.Set<Order>().AsNoTracking().SingleAsync(x => x.Id == order.Id, CancellationToken))
			.Status
			.Should()
			.Be(OrderStatus.Confirmed);
	}

	[Fact]
	public async Task InvalidVersion_DoesNotChangeStatus()
	{
		var order = Orders.ManualOrder;
		await Assert.ThrowsAsync<InvalidRowVersionException>(() => Mediator.Send(
			new ChangeOrderStatusCommand(
				order.Id,
				Orders.OtherUser.Id,
				OrderStatus.Confirmed,
				order.RowVersion + 1),
			CancellationToken));
		(await Context.Set<Order>().AsNoTracking().SingleAsync(x => x.Id == order.Id, CancellationToken))
			.Status
			.Should()
			.Be(OrderStatus.Pending);
	}

	[Fact]
	public async Task MissingOrder_IsRejected()
		=> await Assert.ThrowsAsync<OrderNotFoundException>(() => Mediator.Send(
			new ChangeOrderStatusCommand(
				Guid.NewGuid(),
				Orders.OtherUser.Id,
				OrderStatus.Confirmed,
				1),
			CancellationToken));
}

public class
	ChangeOrderStatusValidationTests : ValidationTest<ChangeOrderStatusValidation, ChangeOrderStatusCommand>
{
	[Theory]
	[InlineData(OrderStatus.Pending)]
	[InlineData(OrderStatus.Completed)]
	[InlineData((OrderStatus)999)]
	public async Task UnsupportedStatus_IsRejected(OrderStatus status)
	{
		var result = await ValidateAsync(
			new ChangeOrderStatusCommand(
				Guid.NewGuid(),
				Guid.NewGuid(),
				status,
				1));
		result.ShouldHaveValidationErrorFor(x => x.DesiredStatus).Only();
	}

	[Fact]
	public async Task EmptyOrderId_IsRejected()
	{
		var result = await ValidateAsync(
			new ChangeOrderStatusCommand(
				Guid.Empty,
				Guid.NewGuid(),
				OrderStatus.Confirmed,
				1));
		result.ShouldHaveValidationErrorFor(x => x.OrderId).Only();
	}
}
