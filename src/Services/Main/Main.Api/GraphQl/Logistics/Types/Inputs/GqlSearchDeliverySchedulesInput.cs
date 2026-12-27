using GraphQL.Common.Types;
using HotChocolate;
using MarketSources.Models;

namespace Main.Api.GraphQl.Logistics.Types.Inputs;

[GraphQLName("SearchDeliverySchedulesInput")]
public sealed record GqlSearchDeliverySchedulesInput
{
	[GraphQLName("suppliers")]
	public IReadOnlyCollection<MarketSourceKey> Suppliers { get; init; } = [];

	[GraphQLName("storageCode")]
	public string? StorageCode { get; init; }

	[GraphQLName("pagination")]
	public required GqlPagination Pagination { get; init; }
}
