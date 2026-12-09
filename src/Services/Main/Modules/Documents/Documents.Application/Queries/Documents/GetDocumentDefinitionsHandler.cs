using Application.Common.Interfaces.Cqrs;
using Enums;
using Locan.Core.Interfaces.Localizers;
using Main.Application.Document.Interfaces.Document;
using Main.Modules.Documents.Application.Dtos.Documents;
using NamedObject.Core.Interfaces;
using SchemaGeneration.Abstractions;

namespace Main.Modules.Documents.Application.Queries.Documents;

public sealed record GetDocumentDefinitionsQuery : IQuery<GetDocumentDefinitionsResult>;

public sealed record GetDocumentDefinitionsResult(IReadOnlyList<DocumentDefinitionDto> Definitions);

public sealed class GetDocumentDefinitionsHandler(
	INamedObjectRegistry<IDocumentDefinition> registry,
	IContextualLocalizer localizer,
	ISchemaGenerator schemaGenerator)
	: IQueryHandler<GetDocumentDefinitionsQuery, GetDocumentDefinitionsResult>
{
	public Task<GetDocumentDefinitionsResult> Handle(
		GetDocumentDefinitionsQuery request,
		CancellationToken cancellationToken)
	{
		var definitions = registry.All
			.Select(definition => new DocumentDefinitionDto
			{
				SystemName = definition.SystemName,
				DocumentGroup = definition.DocumentGroup,
				Name = localizer.Get(definition.NameLocalizationMessage),
				Description = localizer.Get(definition.DescriptionLocalizationMessage),
				SupportedDocumentTypes = Enum.GetValues<DocumentType>()
					.Where(definition.SupportsDocumentType)
					.ToArray(),
				RequestSchema = schemaGenerator.Generate(definition.RequestType),
				TemplateSchema = schemaGenerator.Generate(definition.SchemaType)
			})
			.OrderBy(definition => definition.DocumentGroup, StringComparer.OrdinalIgnoreCase)
			.ThenBy(definition => definition.SystemName, StringComparer.OrdinalIgnoreCase)
			.ToArray();

		return Task.FromResult(new GetDocumentDefinitionsResult(definitions));
	}
}
