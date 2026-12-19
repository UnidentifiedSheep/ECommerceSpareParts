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
	[Fact]
	public async Task Writer_PersistsChangesAndReasonsAsJsonb()
	{
		var entry = new EntityHistoryBuilder()
			.WithChanges(new Dictionary<string, object> { ["count"] = new Diff<int?>(15, 10) })
			.WithReasons(
				new EntityHistoryReason("sale") { Values = new Dictionary<string, object?> { ["Quantity"] = 2 } },
				new EntityHistoryReason("inventory-correction"))
			.BuildEntry();

		await WriteAsync(entry);

		var loaded = await Context.Set<EntityHistory>().SingleAsync(CancellationToken);
		var count = ((JsonElement)loaded.Changes).GetProperty("count");
		count.GetProperty("prev").GetInt32().Should().Be(15);
		count.GetProperty("new").GetInt32().Should().Be(10);
		loaded.Reasons.Select(reason => reason.Code).Should().Equal("sale", "inventory-correction");
		((JsonElement)loaded.Reasons[0].Values["Quantity"]!).GetInt32().Should().Be(2);

		var columnTypes = await Context.Database
			.SqlQuery<string>(
				$"SELECT pg_typeof(changes)::text || ',' || pg_typeof(reasons)::text AS \"Value\" FROM audit.entity_history WHERE id = {loaded.Id}")
			.SingleAsync(CancellationToken);
		columnTypes.Should().Be("jsonb,jsonb");
	}

	[Fact]
	public async Task Writer_WithoutReason_PersistsEmptyArray()
	{
		await WriteAsync(new EntityHistoryBuilder().BuildEntry());

		var reasons = await Context.Database
			.SqlQuery<string>($"SELECT reasons::text AS \"Value\" FROM audit.entity_history")
			.SingleAsync(CancellationToken);
		reasons.Should().Be("[]");
	}

	private async Task WriteAsync(EntityHistoryEntry entry)
	{
		await using var transaction = await Context.Database.BeginTransactionAsync(CancellationToken);
		await Scope.ServiceProvider.GetRequiredService<IEntityHistoryWriter>().WriteAsync([entry], CancellationToken);
		await transaction.CommitAsync(CancellationToken);
	}
}
