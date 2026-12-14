using System.Globalization;

namespace Search.Index;

public static class StaleIndexDirectories
{
	public static IReadOnlyList<string> Find<TEntity>(string root, IndexSchema<TEntity> schema) where TEntity : class
	{
		if (!Directory.Exists(root))
			return [];

		var prefix = $"{schema.IndexName}-v";
		return Directory.EnumerateDirectories(root)
			.Where(path => IsOlderVersion(Path.GetFileName(path), prefix, schema.Version))
			.ToArray();
	}

	private static bool IsOlderVersion(string name, string prefix, int currentVersion)
		=> name.StartsWith(prefix, StringComparison.Ordinal) &&
			int.TryParse(name.AsSpan(prefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out var version) &&
			version < currentVersion;
}
