using System.Buffers;
using System.Buffers.Binary;

namespace Search.Index.Fields;

public static class KeyedSummaryCodec
{
	private const int MaxEntrySize = 5 + sizeof(double);

	public static void Write(ArrayBufferWriter<byte> writer, int key, double? number)
	{
		ArgumentOutOfRangeException.ThrowIfNegative(key);

		var span = writer.GetSpan(MaxEntrySize);
		var header = ((uint)key << 1) | (number.HasValue ? 1u : 0u);
		var length = 0;
		while (header >= 0x80)
		{
			span[length++] = (byte)(header | 0x80);
			header >>= 7;
		}

		span[length++] = (byte)header;
		if (number is { } value)
		{
			BinaryPrimitives.WriteDoubleLittleEndian(span[length..], value);
			length += sizeof(double);
		}

		writer.Advance(length);
	}

	public static KeyedSummaryReader Read(ReadOnlySpan<byte> summary) => new(summary);
}

public ref struct KeyedSummaryReader(ReadOnlySpan<byte> summary)
{
	private ReadOnlySpan<byte> _remaining = summary;

	public bool TryRead(out int key, out double? number)
	{
		if (_remaining.IsEmpty)
		{
			key = 0;
			number = null;
			return false;
		}

		uint header = 0;
		var shift = 0;
		var position = 0;
		byte current;
		do
		{
			current = _remaining[position++];
			header |= (uint)(current & 0x7F) << shift;
			shift += 7;
		} while ((current & 0x80) != 0);

		key = (int)(header >> 1);
		if ((header & 1) == 0)
		{
			number = null;
			_remaining = _remaining[position..];
			return true;
		}

		number = BinaryPrimitives.ReadDoubleLittleEndian(_remaining[position..]);
		_remaining = _remaining[(position + sizeof(double))..];
		return true;
	}
}
