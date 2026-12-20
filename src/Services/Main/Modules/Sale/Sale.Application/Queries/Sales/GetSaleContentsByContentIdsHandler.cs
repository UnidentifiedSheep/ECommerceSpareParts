using Application.Common.Extensions;
using Application.Common.Interfaces.Cqrs;
using Application.Common.Interfaces.Projections;
using Application.Common.Interfaces.Repositories;
using Main.Entities.Sale.Sale;
using Main.Modules.Sale.Application.Dtos.Sale;
using Microsoft.EntityFrameworkCore;

namespace Main.Modules.Sale.Application.Queries.Sales;

public sealed record GetSaleContentsByContentIdsQuery : IQuery<GetSaleContentsByContentIdsResult>
{
	public GetSaleContentsByContentIdsQuery(IEnumerable<int> ids) => Ids = ids.Distinct().ToArray();

	public IReadOnlyList<int> Ids { get; }
}

public sealed record GetSaleContentsByContentIdsResult(IReadOnlyDictionary<int, SaleContentDto> Contents);

public sealed class GetSaleContentsByContentIdsHandler(
	IReadRepository<SaleContent, int> repository,
	IProjectionProvider<SaleContent, SaleContentDto> projection)
	: IQueryHandler<GetSaleContentsByContentIdsQuery, GetSaleContentsByContentIdsResult>
{
	public async Task<GetSaleContentsByContentIdsResult> Handle(
		GetSaleContentsByContentIdsQuery request,
		CancellationToken cancellationToken)
	{
		if (request.Ids.Count == 0)
			return new GetSaleContentsByContentIdsResult(new Dictionary<int, SaleContentDto>());

		var contents = await repository.Query
			.Where(content => request.Ids.Contains(content.Id))
			.Project(projection)
			.ToDictionaryAsync(content => content.Id, cancellationToken);

		return new GetSaleContentsByContentIdsResult(contents);
	}
}
