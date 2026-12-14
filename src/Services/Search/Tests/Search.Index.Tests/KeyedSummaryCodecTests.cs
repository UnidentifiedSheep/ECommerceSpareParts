using System.Buffers;
using FluentAssertions;
using Search.Index.Fields;

namespace Search.Index.Tests;

public class KeyedSummaryCodecTests
{
	[Fact]
	public void Read_ReturnsWrittenEntriesInOrder()
	{
		(int Key, double? Number)[] entries =
		[
			(0, null),
			(63, 1.5),
			(64, null),
			(8191, -2.25),
			(8192, 0),
			(1_048_576, double.MaxValue),
			(int.MaxValue, null)
		];
		var writer = new ArrayBufferWriter<byte>();
		foreach (var (key, number) in entries)
			KeyedSummaryCodec.Write(writer, key, number);

		ReadAll(writer.WrittenSpan).Should().Equal(entries);
	}

	[Theory]
	[InlineData(63, 1)]
	[InlineData(64, 2)]
	[InlineData(8191, 2)]
	[InlineData(8192, 3)]
	[InlineData(int.MaxValue, 5)]
	public void Write_UsesVariableLengthKey(int key, int expectedLength)
	{
		var writer = new ArrayBufferWriter<byte>();

		KeyedSummaryCodec.Write(writer, key, null);

		writer.WrittenCount.Should().Be(expectedLength);
	}

	[Fact]
	public void Write_AppendsNumberAfterKey()
	{
		var writer = new ArrayBufferWriter<byte>();

		KeyedSummaryCodec.Write(writer, 5, 3.5);

		writer.WrittenCount.Should().Be(1 + sizeof(double));
	}

	[Fact]
	public void Write_RejectsNegativeKey()
	{
		var act = () => KeyedSummaryCodec.Write(new ArrayBufferWriter<byte>(), -1, null);

		act.Should().Throw<ArgumentOutOfRangeException>();
	}

	[Fact]
	public void Read_EmptySummary_ReturnsNothing()
		=> ReadAll([]).Should().BeEmpty();

	private static List<(int Key, double? Number)> ReadAll(ReadOnlySpan<byte> summary)
	{
		var result = new List<(int, double?)>();
		var reader = KeyedSummaryCodec.Read(summary);
		while (reader.TryRead(out var key, out var number))
			result.Add((key, number));
		return result;
	}
}
