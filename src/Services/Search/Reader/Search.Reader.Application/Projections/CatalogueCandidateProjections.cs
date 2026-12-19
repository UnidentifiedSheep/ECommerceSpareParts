using System.Linq.Expressions;
using Application.Common.Attributes;
using Application.Common.Interfaces.Projections;
using Search.Entities;
using Search.Reader.Application.Dtos.CatalogueCandidates;

namespace Search.Reader.Application.Projections;

[Lifetime(Lifetime.Singleton)]
public sealed class
	CatalogueCandidateDtoProjectionProvider : ProjectionProviderBase<CatalogueCandidate,
	CatalogueCandidateDto>
{
	public override Expression<Func<CatalogueCandidate, CatalogueCandidateDto>> Projection { get; } =
		candidate => new CatalogueCandidateDto
		{
			Id = candidate.Id,
			Sku = candidate.Sku,
			ProducerId = candidate.ProducerId,
			MappedProductId = candidate.MappedProductId,
			Names = candidate.Names
		};
}
