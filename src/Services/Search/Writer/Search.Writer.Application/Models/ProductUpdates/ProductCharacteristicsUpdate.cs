using System.Globalization;
using Contracts.Products;
using Search.Entities;

namespace Search.Writer.Application.Models.ProductUpdates;

public sealed record ProductCharacteristicsUpdate : ProductFieldUpdate
{
	public IReadOnlyList<ProductCharacteristic> Characteristics { get; init; } = [];

	public static ProductCharacteristicsUpdate From(ProductCharacteristicsSnapshot product, DateTime updatedAt)
		=> new()
		{
			ProductId = product.ProductId,
			UpdatedAt = updatedAt,
			Characteristics = product.Characteristics
				.Select(characteristic => new ProductCharacteristic(
					characteristic.CharacteristicId,
					characteristic.Value,
					ParseNumber(characteristic.Value)))
				.ToArray()
		};

	public override DateTime? GetUpdatedAt(Product product) => product.CharacteristicsUpdatedAt;

	public override Product ApplyTo(Product product)
		=> product with { Characteristics = Characteristics, CharacteristicsUpdatedAt = UpdatedAt };

	private static decimal? ParseNumber(string value)
		=> decimal.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var number)
			? number
			: null;
}
