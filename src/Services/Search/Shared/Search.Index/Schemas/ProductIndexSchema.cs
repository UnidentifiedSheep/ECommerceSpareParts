using Extensions;
using Lucene.Net.Search;
using Search.Entities;
using Search.Enums;
using Search.Index.Fields;

namespace Search.Index.Schemas;

public sealed class ProductIndexSchema : IndexSchema<Product>
{
	public ProductIndexSchema()
	{
		Id = MapId(product => product.Id);
		NormalizedSku = MapKeyword(product => product.NormalizedSku)
			.Lowercase()
			.Sortable()
			.WithPrefix()
			.WithContains();
		Name = MapText(product => product.Name).WithKeyword();
		ProducerId = MapInt32(product => product.ProducerId).Sortable();
		ProductGroupId = MapInt32(product => product.ProductGroupId);
		ReadinessStatus = MapInt32(product => (int)product.ReadinessStatus);
		ProductUpdatedAt = MapDate(product => product.ProductUpdatedAt);
		Stock = MapInt64(product => product.Stock).Sortable();
		Stocks = MapKeyed(product => product.Stocks, stock => stock.Key)
			.WithNumber(stock => stock.Value, sortable: true, sortMissing: 0);
		Characteristics = MapKeyed(product => product.Characteristics, characteristic => characteristic.CharacteristicId)
			.WithKeyword(characteristic => characteristic.Value.ToNormalized())
			.WithNumber(characteristic => (double?)characteristic.NumericValue)
			.WithSummary()
			.WithValues(characteristic => characteristic.Value.Trim());
		Length = MapDouble(product => product.Dimensions!.LengthM).Sortable();
		Width = MapDouble(product => product.Dimensions!.WidthM).Sortable();
		Height = MapDouble(product => product.Dimensions!.HeightM).Sortable();
		Volume = MapDouble(product => product.Dimensions!.VolumeM3).Sortable();
		Weight = MapDouble(product => product.Weight!.WeightKg).Sortable();
	}

	public override string IndexName => "products";

	public override int Version => 2;

	public override Query Hidden
		=> ReadinessStatus.Range((int)ProductReadinessStatus.Partial, (int)ProductReadinessStatus.Deleted);

	public IdIndexField<Product, int> Id { get; }

	public KeywordIndexField<Product> NormalizedSku { get; }

	public TextIndexField<Product> Name { get; }

	public Int32IndexField<Product> ProducerId { get; }

	public Int32IndexField<Product> ProductGroupId { get; }

	public Int32IndexField<Product> ReadinessStatus { get; }

	public DateIndexField<Product> ProductUpdatedAt { get; }

	public Int64IndexField<Product> Stock { get; }

	public KeyedIndexField<Product, KeyValuePair<string, int>, string> Stocks { get; }

	public KeyedIndexField<Product, ProductCharacteristic, int> Characteristics { get; }

	public DoubleIndexField<Product> Length { get; }

	public DoubleIndexField<Product> Width { get; }

	public DoubleIndexField<Product> Height { get; }

	public DoubleIndexField<Product> Volume { get; }

	public DoubleIndexField<Product> Weight { get; }
}
