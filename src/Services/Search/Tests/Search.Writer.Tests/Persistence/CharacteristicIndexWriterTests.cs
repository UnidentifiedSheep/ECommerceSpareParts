using FluentAssertions;
using Search.Entities;
using Search.Index.Schemas;
using Search.Writer.Persistence.Writers;

namespace Search.Writer.Tests.Persistence;

public sealed class CharacteristicIndexWriterTests : IAsyncLifetime
{
	private static readonly CharacteristicIndexSchema Schema = new();
	private static readonly DateTime Now = new(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);
	private TestIndex<Characteristic> _index = null!;

	private static CancellationToken Token => TestContext.Current.CancellationToken;

	private CharacteristicIndexWriter Writer => new(_index.Host, Schema);

	public async ValueTask InitializeAsync() => _index = await TestIndex<Characteristic>.Start(Schema);

	public ValueTask DisposeAsync() => _index.DisposeAsync();

	[Fact]
	public async Task Apply_NewerUpdateWins_StaleUpdateIsIgnored()
	{
		await Writer.Apply([Characteristic(1, "Thread", Now)], Token);
		await Writer.Apply([Characteristic(1, "Thread size", Now.AddSeconds(1))], Token);
		await Writer.Apply([Characteristic(1, "Stale", Now.AddSeconds(-1))], Token);

		_index.ReadCommitted().Should().ContainSingle().Which.Name.Should().Be("Thread size");
	}

	[Fact]
	public async Task Delete_RemovesDocument()
	{
		await Writer.Apply([Characteristic(1, "Thread", Now), Characteristic(2, "Material", Now)], Token);

		await Writer.Delete([1], Token);

		_index.ReadCommitted().Should().ContainSingle().Which.Id.Should().Be(2);
	}

	[Fact]
	public async Task Apply_WithinOneBatch_LatestUpdatePerIdWins()
	{
		await Writer.Apply(
			[
				Characteristic(1, "Second", Now.AddSeconds(1)),
				Characteristic(1, "First", Now),
				Characteristic(2, "Material", Now)
			],
			Token);

		_index.ReadCommitted()
			.Select(characteristic => (characteristic.Id, characteristic.Name))
			.Should()
			.BeEquivalentTo([(1, "Second"), (2, "Material")]);
	}

	private static Characteristic Characteristic(int id, string name, DateTime updatedAt)
		=> new() { Id = id, Name = name, UpdatedAt = updatedAt };
}
