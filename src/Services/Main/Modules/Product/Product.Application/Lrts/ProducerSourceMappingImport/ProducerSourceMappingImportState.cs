using System.Text.Json.Serialization;
using Application.Common.Interfaces;
using Main.Modules.Product.Application.Lrts.Base;
using SchemaGeneration.Abstractions.Attributes;
using SchemaGeneration.Abstractions.Enums;

namespace Main.Modules.Product.Application.Lrts.ProducerSourceMappingImport;

public record ProducerSourceMappingImportState : ProducerSourceMappingImportInputState,
	ICsvImportState<ProducerSourceMappingImportState>
{
	[JsonPropertyName("errors")]
	public List<CsvImportError> Errors { get; init; } = [];

	[JsonPropertyName("checkpoint")]
	public CsvImportCheckpoint? Checkpoint { get; init; }

	public ProducerSourceMappingImportState WithCheckpoint(CsvImportCheckpoint checkpoint)
		=> this with
		{
			Checkpoint = checkpoint
		};
}

[CsvSchema(typeof(ProducerSourceMappingImportLrt.ProducerSourceMappingCsvDto))]
public record ProducerSourceMappingImportInputState : IInputState, ICsvImportInputState
{
	[SchemaAccepts(".csv")]
	[SchemaInputControl(InputControlType.UploadFile)]
	[RequiredSchemaField]
	[SchemaFieldDescription("file_name_description")]
	[SchemaFieldLabel("file_name")]
	[JsonPropertyName("fileName")]
	public required string FileName { get; init; }

	public void ValidateState()
	{
		if (!FileName.EndsWith(".csv", StringComparison.InvariantCulture))
			throw new InvalidOperationException(
				"Producer source mapping import state error. " + "File name should end with .csv");
	}
}
