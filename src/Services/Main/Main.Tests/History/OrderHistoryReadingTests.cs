using Application.Common.Models;
using FluentAssertions;
using Main.Entities.History;
using Main.Entities.Order.History;
using Main.Modules.History.Abstractions.Models;
using Main.Modules.Order.Application.Queries.Orders.GetOrderHistory;
using Microsoft.EntityFrameworkCore;
using Tests.TestContexts.Order;

namespace Tests.History;

public sealed class OrderHistoryReadingTests(ReadScenarioFixture<OrderHistoryReadingTests.OrderHistoryScenario> fixture)
	: ReadScenarioTest<OrderHistoryReadingTests.OrderHistoryScenario>(fixture)
{
	private OrderTestContext Orders => Scenario.Get<OrderTestContext>();

	[Fact]
	public async Task History_ReturnsChangeSetsNewestFirst()
	{
		var result = await Send(new Pagination(0, 10));

		result.ChangeSets.Should().HaveCount(3);
		result.ChangeSets.Select(changeSet => changeSet.OccurredAt).Should().BeInDescendingOrder();
	}

	[Fact]
	public async Task History_ReturnsTypedFields()
	{
		var result = await Send(new Pagination(0, 10));

		var entry = result.ChangeSets[1].Entries.Should().ContainSingle().Subject;
		entry.Operation.Should().Be(HistoryOperation.Update);
		entry.Fields.Should().BeOfType<OrderItemHistory>()
			.Which.Count.Should().Be(new Diff<int?>(Scenario.InitialCount + 1, Scenario.InitialCount + 2));
	}

	[Fact]
	public async Task History_ExcludesOtherOrdersInSameChangeSet()
	{
		var result = await Send(new Pagination(0, 10));

		result.ChangeSets[0].Entries.Should().ContainSingle()
			.Which.Entity.Key.Should().Be($"[{Orders.ManualOrder.Items[0].Id}]");
	}

	[Fact]
	public async Task History_PaginatesByChangeSet()
	{
		var result = await Send(new Pagination(1, 1));

		result.ChangeSets.Should().ContainSingle()
			.Which.Entries.Single().Fields.Should().BeOfType<OrderItemHistory>()
			.Which.Count!.New.Should().Be(Scenario.InitialCount + 2);
	}

	private Task<GetOrderHistoryResult> Send(Pagination pagination)
		=> Mediator.Send(new GetOrderHistoryQuery(Orders.ManualOrder.Id, pagination), CancellationToken);

	public sealed class OrderHistoryScenario : ReadScenario
	{
		public OrderHistoryScenario() => RegisterBasicContext<OrderTestContext>();

		public int InitialCount { get; private set; }

		protected override async Task PrepareAsync()
		{
			var orders = Get<OrderTestContext>();
			var order = orders.ManualOrder;
			var item = order.Items[0];
			InitialCount = item.Count;
			await Context.Set<ChangeSet>().ExecuteDeleteAsync(CancellationToken);

			await SaveInTransactionAsync(() => order.ChangeItemCount(item, InitialCount + 1));
			await SaveInTransactionAsync(() => order.ChangeItemCount(item, InitialCount + 2));
			await SaveInTransactionAsync(() =>
			{
				order.ChangeItemPrice(item, 42m, null);
				var other = orders.OnlineOrder.Items[0];
				orders.OnlineOrder.ChangeItemCount(other, other.Count + 1);
			});
		}

		protected override IEnumerable<object> Seed() => [];

		private async Task SaveInTransactionAsync(Action change)
		{
			await using var transaction = await Context.Database.BeginTransactionAsync(CancellationToken);
			change();
			await Context.SaveChangesAsync(CancellationToken);
			await transaction.CommitAsync(CancellationToken);
		}
	}
}
