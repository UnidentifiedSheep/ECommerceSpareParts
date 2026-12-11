using Application.Common.Models;
using Contracts.Products;
using FluentAssertions;
using Search.Enums;
using Search.Reader.Application.Models.CatalogueSearch;
using Search.Writer.Application.Models.ProductUpdates;

namespace Search.Reader.Tests.Persistence;

public sealed class EmptyQueryTests : IAsyncLifetime
{
	private readonly SearchIndexes _indexes = new();

	private static CancellationToken Token => TestContext.Current.CancellationToken;

	public async ValueTask InitializeAsync()
	{
		await _indexes.InitializeAsync();
		var updatedAt = DateTime.UtcNow;
		var writer = _indexes.ProductWriter;
		await writer.ApplyUpdates(
			new ProductSnapshot[]
				{
					new() { Id = 1, Sku = "A-1", Name = "Oil filter", ProducerId = 10 },
					new() { Id = 2, Sku = "A-2", Name = "Air filter", ProducerId = 10 },
					new() { Id = 3, Sku = "A-3", Name = "Fuel filter", ProducerId = 20 },
					new() { Id = 4, Sku = "A-4", Name = "Cabin filter", ProducerId = 20 },
					new() { Id = 5, Sku = "A-5", Name = "Spark plug", ProducerId = 20 },
					new() { Id = 6, IsDeleted = true }
				}.Select(ProductFieldUpdate (product) => ProductCoreUpdate.From(product, updatedAt))
				.ToArray(),
			Token);
		await writer.ApplyUpdates(
			[ProductCharacteristicsUpdate.From(new ProductCharacteristicsSnapshot(7, [new(1, "x")]), updatedAt)],
			Token);
		_indexes.Sync();
	}

	public ValueTask DisposeAsync() => _indexes.DisposeAsync();

	[Fact]
	public async Task Pages_CoverAllReadyProductsOnceWithExactTotal()
	{
		var pages = new List<int>();
		for (var page = 0; page < 3; page++)
		{
			var result = await Search(new Pagination(page, 2));
			result.Total.Should().Be(5);
			pages.AddRange(result.Hits.Select(hit => hit.Document.Id));
		}

		pages.Should().HaveCount(5).And.BeEquivalentTo([1, 2, 3, 4, 5]);
	}

	[Fact]
	public async Task PageBeyondEnd_ReturnsNoHitsWithTotal()
	{
		var result = await Search(new Pagination(5, 2));

		result.Total.Should().Be(5);
		result.Hits.Should().BeEmpty();
	}

	[Fact]
	public async Task ProducerFilter_CountsOnlyMatchingProducts()
	{
		var result = await Search(new Pagination(0, 20), [20]);

		result.Total.Should().Be(3);
		result.Hits.Select(hit => hit.Document.Id).Should().BeEquivalentTo([3, 4, 5]);
	}

	private Task<SearchResult<Search.Entities.Product>> Search(Pagination pagination, int[]? producerIds = null)
		=> _indexes.Products.Search(
			new CatalogueSearchCriteria
			{
				Query = string.Empty,
				SkuModes = new HashSet<SearchMatchType>(),
				NameModes = new HashSet<SearchMatchType>(),
				ProducerIds = producerIds ?? [],
				Pagination = pagination,
				SortBy = []
			},
			Token);
}
