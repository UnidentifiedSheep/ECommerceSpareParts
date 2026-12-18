using System.Text.Json;
using Domain.CommonEntities.History;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Persistence.History;
using Persistence.Interfaces;
using Tests.DataBuilders;
using Tests.Integration;
using Tests.TestContainers.Combined;

namespace Tests.Tests.Integration.Persistence;

public sealed class EntityHistoryPersistenceTests(CombinedContainerFixture fixture)
	: CommonLayerIntegrationTest(fixture)
{
	private IEntityHistoryStore Store => Scope.ServiceProvider.GetRequiredService<IEntityHistoryStore>();

	[Fact]
	public async Task Store_InsertsChangesAndDistinctReasonsAsJsonb()
	{
		var history = new EntityHistoryBuilder()
			.WithChanges(new Dictionary<string, EntityPropertyChange> { ["count"] = new(15, 10) })
			.WithReasons(
				new EntityHistoryReason("sale", "Sale", "[10]"),
				new EntityHistoryReason("sale", "Sale", "[10]"),
				new EntityHistoryReason("sale", "Sale", "[11]"),
				new EntityHistoryReason("inventory-correction"))
			.Build();

		await Store.InsertAsync([history], CancellationToken);

		var loaded = await Context.Set<EntityHistory>().SingleAsync(CancellationToken);
		loaded.Should()
			.BeEquivalentTo(
				history,
				options => options
					.Excluding(item => item.Changes)
					.Excluding(item => item.OccurredAt));
		loaded.OccurredAt.Should().BeCloseTo(history.OccurredAt, TimeSpan.FromMicroseconds(1));
		var count = loaded.Changes["count"];
		((JsonElement)count.Old!).GetInt32().Should().Be(15);
		((JsonElement)count.New!).GetInt32().Should().Be(10);
		loaded.Reasons
			.Should()
			.Equal(
				new EntityHistoryReason("sale", "Sale", "[10]"),
				new EntityHistoryReason("sale", "Sale", "[11]"),
				new EntityHistoryReason("inventory-correction"));

		var columnTypes = await Context.Database
			.SqlQuery<string>(
				$"SELECT pg_typeof(changes)::text || ',' || pg_typeof(reasons)::text AS \"Value\" FROM audit.entity_history WHERE id = {history.Id}")
			.SingleAsync(CancellationToken);
		columnTypes.Should().Be("jsonb,jsonb");
	}

	[Fact]
	public async Task Store_WithoutReason_PersistsEmptyArray()
	{
		var history = new EntityHistoryBuilder().Build();

		await Store.InsertAsync([history], CancellationToken);

		var reasons = await Context.Database
			.SqlQuery<string>(
				$"SELECT reasons::text AS \"Value\" FROM audit.entity_history WHERE id = {history.Id}")
			.SingleAsync(CancellationToken);
		reasons.Should().Be("[]");
	}
}
