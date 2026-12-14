using System.ComponentModel.DataAnnotations;

namespace Search.Abstractions.Options;

public sealed record SearchWriterOptions
{
	public const string SectionName = "SearchWriter";

	[Required]
	public required string IndexPath { get; init; }

	[Range(1, 100_000)]
	public int QueueCapacity { get; init; } = 10_000;

	[Range(1, 10_000)]
	public int MaxBatchSize { get; init; } = 500;

	public TimeSpan PublishInterval { get; init; } = TimeSpan.FromSeconds(1);

	public bool ReindexFromPreviousVersion { get; init; } = true;
}
