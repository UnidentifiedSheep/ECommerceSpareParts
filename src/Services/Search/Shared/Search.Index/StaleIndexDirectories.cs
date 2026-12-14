using System.Globalization;
using Lucene.Net.Index;
using Lucene.Net.Store;
using Directory = System.IO.Directory;

namespace Search.Index;

public static class StaleIndexDirectories
{
	public static IReadOnlyList<string> Find<TEntity>(string root, IndexSchema<TEntity> schema) where TEntity : class
		=> Older(root, schema).Select(item => item.Path).ToArray();

	public static string? FindPrevious<TEntity>(string root, IndexSchema<TEntity> schema) where TEntity : class
		=> Older(root, schema)
			.OrderByDescending(item => item.Version)
			.Select(item => item.Path)
			.FirstOrDefault(HasIndex);

	private static IEnumerable<(string Path, int Version)> Older<TEntity>(string root, IndexSchema<TEntity> schema)
		where TEntity : class
	{
		if (!Directory.Exists(root))
			yield break;

		var prefix = $"{schema.IndexName}-v";
		foreach (var path in Directory.EnumerateDirectories(root))
		{
			var name = Path.GetFileName(path);
			if (name.StartsWith(prefix, StringComparison.Ordinal) &&
				int.TryParse(name.AsSpan(prefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out var version) &&
				version < schema.Version)
				yield return (path, version);
		}
	}

	private static bool HasIndex(string path)
	{
		using var directory = FSDirectory.Open(new DirectoryInfo(path));
		return DirectoryReader.IndexExists(directory);
	}
}
