using Search.Entities;
using Search.Enums;
using Search.Writer.Application.Models.ProductUpdates;

namespace Search.Writer.Application.Merging;

public static class ProductMerger
{
	public static Product? Apply(Product? current, ProductFieldUpdate update)
	{
		EnsureUtc(update.UpdatedAt);
		var product = current ?? Seed(update.ProductId);
		if (update.GetUpdatedAt(product) is { } appliedAt && appliedAt >= update.UpdatedAt) return null;
		return update.ApplyTo(product);
	}

	public static Product? Apply(Product? current, ProductStockUpdate update)
	{
		EnsureUtc(update.UpdatedAt);
		if (update.Stocks.Any(stock => string.IsNullOrWhiteSpace(stock.Key) || stock.Value < 0))
			throw new ArgumentException(
				"Stock storage codes must be nonempty and quantities nonnegative.",
				nameof(update));

		var product = current ?? Seed(update.ProductId);
		var version = update.UpdatedAt.Ticks;
		if (product.StockSnapshotVersion >= version) return null;

		Dictionary<string, int> stocks;
		Dictionary<string, long> versions;
		long? snapshotVersion;
		if (update.IsSnapshot)
		{
			stocks = update.Stocks.Where(stock => stock.Value > 0).ToDictionary();
			versions = [];
			foreach (var (storage, storageVersion) in product.StockVersions)
			{
				if (storageVersion <= version) continue;
				versions[storage] = storageVersion;
				if (product.Stocks.TryGetValue(storage, out var quantity))
					stocks[storage] = quantity;
				else
					stocks.Remove(storage);
			}

			snapshotVersion = version;
		}
		else
		{
			stocks = product.Stocks.ToDictionary();
			versions = product.StockVersions.ToDictionary();
			var changed = false;
			foreach (var (storage, quantity) in update.Stocks)
			{
				if (versions.TryGetValue(storage, out var previous) && previous >= version) continue;
				if (quantity > 0)
					stocks[storage] = quantity;
				else
					stocks.Remove(storage);
				versions[storage] = version;
				changed = true;
			}

			if (!changed) return null;
			snapshotVersion = product.StockSnapshotVersion;
		}

		return product with
		{
			Stocks = stocks,
			StockVersions = versions,
			StockSnapshotVersion = snapshotVersion,
			Stock = snapshotVersion is null ? null : stocks.Values.Sum(quantity => (long)quantity)
		};
	}

	private static Product Seed(int productId)
		=> new()
		{
			Id = productId,
			Sku = string.Empty,
			NormalizedSku = string.Empty,
			Name = string.Empty,
			ProducerId = 0,
			Indicator = null,
			ReadinessStatus = ProductReadinessStatus.Partial
		};

	private static void EnsureUtc(DateTime updatedAt)
	{
		if (updatedAt.Kind != DateTimeKind.Utc)
			throw new ArgumentException("Update timestamps must be UTC.", nameof(updatedAt));
	}
}
