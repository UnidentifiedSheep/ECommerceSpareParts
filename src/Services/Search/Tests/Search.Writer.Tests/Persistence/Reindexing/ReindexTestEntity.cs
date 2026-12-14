namespace Search.Writer.Tests.Persistence.Reindexing;

public sealed record ReindexTestEntity
{
	public required int Id { get; init; }

	public required string Name { get; init; }

	public string? Tag { get; init; }
}
