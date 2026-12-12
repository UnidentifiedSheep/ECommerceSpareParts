using System.Buffers;

namespace Search.Reader.Persistence.Highlighting;

internal static class HighlightMarker
{
	public const string Start = "[[[";

	public const string End = "]]]";

	private const int StackLimit = 512;

	public static string Mark(string value, ReadOnlySpan<(int Start, int End)> ranges)
	{
		var length = value.Length + ranges.Length * (Start.Length + End.Length);
		char[]? rented = null;
		var buffer = length <= StackLimit ? stackalloc char[length] : rented = ArrayPool<char>.Shared.Rent(length);
		try
		{
			var source = value.AsSpan();
			var written = 0;
			var position = 0;
			foreach (var (start, end) in ranges)
			{
				source[position..start].CopyTo(buffer[written..]);
				written += start - position;
				Start.CopyTo(buffer[written..]);
				written += Start.Length;
				source[start..end].CopyTo(buffer[written..]);
				written += end - start;
				End.CopyTo(buffer[written..]);
				written += End.Length;
				position = end;
			}

			source[position..].CopyTo(buffer[written..]);
			return new string(buffer[..length]);
		}
		finally
		{
			if (rented is not null) ArrayPool<char>.Shared.Return(rented);
		}
	}
}
