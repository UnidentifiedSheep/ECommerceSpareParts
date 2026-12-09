using HotChocolate;
using Main.Api.GraphQl.Types.Producer;
using Main.Modules.Product.Abstractions.Models.ProductMerge;

namespace Main.Api.GraphQl.Types.Product;

[GraphQLName("ProductMergeResult")]
public sealed class GqlProductMergeResult(ProductMergePreview product)
{
	[GraphQLName("id")]
	public int Id => product.TargetId;

	[GraphQLName("sku")]
	public string Sku => product.Sku;

	[GraphQLName("name")]
	public string Name => product.Name;

	[GraphQLName("description")]
	public string? Description => product.Description;

	[GraphQLName("indicator")]
	public string? Indicator => product.Indicator;

	[GraphQLName("packingUnit")]
	public int? PackingUnit => product.PackingUnit;

	[GraphQLName("images")]
	public IReadOnlyList<string> Images => product.Images;

	[GraphQLName("eans")]
	public IReadOnlyList<string> Eans => product.Eans;

	[GraphQLName("producer")]
	public GqlProducer Producer => new(product.ProducerId);

	[GraphQLName("group")]
	public GqlProductGroup? Group => product.ProductGroupId is { } groupId ? new GqlProductGroup(groupId) : null;

	[GraphQLName("size")]
	public GqlProductSize? Size => product.Size is { } size ? new GqlProductSize(size) : null;

	[GraphQLName("weight")]
	public GqlProductWeight? Weight => product.Weight is { } weight ? new GqlProductWeight(weight) : null;

	[GraphQLName("pair")]
	public GqlProduct? Pair => product.PairId is { } pairId ? new GqlProduct(pairId) : null;

	[GraphQLName("characteristics")]
	public IReadOnlyList<GqlProductCharacteristic> Characteristics
		=> product.Characteristics.Select(characteristic => new GqlProductCharacteristic(characteristic)).ToList();
}
