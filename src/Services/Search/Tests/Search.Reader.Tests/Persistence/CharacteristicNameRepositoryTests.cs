using FluentAssertions;
using Search.Entities;

namespace Search.Reader.Tests.Persistence;

public sealed class CharacteristicNameRepositoryTests : IAsyncLifetime
{
	private static readonly DateTime Now = new(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);
	private readonly SearchIndexes _indexes = new();

	private static CancellationToken Token => TestContext.Current.CancellationToken;

	public ValueTask InitializeAsync() => _indexes.InitializeAsync();

	public ValueTask DisposeAsync() => _indexes.DisposeAsync();

	[Fact]
	public async Task GetNames_FollowsReplication()
	{
		await Apply(Characteristic(1, "Thread"), Characteristic(2, "Material"), Characteristic(3, "Removed"));
		await _indexes.CharacteristicWriter.Delete([3], Token);
		_indexes.Sync();

		_indexes.CharacteristicNames.GetNames()
			.Should()
			.BeEquivalentTo(new Dictionary<int, string> { [1] = "Thread", [2] = "Material" });

		await Apply(Characteristic(1, "Thread size", Now.AddSeconds(1)));

		_indexes.CharacteristicNames.GetNames()[1].Should().Be("Thread size");
	}

	[Fact]
	public void GetNames_WithEmptyIndex_IsEmpty()
		=> _indexes.CharacteristicNames.GetNames().Should().BeEmpty();

	private async Task Apply(params Characteristic[] characteristics)
	{
		await _indexes.CharacteristicWriter.Apply(characteristics, Token);
		_indexes.Sync();
	}

	private static Characteristic Characteristic(int id, string name, DateTime? updatedAt = null)
		=> new() { Id = id, Name = name, UpdatedAt = updatedAt ?? Now };
}
