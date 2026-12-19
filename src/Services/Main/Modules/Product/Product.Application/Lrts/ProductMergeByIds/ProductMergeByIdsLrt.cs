using Application.Common.Attributes;
using Application.Common.Interfaces.Lrt;
using Application.Common.Interfaces.Persistence;
using Application.Common.Interfaces.Services;
using CsvHelper.Configuration.Attributes;
using Locan.Core.Interfaces;
using Locan.Core.Interfaces.Localizers;
using Main.Entities.Product;
using Main.Modules.Product.Application.Lrts.Base;
using Main.Modules.Product.Application.Lrts.ProductMerge;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using S3.Core.Interfaces;
using S3.Core.Options;

namespace Main.Modules.Product.Application.Lrts.ProductMergeByIds;

public class ProductMergeByIdsLrt(
	IS3Service s3Service,
	IApplicationTransactionFactory transactionService,
	IOptions<S3BucketsOptions> bucketsOptions,
	ILogger<ProductMergeByIdsLrt> logger,
	IContextualLocalizer stringLocalizer)
	: CsvImportLrtBase<ProductMergeByIdsInputState, ProductMergeByIdsState,
		ProductMergeByIdsLrt.ProductMergeByIdsCsvDto, ProductMergeInputState>(
		bucketsOptions,
		transactionService,
		logger,
		s3Service,
		stringLocalizer)
{
	public override string SystemName => nameof(ProductMergeByIdsLrt);

	public override ILocalizableMessage NameLocalizationMessage
		=> LrtProductMergeByIdsNameMessage.Instance;

	public override ILocalizableMessage DescriptionLocalizationMessage
		=> LrtProductMergeByIdsDescriptionMessage.Instance;

	protected override ILocalizableMessage GetTooManyErrorsLocalizationMessage
		=> LrtProductMergeByIdsTooManyErrorsMessage.Instance;

	protected override bool TryProcessRow(
		int rowIdx,
		ProductMergeByIdsCsvDto row,
		ProductMergeByIdsState state,
		List<CsvImportError> errors,
		out ProductMergeInputState item)
	{
		item = null!;
		if (row.SourceId <= 0 || row.TargetId <= 0)
		{
			errors.Add(CreateError(rowIdx, StringLocalizer.Get(LrtProductMergeByIdsInvalidIdMessage.Instance)));
			return false;
		}

		if (row.SourceId == row.TargetId)
		{
			errors.Add(CreateError(rowIdx, StringLocalizer.Get(ProductMergeSelfMessage.Instance)));
			return false;
		}

		item = new ProductMergeInputState
		{
			SourceId = row.SourceId,
			TargetId = row.TargetId
		};
		return true;
	}

	protected override async Task ProcessBatch(
		IReadOnlyList<(int idx, ProductMergeInputState item)> items,
		ProductMergeByIdsState state,
		List<CsvImportError> errors)
	{
		if (items.Count == 0)
			return;

		var queued = await ExecuteInTransactionAsync(
			TransactionalAttribute.ReadCommitted(20, 2),
			async (context, cancellationToken) =>
			{
				var jobProvider = context.GetRequiredService<IJobProvider<ProductMergeLrt, ProductMergeInputState>>();
				var jobIds = await context.GetRequiredService<IJobService>()
					.TryEnqueueJobsAsync(items.Select(x => jobProvider.Create(x.item)), cancellationToken);
				await context.UnitOfWork.SaveChangesAsync(cancellationToken);
				return jobIds.Count;
			},
			CancellationToken);

		Logger.LogInformation(
			"Product merge by IDs batch processed. JobId: {JobId}, " +
			"BatchStartRow: {BatchStartRow}, BatchSize: {BatchSize}, " +
			"Queued: {Queued}, Errors: {Errors}",
			JobId,
			items[0].idx,
			items.Count,
			queued,
			errors.Count);
	}

	public sealed record ProductMergeByIdsCsvDto
	{
		[Name("SourceId")]
		public int SourceId { get; init; }

		[Name("TargetId")]
		public int TargetId { get; init; }
	}
}
