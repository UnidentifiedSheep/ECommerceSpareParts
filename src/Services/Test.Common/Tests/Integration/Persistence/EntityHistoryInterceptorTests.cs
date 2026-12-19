using System.Text.Json;
using Application.Common.Interfaces.History;
using Domain.CommonEntities.History;
using Domain.CommonEnums;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Persistence.History;
using Persistence.Interfaces;
using Security.Core.Interfaces;
using Tests.Integration;
using Tests.Persistence.Entities;
using Tests.Stubs;
using Tests.TestContainers.Combined;

namespace Tests.Tests.Integration.Persistence;

public sealed class EntityHistoryInterceptorTests(CombinedContainerFixture fixture)
	: CommonLayerIntegrationTest(fixture)
{
	private readonly Guid _userId = Guid.NewGuid();

	public override async ValueTask InitializeAsync()
	{
		await base.InitializeAsync();
		((UserContextMock)Scope.ServiceProvider.GetRequiredService<IUserContext>()).SetUserId(_userId);
	}

	[Fact]
	public async Task Create_WritesParentAndChildrenWithStoreGeneratedKeys()
	{
		var parent = new HistoryTestParent("first") { Secret = "hidden" };
		parent.AddChild(5);
		parent.AddChild(7);

		await SaveInTransactionAsync(() => Context.Add(parent));

		var histories = await LoadAsync();
		histories.Should().HaveCount(3);
		histories.Should().OnlyContain(history =>
			history.Operation == EntityHistoryOperation.Create &&
			history.AggregateType == nameof(HistoryTestParent) &&
			history.AggregateKey == $"[{parent.Id}]" &&
			history.ActorId == _userId);
		histories.Select(history => history.ChangeSetId).Distinct().Should().ContainSingle();

		var parentHistory = histories.Single(history => history.EntityType == nameof(HistoryTestParent));
		parentHistory.EntityKey.Should().Be($"[{parent.Id}]");
		parentHistory.Changes.Keys.Should().BeEquivalentTo("name", "status");
		New(parentHistory, "name").GetString().Should().Be("first");
		New(parentHistory, "status").GetString().Should().Be(nameof(HistoryTestStatus.Draft));

		histories.Where(history => history.EntityType == nameof(HistoryTestChild))
			.Select(history => history.EntityKey)
			.Should()
			.BeEquivalentTo(parent.Children.Select(child => $"[{child.Id}]"));
	}

	[Fact]
	public async Task Update_WritesOnlyChangedTrackedProperties()
	{
		var parent = await CreateParentAsync();

		await SaveInTransactionAsync(() =>
		{
			parent.Name = "second";
			parent.Secret = "changed";
		});

		var history = (await LoadAsync()).Single();
		history.Operation.Should().Be(EntityHistoryOperation.Update);
		history.Changes.Keys.Should().Equal("name");
		Old(history, "name").GetString().Should().Be("first");
		New(history, "name").GetString().Should().Be("second");
	}

	[Fact]
	public async Task Update_OnlyIgnoredProperty_WritesNothing()
	{
		var parent = await CreateParentAsync();

		await SaveInTransactionAsync(() => parent.Secret = "changed");

		(await LoadAsync()).Should().BeEmpty();
	}

	[Fact]
	public async Task Reason_IsAttachedToChange()
	{
		var parent = await CreateParentAsync();
		var reason = new EntityHistoryReason("confirmed").With("Sale", new HistorySource<int>("Sale"), 10);

		await SaveInTransactionAsync(() => parent.Confirm(reason));

		var history = (await LoadAsync()).Single();
		history.Reasons.Should().BeEquivalentTo([reason]);
		New(history, "status").GetString().Should().Be(nameof(HistoryTestStatus.Confirmed));
	}

	[Fact]
	public async Task Reason_OnUnchangedEntity_WritesUpdateWithoutChanges()
	{
		var parent = await CreateParentAsync();

		await SaveInTransactionAsync(() => parent.Touch(new EntityHistoryReason("child-added")));

		var history = (await LoadAsync()).Single();
		history.Operation.Should().Be(EntityHistoryOperation.Update);
		history.Changes.Should().BeEmpty();
		history.Reasons.Should().BeEquivalentTo([new EntityHistoryReason("child-added")]);
	}

	[Fact]
	public async Task Delete_WritesOldValuesUnderAggregate()
	{
		var parent = await CreateParentAsync(3);
		var child = parent.Children.Single();

		await SaveInTransactionAsync(() => Context.Remove(child));

		var history = (await LoadAsync()).Single();
		history.Operation.Should().Be(EntityHistoryOperation.Delete);
		history.EntityKey.Should().Be($"[{child.Id}]");
		history.AggregateKey.Should().Be($"[{parent.Id}]");
		Old(history, "value").GetInt32().Should().Be(3);
		history.Changes["value"].New.Should().BeNull();
	}

	[Fact]
	public async Task Save_WithoutTransaction_Throws()
	{
		Context.Add(new HistoryTestParent("first"));

		var act = () => Context.SaveChangesAsync(CancellationToken);

		await act.Should().ThrowAsync<InvalidOperationException>();
		Context.ChangeTracker.Clear();
		(await Context.Set<HistoryTestParent>().AnyAsync(CancellationToken)).Should().BeFalse();
	}

	[Fact]
	public async Task Rollback_DiscardsHistory()
	{
		await using (var transaction = await Context.Database.BeginTransactionAsync(CancellationToken))
		{
			Context.Add(new HistoryTestParent("first"));
			await Context.SaveChangesAsync(CancellationToken);
			await transaction.RollbackAsync(CancellationToken);
		}

		Context.ChangeTracker.Clear();
		(await LoadAsync()).Should().BeEmpty();
	}

	[Fact]
	public async Task NotConfiguredEntity_WritesNothingAndNeedsNoTransaction()
	{
		Context.Add(new TestMetadataEntity());

		await Context.SaveChangesAsync(CancellationToken);

		(await LoadAsync()).Should().BeEmpty();
	}

	[Fact]
	public async Task Writer_UsesScopeChangeSetAndActor()
	{
		var writer = Scope.ServiceProvider.GetRequiredService<IEntityHistoryWriter>();
		var scope = Scope.ServiceProvider.GetRequiredService<IEntityHistoryScope>();
		var entry = new EntityHistoryEntry(
			nameof(HistoryTestChild),
			"[1]",
			nameof(HistoryTestParent),
			"[2]",
			EntityHistoryOperation.Update,
			new Dictionary<string, EntityPropertyChange> { ["value"] = new(1, 2) },
			[new EntityHistoryReason("product.merged").With("Product", new HistorySource<int>("Product"), 3)]);

		await using (var transaction = await Context.Database.BeginTransactionAsync(CancellationToken))
		{
			await writer.WriteAsync([entry], CancellationToken);
			await transaction.CommitAsync(CancellationToken);
		}

		var history = (await LoadAsync()).Single();
		history.ChangeSetId.Should().Be(scope.ChangeSetId);
		history.ActorId.Should().Be(_userId);
		history.Reasons.Should().BeEquivalentTo(entry.Reasons);
		New(history, "value").GetInt32().Should().Be(2);
	}

	private async Task<HistoryTestParent> CreateParentAsync(params int[] children)
	{
		var parent = new HistoryTestParent("first");
		foreach (var child in children)
			parent.AddChild(child);

		await SaveInTransactionAsync(() => Context.Add(parent));
		await Context.Set<EntityHistory>().ExecuteDeleteAsync(CancellationToken);
		return parent;
	}

	private async Task SaveInTransactionAsync(Action change)
	{
		await using var transaction = await Context.Database.BeginTransactionAsync(CancellationToken);
		change();
		await Context.SaveChangesAsync(CancellationToken);
		await transaction.CommitAsync(CancellationToken);
	}

	private Task<List<EntityHistory>> LoadAsync()
		=> Context.Set<EntityHistory>().AsNoTracking().ToListAsync(CancellationToken);

	private static JsonElement Old(EntityHistory history, string property)
		=> (JsonElement)history.Changes[property].Old!;

	private static JsonElement New(EntityHistory history, string property)
		=> (JsonElement)history.Changes[property].New!;
}
