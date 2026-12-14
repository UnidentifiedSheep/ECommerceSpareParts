using System.Buffers;
using System.Text.RegularExpressions;
using Slugify;

namespace Extensions;

public static partial class NormalizationExtensions
{

	private const string LookalikeLetters = "АВЕКМНОРСТХУІЈЅаеорсухіјѕΑΒΕΖΗΙΚΜΝΟΡΤΥΧοİı";
	private const string LatinLetters = "ABEKMHOPCTXYIJSaeopcyxijsABEZHIKMNOPTYXoIi";

	private static readonly SearchValues<char> Lookalikes = SearchValues.Create(LookalikeLetters);

	private static readonly SlugHelper Helper = new SlugHelperForNonAsciiLanguages();
	[GeneratedRegex(@"\D")]
	public static partial Regex OnlyDigitsRegex();

	public static string ToNormalizedEmail(this string email) => email.Trim().ToUpperInvariant();

	public static string ToNormalizedPhoneNumber(this string source)
	{
		if (string.IsNullOrWhiteSpace(source))
			return source;
		return OnlyDigitsRegex().Replace(source.Trim(), "");
	}

	public static string ToNormalizedPermission(this string permission)
		=> permission.ToUpperInvariant().Replace('_', '.');

	public static string ToNormalized(this string source) => source.Trim().ToUpperInvariant().ReplaceLookalikesWithLatin();

	public static string ReplaceLookalikesWithLatin(this string source)
	{
		var index = source.AsSpan().IndexOfAny(Lookalikes);
		if (index < 0)
			return source;

		return string.Create(
			source.Length,
			(source, index),
			static (buffer, state) =>
			{
				state.source.AsSpan().CopyTo(buffer);
				for (var i = state.index; i < buffer.Length; i++)
				{
					var position = LookalikeLetters.IndexOf(buffer[i]);
					if (position >= 0)
						buffer[i] = LatinLetters[position];
				}
			});
	}

	public static bool IsNormalizedCharacter(char character)
		=> character is >= 'a' and <= 'z' or >= 'A' and <= 'Z' or >= '0' and <= '9' or >= 'а' and <= 'я' or
			>= 'А' and <= 'Я';

	public static string OnlyCharacterToUpper(this string source) => OnlyCharacter(source, upper: true);

	public static string OnlyCharacterToLower(this string source) => OnlyCharacter(source, upper: false);

	public static string ToSlug(this string value) => Helper.GenerateSlug(value);

	private static string OnlyCharacter(string source, bool upper)
	{
		var length = 0;
		foreach (var character in source)
			if (IsNormalizedCharacter(character))
				length++;

		return string.Create(
			length,
			(source, upper),
			static (buffer, state) =>
			{
				var position = 0;
				foreach (var character in state.source)
					if (IsNormalizedCharacter(character))
						buffer[position++] = state.upper
							? char.ToUpperInvariant(character)
							: char.ToLowerInvariant(character);
			});
	}
}
