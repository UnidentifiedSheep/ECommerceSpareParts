using HotChocolate;
using Main.Api.GraphQl.Types.User;
using Main.Modules.History.Abstractions.Models;

namespace Main.Api.GraphQl.History;

[GraphQLName("HistoryChangeSet")]
public sealed record GqlHistoryChangeSet([property: GraphQLIgnore] HistoryChangeSetReadModel ChangeSet)
{
	[GraphQLName("id")]
	public Guid Id => ChangeSet.Id;

	[GraphQLName("occurredAt")]
	public DateTime OccurredAt => ChangeSet.OccurredAt;

	[GraphQLName("actor")]
	public GqlUser? Actor => ChangeSet.ActorId is { } id ? new GqlUser(id) : null;

	[GraphQLName("entries")]
	public IReadOnlyList<GqlHistoryEntry> Entries => ChangeSet.Entries.Select(entry => new GqlHistoryEntry(entry)).ToArray();
}
