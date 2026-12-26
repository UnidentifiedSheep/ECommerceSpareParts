using System.Text.Json.Serialization;
using MarketSources.Json;

namespace MarketSources.Models;

[JsonConverter(typeof(MarketSourceKeyJsonConverter))]
public readonly record struct MarketSourceKey
{
	public const int MaxLength = 32;

	public MarketSourceKey(string value)
	{
		if (string.IsNullOrWhiteSpace(value))
			throw new ArgumentException("Market source key cannot be empty", nameof(value));

		var trimmed = value.Trim();

		if (trimmed.Length > MaxLength)
			throw new ArgumentException(
				$"Market source key cannot exceed {MaxLength} characters",
				nameof(value));

		Value = trimmed;
	}

	public string Value => field ?? string.Empty;

	public static implicit operator string(MarketSourceKey key) => key.Value;

	public static explicit operator MarketSourceKey(string value) => new(value);

	public override string ToString() => Value;
}
