using Application.Common.Extensions;
using Application.Common.Models;
using Domain.Keys;
using FluentAssertions;
using Main.Entities;
using Main.Entities.History;
using Main.Entities.Order.Enums.Orders;
using Main.Entities.Order.History;
using Main.Entities.Order.Order;
using Main.Modules.History.Abstractions.Interfaces;
using Main.Modules.History.Abstractions.Models;
using Main.Modules.History.Persistence.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Tests.TestContainers.Combined;
using DomainOrder = Main.Entities.Order.Order.Order;

namespace Tests.History;

public sealed class EntityHistoryQueryTests(CombinedContainerFixture fixture) : IntegrationTest(fixture)
{
	private static readonly DateTime Start = new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);

	private readonly Guid _orderA = Guid.NewGuid();
	private readonly Guid _orderB = Guid.NewGuid();
	private readonly Guid _actor = Guid.NewGuid();

	private IEntityHistoryQuery Query => Scope.ServiceProvider.GetRequiredService<IEntityHistoryQuery>();

	[Fact]
	public async Task ChangeSets_ForAggregate_NewestFirstWithOnlyItsEntries()
	{
		var first = await SaveAsync(Start, _actor, cs =>
			Record(cs, Order(_orderA), Order(_orderA), EntityChangeOperation.Create, new OrderHistory()));
		var merge = await SaveAsync(Start.AddHours(1), null, cs =>
		{
			Record(cs, Item(1), Order(_orderA), EntityChangeOperation.Update, new OrderItemHistory { ProductId = 7 });
			Record(cs, Item(2), Order(_orderB), EntityChangeOperation.Update, new OrderItemHistory { ProductId = 7 });
		});

		var changeSets = await Query.ForAggregate<DomainOrder, Guid>(_orderA).ChangeSets().ToListAsync(CancellationToken);

		changeSets.Select(cs => cs.Id).Should().Equal(merge.Id, first.Id);
		changeSets[0].Entries.Should().ContainSingle().Which.Entity.Should().Be(Item(1));
		changeSets[1].ActorId.Should().Be(_actor);
		changeSets[1].OccurredAt.Should().Be(Start);
	}

	[Fact]
	public async Task ChangeSets_PaginateByChangeSet()
	{
		for (var i = 0; i < 3; i++)
		{
			var index = i;
			await SaveAsync(Start.AddHours(i), null, cs =>
			{
				Record(cs, Item(10 + index), Order(_orderA), EntityChangeOperation.Update, new OrderItemHistory());
				Record(cs, Item(20 + index), Order(_orderA), EntityChangeOperation.Update, new OrderItemHistory());
			});
		}

		var page = await Query.ForAggregate<DomainOrder, Guid>(_orderA)
			.ChangeSets()
			.ApplyPagination(new Pagination(1, 1))
			.ToListAsync(CancellationToken);

		page.Should().ContainSingle().Which.Entries.Should().HaveCount(2);
		page[0].OccurredAt.Should().Be(Start.AddHours(1));
	}

	[Fact]
	public async Task Filters_ByEntityOperationTimeAndActor()
	{
		await SaveAsync(Start, _actor, cs =>
		{
			Record(cs, Order(_orderA), Order(_orderA), EntityChangeOperation.Update, new OrderHistory());
			Record(cs, Item(1), Order(_orderA), EntityChangeOperation.Delete, new OrderItemHistory());
		});
		await SaveAsync(Start.AddDays(1), null, cs =>
			Record(cs, Item(2), Order(_orderA), EntityChangeOperation.Create, new OrderItemHistory()));

		var items = await Query.ForAggregate<DomainOrder, Guid>(_orderA).OfEntity<OrderItem>().Entries().ToListAsync(CancellationToken);
		var deletes = await Query.ForAggregate<DomainOrder, Guid>(_orderA).OfOperation(HistoryOperation.Delete).Entries().ToListAsync(CancellationToken);
		var early = await Query.ForAggregate<DomainOrder, Guid>(_orderA).Between(null, Start.AddHours(1)).Entries().ToListAsync(CancellationToken);
		var byActor = await Query.ForAggregate<DomainOrder, Guid>(_orderA).ByActor(_actor).ChangeSets().ToListAsync(CancellationToken);
		var itemsOrOrders = await Query.ForAggregate<DomainOrder, Guid>(_orderA)
			.OfEntity<OrderItem>()
			.OfEntity<DomainOrder>()
			.Entries()
			.ToListAsync(CancellationToken);

		items.Select(e => e.Entity).Should().BeEquivalentTo([Item(2), Item(1)]);
		deletes.Should().ContainSingle().Which.Entity.Should().Be(Item(1));
		early.Should().HaveCount(2).And.OnlyContain(e => e.OccurredAt == Start);
		byActor.Should().ContainSingle().Which.Entries.Should().HaveCount(2);
		itemsOrOrders.Should().HaveCount(3);
	}

	[Fact]
	public async Task ForEntity_ReturnsOnlyThatEntity()
	{
		await SaveAsync(Start, null, cs =>
		{
			Record(cs, Item(1), Order(_orderA), EntityChangeOperation.Update, new OrderItemHistory());
			Record(cs, Item(2), Order(_orderA), EntityChangeOperation.Update, new OrderItemHistory());
		});

		var entries = await Query.ForEntity<OrderItem, int>(1).Entries().ToListAsync(CancellationToken);

		entries.Should().ContainSingle().Which.Entity.Should().Be(Item(1));
	}

	[Fact]
	public async Task Entry_ReadsTypedFieldsAndReasons()
	{
		await SaveAsync(Start, null, cs =>
			Record(
				cs,
				Order(_orderA),
				Order(_orderA),
				EntityChangeOperation.Update,
				new OrderHistory { Status = new Diff<OrderStatus?>(OrderStatus.Confirmed, OrderStatus.Completed) },
				HistoryOrderCompletedAutoMessage.Instance));

		var entry = await Query.ForAggregate<DomainOrder, Guid>(_orderA).Entries().SingleAsync(CancellationToken);

		entry.Operation.Should().Be(HistoryOperation.Update);
		entry.Fields.Should().BeOfType<OrderHistory>()
			.Which.Status.Should().Be(new Diff<OrderStatus?>(OrderStatus.Confirmed, OrderStatus.Completed));
		entry.Reasons.Should().ContainSingle().Which.MessageKey.Should().Be(HistoryOrderCompletedAutoMessage.Key);
	}

	[Fact]
	public async Task Entry_WithUnknownEntity_ReturnsRawFields()
	{
		await SaveAsync(Start, null, cs =>
			Record(cs, EntityReference.Restore("Legacy", "[1]"), Order(_orderA), EntityChangeOperation.Update, new LegacyHistory { Value = 5 }));

		var entry = await Query.ForAggregate<DomainOrder, Guid>(_orderA).Entries().SingleAsync(CancellationToken);

		entry.Fields.Should().BeOfType<UnknownHistoryModel>()
			.Which.Raw.GetProperty("value").GetInt32().Should().Be(5);
	}

	private sealed class LegacyHistory
	{
		public int Value { get; init; }
	}

	private static EntityReference Order(Guid id) => EntityReference.For<DomainOrder, Guid>(id);

	private static EntityReference Item(int id) => EntityReference.For<OrderItem, int>(id);

	private static void Record<THistory>(
		ChangeSet changeSet,
		EntityReference entity,
		EntityReference aggregate,
		EntityChangeOperation operation,
		THistory fields,
		params Locan.Core.Interfaces.ILocalizableMessage[] reasons)
		where THistory : class
		=> changeSet.Record(entity, aggregate, operation, EntityChangeData.Create(fields, reasons));

	private async Task<ChangeSet> SaveAsync(DateTime occurredAt, Guid? actor, Action<ChangeSet> record)
	{
		var changeSet = ChangeSet.Create(occurredAt, actor);
		record(changeSet);
		await using var transaction = await Context.Database.BeginTransactionAsync(CancellationToken);
		await Scope.ServiceProvider.GetRequiredService<IChangeSetRepository>().InsertAsync(changeSet, CancellationToken);
		await transaction.CommitAsync(CancellationToken);
		return changeSet;
	}
}
