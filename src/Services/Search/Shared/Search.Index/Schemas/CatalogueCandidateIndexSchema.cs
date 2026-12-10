using Search.Entities;
using Search.Index.Fields;

namespace Search.Index.Schemas;

public sealed class CatalogueCandidateIndexSchema : IndexSchema<CatalogueCandidate>
{
	public CatalogueCandidateIndexSchema()
	{
		Id = MapId(candidate => candidate.Id);
		NormalizedSku = MapKeyword(candidate => candidate.NormalizedSku)
			.Lowercase()
			.Sortable()
			.WithPrefix()
			.WithContains();
		Names = MapTexts(candidate => candidate.Names).WithKeyword();
		ProducerId = MapInt32(candidate => candidate.ProducerId).Sortable();
		MappedProductId = MapInt32(candidate => candidate.MappedProductId).TrackExistence();
	}

	public override string IndexName => "catalogue-candidates";

	public override int Version => 1;

	public IdIndexField<CatalogueCandidate, Guid> Id { get; }

	public KeywordIndexField<CatalogueCandidate> NormalizedSku { get; }

	public TextIndexField<CatalogueCandidate> Names { get; }

	public Int32IndexField<CatalogueCandidate> ProducerId { get; }

	public Int32IndexField<CatalogueCandidate> MappedProductId { get; }
}
