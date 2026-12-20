using HotChocolate;

namespace Main.Api.GraphQl.Types.Inputs.Order;

[GraphQLName("GetOpenOrderItemsInput")]
public sealed record GqlGetOpenOrderItemsInput
{
	[GraphQLName("organizationId")]
	public required Guid OrganizationId { get; init; }

	[GraphQLName("productIds")]
	public required IReadOnlyCollection<int> ProductIds { get; init; }

	[GraphQLName("storageCode")]
	public string? StorageCode { get; init; }
}
