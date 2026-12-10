using Contracts.Products;
using Extensions;
using Search.Entities;

namespace Search.Writer.Application.Models.ProductUpdates;

public sealed record ProductWeightUpdate : ProductFieldUpdate
{
	public ProductWeight? Weight { get; init; }

	public static ProductWeightUpdate From(ProductWeightSnapshot product, DateTime updatedAt)
	{
		var weight = product.Weight;
		return new ProductWeightUpdate
		{
			ProductId = product.ProductId,
			UpdatedAt = updatedAt,
			Weight = weight is null
				? null
				: new ProductWeight { Value = weight.Value, Unit = weight.Unit, WeightKg = weight.Value.ToKg(weight.Unit) }
		};
	}

	public override DateTime? GetUpdatedAt(Product product) => product.WeightUpdatedAt;

	public override Product ApplyTo(Product product)
		=> product with { Weight = Weight, WeightUpdatedAt = UpdatedAt };
}
