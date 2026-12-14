using Enums;
using GraphQL.Common.Attributes;
using GraphQL.Common.Extensions;
using HotChocolate;
using HotChocolate.Types.Composite;
using Main.Api.GraphQl.DataLoaders;
using Main.Api.GraphQl.Types.Inputs.Product;
using Main.Api.GraphQl.Types.Product;
using Main.Modules.Product.Abstractions.Dtos.Product;
using Main.Modules.Product.Application.Dtos.Product;
using Main.Modules.Product.Application.Queries.Characteristics.GetCharacteristics;
using MediatR;

namespace Main.Api.GraphQl.Queries;

public sealed class CharacteristicQueries
{
	[GraphQLName("byId")]
	[RequireAllPermissions(PermissionCodes.ARTICLES_GET_MAIN)]
	[Lookup]
	public async Task<GqlCharacteristic?> GetCharacteristicByIdAsync(
		ICharacteristicByIdDataLoader loader,
		int id,
		CancellationToken cancellationToken)
		=> await loader.LoadAsync(id, cancellationToken) is { } characteristic
			? new GqlCharacteristic(characteristic)
			: null;

	[GraphQLName("byIds")]
	[RequireAllPermissions(PermissionCodes.ARTICLES_DETAILS_GET)]
	public async Task<IReadOnlyList<GqlCharacteristic>> GetCharacteristicsByIdsAsync(
		ICharacteristicByIdDataLoader loader,
		IReadOnlyCollection<int> ids,
		CancellationToken cancellationToken)
		=> (await loader.LoadAsync(ids, cancellationToken))
			.OfType<CharacteristicDto>()
			.Select(characteristic => new GqlCharacteristic(characteristic))
			.ToList();

	[GraphQLName("search")]
	[RequireAllPermissions(PermissionCodes.ARTICLES_DETAILS_GET)]
	public async Task<IReadOnlyList<GqlCharacteristic>> SearchAsync(
		GqlSearchCharacteristicsInput input,
		ISender sender,
		CancellationToken cancellationToken)
	{
		var result = await sender.Send(
			new GetCharacteristicsQuery(
				input.SearchTerm,
				input.SortBy.ToSortExpressions(),
				input.Pagination),
			cancellationToken);

		return result.Characteristics
			.Select(characteristic => new GqlCharacteristic(characteristic))
			.ToArray();
	}
}
