namespace S3.Core.Models;

public record S3ObjectDto
{
	public required long Size { get; init; }

	public required string Key { get; init; }

	public required DateTime? LastModified { get; init; }

	public string? ETag { get; init; }
}
