namespace S3.Core.Models;

public sealed record S3ObjectMetadata(string Key, bool Exists, string? ETag);
