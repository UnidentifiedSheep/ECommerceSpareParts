using System.Linq.Expressions;
using BulkValidation.Core.Attributes;
using Domain;
using Domain.Interfaces;
using Main.Entities.Product.DomainEvents.Product;
using Main.Entities.Product.Product.ValueObjects;
using Main.Entities.Product.Stock;

namespace Main.Entities.Product.Product;

public class Product : AuditableEntity<Product, int>, ILinqEntity<Product, int>, IVersionable<uint>
{
	private readonly List<ProductCharacteristic> _characteristics = [];

	private readonly List<ProductEan> _eans = [];

	private readonly List<ProductImage> _images = [];

	private readonly List<ProductStock> _stocks = [];

	private Product(
		Sku sku,
		Name name,
		int producerId,
		string? description)
	{
		Sku = sku;
		Name = name;
		ProducerId = producerId;
		Description = description;
	}

	private Product()
	{
	}

	[Validate]
	public int Id { get; private set; }

	public int? PairId { get; private set; }

	public Sku Sku { get; private set; } = null!;

	public Name Name { get; private set; } = null!;

	public string? Description { get; private set; }

	public int? PackingUnit { get; private set; }

	public int ProducerId { get; private set; }

	public Indicator? Indicator { get; private set; }

	public int? CategoryId { get; private set; }

	public int? ProductGroupId { get; private set; }

	public long Popularity { get; private set; }

	public IReadOnlyCollection<ProductCharacteristic> Characteristics => _characteristics;

	public IReadOnlyCollection<ProductEan> Eans => _eans;

	public IReadOnlyCollection<ProductImage> Images => _images;

	public IReadOnlyCollection<ProductStock> Stocks => _stocks;

	public ProductSize? ProductSize { get; private set; }

	public ProductWeight? ProductWeight { get; private set; }

	public Product? Pair { get; private set; }

	public ProductGroup? ProductGroup { get; private set; }

	public Producer.Producer Producer { get; private set; } = null!;

	public static Expression<Func<Product, int>> GetKeySelector() => x => x.Id;

	public static Expression<Func<Product, bool>> GetEqualityExpression(int key) => x => x.Id == key;

	public uint RowVersion { get; private set; }

	public static Product Create(
		Sku sku,
		Name name,
		int producerId,
		string? description)
		=> new(
			sku,
			name,
			producerId,
			description);

	public void SetDescription(string? description)
	{
		description = description?.Trim();
		Description = string.IsNullOrWhiteSpace(description) ? null : description;
	}

	public void SetSku(Sku sku) => Sku = sku;

	public void SetName(Name name) => Name = name;

	public void SetProducerId(int producerId) => ProducerId = producerId;

	public void SetPackingUnit(int? packingUnit)
	{
		if (packingUnit.HasValue)
			ArgumentOutOfRangeException.ThrowIfNegative(packingUnit.Value);
		PackingUnit = packingUnit;
	}

	public void SetIndicator(Indicator indicator) => Indicator = indicator;

	public void SetCategory(int? categoryId) => CategoryId = categoryId;

	public void SetProductGroup(int? productGroupId) => ProductGroupId = productGroupId;

	public void AddEan(string ean)
	{
		var productEan = ProductEan.Create(Id, ean);
		if (_eans.All(x => x.Ean != productEan.Ean))
			_eans.Add(productEan);
	}

	public void RemoveEan(string ean) => _eans.RemoveAll(x => x.Ean == ean);

	public void SetPopularity(long popularity)
	{
		ArgumentOutOfRangeException.ThrowIfNegative(popularity);
		Popularity = popularity;
	}

	public void PairWith(Product other)
	{
		ArgumentNullException.ThrowIfNull(other);
		if (other.Id == Id)
			throw new InvalidOperationException("Product cannot be paired with itself.");

		PairId = other.Id;
		other.PairId = Id;
	}

	public void Unpair(Product? pair)
	{
		if (pair is not null)
			pair.PairId = null;

		PairId = null;
	}

	public IReadOnlyList<string> FillMissingFrom(Product source)
	{
		ArgumentNullException.ThrowIfNull(source);
		if (source.Id == Id)
			throw new InvalidOperationException("Product cannot be filled from itself.");

		var filled = new List<string>();

		if (Description is null && source.Description is not null)
		{
			Description = source.Description;
			filled.Add(nameof(Description));
		}

		if (PackingUnit is null && source.PackingUnit is not null)
		{
			PackingUnit = source.PackingUnit;
			filled.Add(nameof(PackingUnit));
		}

		if (Indicator is null && source.Indicator is not null)
		{
			Indicator = source.Indicator;
			filled.Add(nameof(Indicator));
		}

		if (CategoryId is null && source.CategoryId is not null)
		{
			CategoryId = source.CategoryId;
			filled.Add(nameof(CategoryId));
		}

		if (ProductGroupId is null && source.ProductGroupId is not null)
		{
			ProductGroupId = source.ProductGroupId;
			filled.Add(nameof(ProductGroupId));
		}

		if (source.Popularity > 0)
			Popularity = checked(Popularity + source.Popularity);

		return filled;
	}

	public override void OnCreated() => AddDomainEvent(new ProductCreatedDomainEvent(this));

	public override void OnUpdated() => AddDomainEvent(new ProductUpdatedDomainEvent(Id));

	public override void OnDeleted() => AddDomainEvent(new ProductDeletedDomainEvent(Id));

	public override int GetId() => Id;
}
