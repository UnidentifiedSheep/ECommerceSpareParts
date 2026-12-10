using Lucene.Net.Search;
using Search.Entities;
using Search.Enums;
using Search.Index.Schemas;
using Search.Writer.Application.Interfaces;
using Search.Writer.Application.Merging;
using Search.Writer.Application.Models.ProductUpdates;
using Search.Writer.Persistence.Indexing;
using Search.Writer.Persistence.Indexing.Operations;

namespace Search.Writer.Persistence.Writers;

internal sealed class ProductIndexWriter(IndexHost<Product> index, ProductIndexSchema schema) : IProductIndexWriter
{
	public Task ApplyUpdates(IReadOnlyCollection<ProductFieldUpdate> updates, CancellationToken cancellationToken = default)
		=> Merge(updates, update => update.ProductId, ProductMerger.Apply, cancellationToken);

	public Task ApplyStockUpdates(
		IReadOnlyCollection<ProductStockUpdate> updates,
		CancellationToken cancellationToken = default)
		=> Merge(updates, update => update.ProductId, ProductMerger.Apply, cancellationToken);

	public Task<long> DeleteDeletedBefore(DateTime deletedBefore, CancellationToken cancellationToken = default)
	{
		if (deletedBefore.Kind != DateTimeKind.Utc)
			throw new ArgumentException("Deletion cutoff must be UTC.", nameof(deletedBefore));
		var query = new BooleanQuery
		{
			{ schema.ReadinessStatus.Equal((int)ProductReadinessStatus.Deleted), Occur.MUST },
			{ schema.ProductUpdatedAt.Range(null, deletedBefore), Occur.MUST }
		};
		return index.Enqueue(new DeleteByQueryOperation<Product>(query), cancellationToken);
	}

	private Task Merge<TUpdate>(
		IReadOnlyCollection<TUpdate> updates,
		Func<TUpdate, int> productId,
		Func<Product?, TUpdate, Product?> merge,
		CancellationToken cancellationToken)
	{
		if (updates.Count == 0) return Task.CompletedTask;
		var merges = updates
			.Select(update => (schema.Id.Term(productId(update)), (Func<Product?, Product?>)(current => merge(current, update))))
			.ToArray();
		return index.Enqueue(new MergeOperation<Product>(merges), cancellationToken);
	}
}
