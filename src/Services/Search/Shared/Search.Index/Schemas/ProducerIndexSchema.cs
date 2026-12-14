using Search.Entities;
using Search.Index.Analysis;
using Search.Index.Fields;

namespace Search.Index.Schemas;

public sealed class ProducerIndexSchema : IndexSchema<Producer>
{
	public ProducerIndexSchema()
	{
		Id = MapId(producer => producer.Id);
		Name = MapText(producer => producer.Name, CatalogueAnalyzers.Contains).WithKeyword();
		Name.Keyword.Sortable();
		Aliases = MapTexts(
			producer => producer.Aliases.Select(alias => alias.Alias),
			CatalogueAnalyzers.Contains,
			name: "aliases.alias");
	}

	public override string IndexName => "producers";

	public override int Version => 2;

	public IdIndexField<Producer, int> Id { get; }

	public TextIndexField<Producer> Name { get; }

	public TextIndexField<Producer> Aliases { get; }
}
