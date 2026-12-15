using FluentAssertions;
using Search.Entities;

namespace Search.Reader.Tests.Persistence;

public sealed class CharacteristicRepositoryTests : IAsyncLifetime
{
	private static readonly DateTime Now = new(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);
	private readonly SearchIndexes _indexes = new();

	private static CancellationToken Token => TestContext.Current.CancellationToken;

	public ValueTask InitializeAsync() => _indexes.InitializeAsync();

	public ValueTask DisposeAsync() => _indexes.DisposeAsync();

	[Fact]
	public async Task GetAll_FollowsReplication()
	{
		await Apply(Characteristic(1, "Thread"), Characteristic(2, "Material"), Characteristic(3, "Removed"));
		await _indexes.CharacteristicWriter.Delete([3], Token);
		_indexes.Sync();

		_indexes.Characteristics.GetAll()
			.Values
			.Select(characteristic => (characteristic.Id, characteristic.Name, characteristic.NormalizedName))
			.Should()
			.BeEquivalentTo([(1, "Thread", "thread"), (2, "Material", "material")]);

		await Apply(Characteristic(1, "Thread size", Now.AddSeconds(1)));

		_indexes.Characteristics.GetAll()[1].Name.Should().Be("Thread size");
	}

	[Fact]
	public void GetAll_WithEmptyIndex_IsEmpty()
		=> _indexes.Characteristics.GetAll().Should().BeEmpty();

	private async Task Apply(params Characteristic[] characteristics)
	{
		await _indexes.CharacteristicWriter.Apply(characteristics, Token);
		_indexes.Sync();
	}

	private static Characteristic Characteristic(int id, string name, DateTime? updatedAt = null)
		=> new() { Id = id, Name = name, NormalizedName = name.ToLowerInvariant().Replace(' ', '-'), UpdatedAt = updatedAt ?? Now };
}
