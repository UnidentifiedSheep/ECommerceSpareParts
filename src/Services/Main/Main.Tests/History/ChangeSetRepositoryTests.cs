using FluentAssertions;
using Locan.Core.LocalizableMessages;
using Main.Entities;
using Domain.Keys;
using Main.Entities.History;
using Main.Entities.Order.Order;
using Main.Modules.History.Persistence.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Tests.TestContainers.Combined;
using DomainOrder = Main.Entities.Order.Order.Order;

namespace Tests.History;

public sealed class ChangeSetRepositoryTests(CombinedContainerFixture fixture) : IntegrationTest(fixture)
{

	private static readonly Guid OrderA = Guid.NewGuid();
	private static readonly Guid OrderB = Guid.NewGuid();

	private static EntityReference Item(int id) => EntityReference.For<OrderItem, int>(id);

	private static EntityReference OrderRef(Guid id) => EntityReference.For<DomainOrder, Guid>(id);

	private IChangeSetRepository Repository => Scope.ServiceProvider.GetRequiredService<IChangeSetRepository>();

	[Fact]
	public async Task Insert_WritesChangeSetThenItsChanges()
	{
		var at = new DateTime(2026, 12, 19, 14, 30, 5, DateTimeKind.Utc);
		var changeSet = ChangeSet.Create(DateTime.UtcNow, Guid.NewGuid());

		await using (var transaction = await Context.Database.BeginTransactionAsync(CancellationToken))
		{
			changeSet.Record(
				Item(1),
				OrderRef(OrderA),
				EntityChangeOperation.Update,
				EntityChangeData.Create(
					new TestHistory { Count = new TestDiff(1, 2) },
					[SettingFieldMaxLengthMessage.Create("name", 4)]));
			changeSet.Record(
				OrderRef(OrderA),
				OrderRef(OrderA),
				EntityChangeOperation.Delete,
				EntityChangeData.Create(
					new TestHistory(),
					[new LocalizableMessage("history.test").WithValue("At", at, "yyyy-MM-dd")]));
			await Repository.InsertAsync(changeSet, CancellationToken);
			await transaction.CommitAsync(CancellationToken);
		}

		Context.ChangeTracker.Entries<ChangeSet>().Should().BeEmpty();
		Context.ChangeTracker.Entries<EntityChange>().Should().BeEmpty();
		var loaded = await Context.Set<ChangeSet>()
			.AsNoTracking()
			.Include(cs => cs.Changes)
			.SingleAsync(CancellationToken);
		loaded.Id.Should().Be(changeSet.Id);
		loaded.ActorId.Should().Be(changeSet.ActorId);
		loaded.Changes.Should().HaveCount(2);
		var update = loaded.Changes.Single(c => c.Operation == EntityChangeOperation.Update);
		update.Data.Fields.GetProperty("count").GetProperty("new").GetInt32().Should().Be(2);
		update.Data.Reasons.Single().MessageKey.Should().Be(SettingFieldMaxLengthMessage.Key);
		var delete = loaded.Changes.Single(c => c.Operation == EntityChangeOperation.Delete);
		delete.Data.Reasons.Single().Values["At"].Value.Should().Be(at);

		var columnType = await Context.Database
			.SqlQuery<string>($"SELECT DISTINCT pg_typeof(data)::text AS \"Value\" FROM history.entity_changes")
			.SingleAsync(CancellationToken);
		columnType.Should().Be("jsonb");
	}

	[Fact]
	public async Task Rollback_DiscardsInsertedRows()
	{
		var changeSet = ChangeSet.Create(DateTime.UtcNow, null);

		await using (var transaction = await Context.Database.BeginTransactionAsync(CancellationToken))
		{
			changeSet.Record(
				OrderRef(OrderA),
				OrderRef(OrderA),
				EntityChangeOperation.Create,
				EntityChangeData.Create(new TestHistory(), []));
			await Repository.InsertAsync(changeSet, CancellationToken);
			await transaction.RollbackAsync(CancellationToken);
		}

		(await Context.Set<ChangeSet>().AnyAsync(CancellationToken)).Should().BeFalse();
		(await Context.Set<EntityChange>().AnyAsync(CancellationToken)).Should().BeFalse();
	}

	[Fact]
	public async Task Insert_WithoutChanges_WritesNothing()
	{
		var changeSet = ChangeSet.Create(DateTime.UtcNow, null);

		await using (var transaction = await Context.Database.BeginTransactionAsync(CancellationToken))
		{
			await Repository.InsertAsync(changeSet, CancellationToken);
			await transaction.CommitAsync(CancellationToken);
		}

		(await Context.Set<ChangeSet>().AnyAsync(CancellationToken)).Should().BeFalse();
	}

	private sealed class TestHistory
	{
		public TestDiff? Count { get; init; }
	}

	private sealed record TestDiff(int Prev, int New);
}
