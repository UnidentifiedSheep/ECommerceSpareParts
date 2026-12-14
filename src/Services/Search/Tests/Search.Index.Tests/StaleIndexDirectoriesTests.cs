using FluentAssertions;
using Search.Index.Schemas;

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

	public void Dispose()
	{
		if (Directory.Exists(_root))
			Directory.Delete(_root, recursive: true);
	}
}
