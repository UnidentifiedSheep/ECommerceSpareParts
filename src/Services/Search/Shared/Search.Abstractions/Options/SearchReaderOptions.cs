using System.ComponentModel.DataAnnotations;

namespace Search.Abstractions.Options;

public sealed record SearchReaderOptions
{
	public const string SectionName = "SearchReader";

	[Required]
	public required string IndexPath { get; init; }

	[Required]
	public required string WriterUrl { get; init; }

	public TimeSpan PollInterval { get; init; } = TimeSpan.FromSeconds(2);
}
