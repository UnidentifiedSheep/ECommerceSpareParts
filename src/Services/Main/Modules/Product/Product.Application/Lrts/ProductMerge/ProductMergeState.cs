using System.Text.Json.Serialization;
using Application.Common.Interfaces;

namespace Main.Modules.Product.Application.Lrts.ProductMerge;

public record ProductMergeState
{
	[JsonPropertyName("source")]
	public ProductMergeSnapshot? Source { get; init; }

	[JsonPropertyName("target")]
	public ProductMergeSnapshot? Target { get; init; }

	[JsonPropertyName("mergedRows")]
	public Dictionary<string, int> MergedRows { get; init; } = [];
}

public record ProductMergeSnapshot
{
	[JsonPropertyName("sku")]
	public required string Sku { get; init; }

	[JsonPropertyName("name")]
	public required string Name { get; init; }

	[JsonPropertyName("producer")]
	public required string Producer { get; init; }
}

public record ProductMergeInputState : IInputState
{
	[JsonPropertyName("sourceId")]
	public required int SourceId { get; init; }

	[JsonPropertyName("targetId")]
	public required int TargetId { get; init; }

	[JsonPropertyName("notifyUserId")]
	public Guid? NotifyUserId { get; init; }

	[JsonPropertyName("culture")]
	public string? Culture { get; init; }

	public void ValidateState()
	{
		if (SourceId <= 0 || TargetId <= 0)
			throw new InvalidOperationException("Product ids must be greater than zero.");
		if (SourceId == TargetId)
			throw new InvalidOperationException("Product cannot be merged with itself.");
		if (NotifyUserId == Guid.Empty)
			throw new InvalidOperationException("Notify user id must not be empty.");
	}
}
