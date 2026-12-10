namespace Api.Common.Models;

internal static class IgnoredRequestPaths
{
	private static readonly string[] Default = ["/health", "/metrics"];

	public static IReadOnlyCollection<string> With(IReadOnlyCollection<string>? paths)
		=> [.. Default, .. paths ?? []];

	public static bool Contains(IReadOnlyCollection<string> paths, string? path)
		=> path is not null && paths.Any(ignored => path.StartsWith(ignored, StringComparison.OrdinalIgnoreCase));
}
