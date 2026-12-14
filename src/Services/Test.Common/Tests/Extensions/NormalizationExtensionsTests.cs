using Extensions;
using FluentAssertions;

namespace Tests.Tests.Extensions;

public class NormalizationExtensionsTests
{
	[Theory]
	[InlineData("М10", "M10")]
	[InlineData("АВС-123", "ABC-123")]
	[InlineData("ΑΒΕΖΗΙΚΜΝΟΡΤΥΧ", "ABEZHIKMNOPTYX")]
	[InlineData("аеорсух", "aeopcyx")]
	[InlineData("İı", "Ii")]
	[InlineData("ІЈЅіјѕ", "IJSijs")]
	public void ReplaceLookalikesWithLatin_ReplacesLookalikes(string source, string expected)
		=> source.ReplaceLookalikesWithLatin().Should().Be(expected);

	[Theory]
	[InlineData("Ж-Я Б Г Д Л Ш")]
	[InlineData("steel M10")]
	[InlineData("")]
	public void ReplaceLookalikesWithLatin_WithoutLookalikes_ReturnsSameInstance(string source)
		=> source.ReplaceLookalikesWithLatin().Should().BeSameAs(source);

	[Theory]
	[InlineData("  m10 ", "M10")]
	[InlineData("М10", "M10")]
	[InlineData(" steel  black ", "STEEL  BLACK")]
	[InlineData("болт", "БOЛT")]
	[InlineData("istanbul", "ISTANBUL")]
	public void ToNormalized_TrimsUppercasesAndReplacesLookalikes(string source, string expected)
		=> source.ToNormalized().Should().Be(expected);
}
