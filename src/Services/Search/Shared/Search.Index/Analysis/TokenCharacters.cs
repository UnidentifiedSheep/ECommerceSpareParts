using System.Text;

namespace Search.Index.Analysis;

internal static class TokenCharacters
{
	public static bool IsLetterOrDigit(int codePoint)
	{
		if (!Rune.IsValid(codePoint)) return false;
		var rune = new Rune(codePoint);
		return Rune.IsLetter(rune) || Rune.IsDigit(rune);
	}
}
