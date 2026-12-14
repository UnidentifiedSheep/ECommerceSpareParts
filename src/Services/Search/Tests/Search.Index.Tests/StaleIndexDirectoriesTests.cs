using FluentAssertions;
using Lucene.Net.Index;
using Lucene.Net.Store;
using Search.Index.Analysis;
using Search.Index.Schemas;
using Directory = System.IO.Directory;

namespace Search.Index.Tests;

public sealed class StaleIndexDirectoriesTests : IDisposable
{
	private static readonly ProductIndexSchema Schema = new();
	private readonly string _root = Path.Combine(Path.GetTempPath(), $"stale-index-tests-{Guid.NewGuid():N}");

	[Fact]
	public void Find_ReturnsOnlyOlderVersionsOfSameIndex()
	{
		var current = Schema.Version;
		foreach (var name in new[]
				{
					$"products-v{current - 1}",
					$"products-v{current}",
					$"products-v{current + 1}",
					"products-v",
					"products-v-1",
					"products-vX",
					"products-old",
					$"producers-v{current - 1}",
					".sessions"
				})
			Directory.CreateDirectory(Path.Combine(_root, name));

		StaleIndexDirectories.Find(_root, Schema)
			.Select(Path.GetFileName)
			.Should()
			.Equal($"products-v{current - 1}");
	}

	[Fact]
	public void Find_MissingRoot_ReturnsNothing()
		=> StaleIndexDirectories.Find(_root, Schema).Should().BeEmpty();

	[Fact]
	public void FindPrevious_ReturnsNewestOlderVersionWithIndex()
	{
		var current = Schema.Version;
		CreateIndex($"products-v{current - 1}");
		Directory.CreateDirectory(Path.Combine(_root, $"products-v{current - 1}x"));
		CreateIndex($"products-v{current + 1}");
		CreateIndex($"producers-v{current - 1}");

		Path.GetFileName(StaleIndexDirectories.FindPrevious(_root, Schema)).Should().Be($"products-v{current - 1}");
	}

	[Fact]
	public void FindPrevious_IgnoresDirectoryWithoutIndex()
	{
		Directory.CreateDirectory(Path.Combine(_root, $"products-v{Schema.Version - 1}"));

		StaleIndexDirectories.FindPrevious(_root, Schema).Should().BeNull();
	}

	private void CreateIndex(string name)
	{
		using var directory = FSDirectory.Open(new DirectoryInfo(Path.Combine(_root, name)));
		using var writer = new IndexWriter(directory, new IndexWriterConfig(CatalogueAnalyzers.Version, Schema.Analyzer));
		writer.Commit();
	}

	public void Dispose()
	{
		if (Directory.Exists(_root))
			Directory.Delete(_root, recursive: true);
	}
}
