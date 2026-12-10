using System.Diagnostics.CodeAnalysis;
using Domain.Validation;
using Exceptions;
using Extensions;

namespace Main.Entities.Product.Product.ValueObjects;

public record Sku
{
	private Sku()
	{
	}

	public Sku(string value)
	{
		value = value.Trim();

		if (!IsValid(value, out var exception))
			throw exception;

		Value = value;
		NormalizedValue = ToNormalized(Value);
	}

	public string Value { get; } = null!;

	public string NormalizedValue { get; } = null!;

	public static string ToNormalized(string source) => source.OnlyCharacterToUpper();

	public static bool IsValid(string? sku, [NotNullWhen(false)] out Exception? exception)
	{
		exception = null;

		if (string.IsNullOrWhiteSpace(sku))
		{
			exception = new InvalidInputException(ArticleArticleNumberMustNotBeEmptyMessage.Instance);
			return false;
		}

		if (!sku.HasMinLength(3))
		{
			exception = new InvalidInputException(ArticleArticleNumberMinLength3Message.Instance);
			return false;
		}

		if (!sku.HasMaxLength(128))
		{
			exception = new InvalidInputException(ArticleArticleNumberMaxLength128Message.Instance);
			return false;
		}

		return true;
	}

	public static implicit operator Sku(string value) => new(value);

	public static implicit operator string(Sku sku) => sku.Value;
}
