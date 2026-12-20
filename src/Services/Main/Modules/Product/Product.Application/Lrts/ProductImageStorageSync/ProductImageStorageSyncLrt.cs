using Application.Common.Attributes;
using Application.Common.Interfaces;
using Application.Common.Interfaces.Persistence;
using Application.Common.Interfaces.Repositories;
using Application.Common.LRT;
using Locan.Core.Interfaces;
using Locan.Core.Interfaces.Localizers;
using Main.Entities.Product;
using Main.Entities.Product.Product;
using Main.Modules.Product.Application.Interfaces.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using S3.Core.Interfaces;
using S3.Core.Options;

namespace Main.Modules.Product.Application.Lrts.ProductImageStorageSync;

public class ProductImageStorageSyncLrt(
	IS3Service storage,
	IApplicationTransactionFactory transactions,
	IOptions<S3BucketsOptions> buckets,
	IContextualLocalizer localizer,
	ILogger<ProductImageStorageSyncLrt> logger)
	: LrtBase<ProductImageStorageSyncInputState, ProductImageStorageSyncState>(transactions, logger)
{
	private const int BatchSize = 200;

	public const string Name = nameof(ProductImageStorageSyncLrt);

	public override string SystemName => Name;

	public override ILocalizableMessage NameLocalizationMessage
		=> LrtProductImageStorageSyncNameMessage.Instance;

	public override ILocalizableMessage DescriptionLocalizationMessage
		=> LrtProductImageStorageSyncDescriptionMessage.Instance;

	protected override ProductImageStorageSyncState CreateInitialState(ProductImageStorageSyncInputState inputState)
		=> new();

	protected override async Task DoWork(ProductImageStorageSyncInputState inputState)
	{
		var bucket = buckets.Value.Images.Name;

		if (State.Total is null)
			await SaveStateAsync(State with { Total = await CountAsync(inputState) });

		while (true)
		{
			var keys = await GetKeysAsync(inputState, State.LastStorageKey);
			if (keys.Count == 0)
				return;

			var (eTags, missing) = await LookupAsync(bucket, keys);
			await RenewLeaseAsync(LeaseDuration);

			if (inputState.DeleteMissing && missing.Count > 0)
				EnsureSafeToDelete(missing.Count, keys.Count, inputState);

			var (updated, deleted) = await ExecuteInTransactionAsync(
				TransactionalAttribute.ReadCommitted(30, 3),
				async (context, cancellationToken) =>
				{
					var updatedCount = await context.GetRequiredService<IProductRepository>()
						.SetProductImageStorageETagsAsync(eTags, inputState.OverwriteExisting, cancellationToken);

					var deletedCount = inputState.DeleteMissing && missing.Count > 0
						? await DeleteAsync(context, missing, cancellationToken)
						: 0;

					return (updatedCount, deletedCount);
				},
				CancellationToken);

			await SaveStateAsync(
				State with
				{
					LastStorageKey = keys[^1],
					Processed = State.Processed + keys.Count,
					Updated = State.Updated + updated,
					Missing = State.Missing + missing.Count,
					Deleted = State.Deleted + deleted
				});

			Logger.LogInformation(
				"Product image storage sync batch processed. JobId: {JobId}, Checked: {Checked}, " +
				"Updated: {Updated}, Missing: {Missing}, Deleted: {Deleted}",
				JobId,
				keys.Count,
				updated,
				missing.Count,
				deleted);

			if (keys.Count < BatchSize)
				return;
		}
	}

	private Task<int> CountAsync(ProductImageStorageSyncInputState inputState)
		=> ExecuteInScopeAsync(
			(context, cancellationToken) => context
				.GetRequiredService<IReadRepository<ProductImage, (int, string)>>()
				.Query
				.Where(image => inputState.OverwriteExisting || image.StorageETag == null)
				.CountAsync(cancellationToken),
			CancellationToken);

	private Task<List<string>> GetKeysAsync(
		ProductImageStorageSyncInputState inputState,
		string? lastStorageKey)
		=> ExecuteInScopeAsync(
			(context, cancellationToken) => context
				.GetRequiredService<IReadRepository<ProductImage, (int, string)>>()
				.Query
				.Where(image => inputState.OverwriteExisting || image.StorageETag == null)
				.Where(image => lastStorageKey == null || string.Compare(image.StorageKey, lastStorageKey) > 0)
				.OrderBy(image => image.StorageKey)
				.Select(image => image.StorageKey)
				.Take(BatchSize)
				.ToListAsync(cancellationToken),
			CancellationToken);

	private async Task<(Dictionary<string, string> ETags, List<string> Missing)> LookupAsync(
		string bucket,
		IReadOnlyCollection<string> keys)
	{
		var metadata = await storage.GetObjectsMetadataAsync(bucket, keys, CancellationToken);

		var eTags = metadata
			.Where(item => item.Exists &&
				!string.IsNullOrWhiteSpace(item.ETag) &&
				item.ETag.Length <= ProductImage.StorageETagMaxLength)
			.ToDictionary(item => item.Key, item => item.ETag!, StringComparer.Ordinal);

		var missing = metadata
			.Where(item => !item.Exists)
			.Select(item => item.Key)
			.ToList();

		return (eTags, missing);
	}

	private void EnsureSafeToDelete(int missing, int checkedInBatch, ProductImageStorageSyncInputState settings)
	{
		var totalMissing = State.Missing + missing;
		var totalChecked = State.Processed + checkedInBatch;
		var ratioExceeded = totalChecked >= settings.MinCheckedForMissingRatio &&
			(double)totalMissing / totalChecked > settings.MaxMissingRatio;

		if (State.Deleted + missing > settings.MaxDeleted || ratioExceeded)
			Interrupt(
				localizer.Get(
					new LrtProductImageStorageSyncTooManyMissingMessage()
						.WithMissing(totalMissing)
						.WithChecked(totalChecked)));
	}

	private static async Task<int> DeleteAsync(
		IApplicationTransactionContext context,
		List<string> missing,
		CancellationToken cancellationToken)
	{
		var images = await context.GetRequiredService<IRepository<ProductImage, (int, string)>>()
			.ListAsync(
				Criteria<ProductImage>.New()
					.Where(image => missing.Contains(image.StorageKey))
					.Track()
					.Build(),
				cancellationToken);

		if (images.Count == 0)
			return 0;

		context.UnitOfWork.RemoveRange(images);
		await context.UnitOfWork.SaveChangesAsync(cancellationToken);

		return images.Count;
	}
}
