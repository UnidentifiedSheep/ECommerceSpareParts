using HotChocolate;
using Main.Modules.History.Abstractions.Models;

namespace Main.Api.GraphQl.History;

[GraphQLName("HistoryEntry")]
public sealed record GqlHistoryEntry([property: GraphQLIgnore] HistoryEntryReadModel Entry)
{
	[GraphQLName("id")]
	public Guid Id => Entry.Id;

	[GraphQLName("entityType")]
	public string EntityType => Entry.Entity.Type;

	[GraphQLName("entityKey")]
	public string EntityKey => Entry.Entity.Key;

	[GraphQLName("operation")]
	public HistoryOperation Operation => Entry.Operation;

	[GraphQLName("fields")]
	[GraphQLType("HistoryFields!")]
	public object Fields => Entry.Fields;

	[GraphQLName("reasons")]
	public IReadOnlyList<GqlHistoryReason> Reasons => Entry.Reasons.Select(reason => new GqlHistoryReason(reason)).ToArray();
}
