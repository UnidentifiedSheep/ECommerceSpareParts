using Application.Common;
using Application.Common.Attributes;
using Application.Common.Interfaces.Persistence;
using CsvHelper.Configuration.Attributes;
using Domain.Extensions;
using Locan.Core.Interfaces;
using Locan.Core.Interfaces.Localizers;
using Main.Entities.Product;
using Main.Entities.Product.Producer;
using Main.Modules.Product.Application.Events;
using Main.Modules.Product.Application.Interfaces.Persistence;
using Main.Modules.Product.Application.Interfaces.Services;
using Main.Modules.Product.Application.Lrts.Base;
using Main.Modules.Product.Application.Models.Producer;
using MarketSources.Enums;
using MarketSources.Extensions;
using MarketSources.Interfaces;
using MarketSources.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NamedObject.Core.Interfaces;
using S3.Core.Interfaces;
using S3.Core.Options;

namespace Main.Modules.Product.Application.Lrts.ProducerSourceMappingImport;

public class ProducerSourceMappingImportLrt(
	IS3Service s3Service,
	ILogger<ProducerSourceMappingImportLrt> logger,
	IOptions<S3BucketsOptions> bucketsOptions,
	IApplicationTransactionFactory transactionService,
	IContextualLocalizer stringLocalizer)
	: CsvImportLrtBase<ProducerSourceMappingImportInputState, ProducerSourceMappingImportState,
		ProducerSourceMappingImportLrt.ProducerSourceMappingCsvDto,
		ProducerSourceMappingImportLrt.ProducerSourceMappingBatchItem>(
		bucketsOptions,
		transactionService,
		logger,
		s3Service,
		stringLocalizer)
{
	private IReadOnlySet<MarketSourceKey> _marketSources = new HashSet<MarketSourceKey>();
	private IProducerLookup _producerLookup = ProducerLookup.Empty;

	public override string SystemName => "ProducerSupplierMappingImportLrt";

	public override ILocalizableMessage NameLocalizationMessage
		=> LrtProducerSourceMappingImportNameMessage.Instance;

	public override ILocalizableMessage DescriptionLocalizationMessage
		=> LrtProducerSourceMappingImportDescriptionMessage.Instance;

	protected override ILocalizableMessage GetTooManyErrorsLocalizationMessage
		=> ProducerTooManyErrorsWhileProcessingBatchMessage.Instance;

	protected override async Task BeforeRead(ProducerSourceMappingImportState state)
		=> (_producerLookup, _marketSources) = await ExecuteInScopeAsync(
			async (context, ct) =>
			{
				var lookup = await context.GetRequiredService<IProducerLookupService>().Load(ct);
				var marketSources = context.GetRequiredService<INamedObjectRegistry<IMarketSource>>()
					.All
					.Where(source => source.HasAnyRole(MarketSourceRoles.Supplier | MarketSourceRoles.Competitor))
					.Select(source => source.Key)
					.ToHashSet();
				return (lookup, marketSources);
			},
			CancellationToken);

	protected override bool TryProcessRow(
		int rowIdx,
		ProducerSourceMappingCsvDto row,
		ProducerSourceMappingImportState state,
		List<CsvImportError> errors,
		out ProducerSourceMappingBatchItem item)
	{
		item = null!;

		if (!_marketSources.Contains(row.Source))
		{
			errors.Add(CreateError(rowIdx, StringLocalizer.Get(MarketSourceUnavailableMessage.Instance)));
			return false;
		}

		try
		{
			item = new ProducerSourceMappingBatchItem(
				Producer.Create(row.Producer).Name,
				row.Source,
				row.SourceProducer);
			return true;
		}
		catch (Exception ex)
		{
			errors.Add(CreateError(rowIdx, GetErrorMessage(ex)));
			return false;
		}
	}

	protected override async Task ProcessBatch(
		IReadOnlyList<(int idx, ProducerSourceMappingBatchItem item)> mappings,
		ProducerSourceMappingImportState state,
		List<CsvImportError> errors)
	{
		if (mappings.Count == 0)
			return;

		var firstIdx = mappings[0].idx;
		var errorsBeforeBatch = errors.Count;
		var toAdd = new List<ProducerSourceMapping>();
		var uniqueMappings = new HashSet<(string NormalizedName, MarketSourceKey Source)>();

		foreach (var (idx, item) in mappings)
		{
			var producerId = _producerLookup.ResolveId(item.ProducerName);
			if (producerId is null)
			{
				errors.Add(
					CreateError(
						idx,
						StringLocalizer.Get(ProducerSourceMappingProducerNotFoundInBatchMessage.Instance)));
				continue;
			}

			var sourceProducerName = item.SourceProducerName.TrimSafe();
			if (string.IsNullOrWhiteSpace(sourceProducerName))
			{
				errors.Add(
					CreateError(
						idx,
						StringLocalizer.Get(
							ProducerSourceMappingSourceProducerNameRequiredMessage.Instance)));
				continue;
			}

			if (!uniqueMappings.Add((Producer.ToNormalizedName(sourceProducerName), item.Source)))
			{
				errors.Add(
					CreateError(
						idx,
						StringLocalizer.Get(ProducerSourceMappingDuplicateInBatchMessage.Instance)));
				continue;
			}

			toAdd.Add(
				ProducerSourceMapping.Create(
					producerId.Value,
					sourceProducerName,
					item.Source));
		}

		if (toAdd.Count == 0)
		{
			Logger.LogInformation(
				"Producer source mapping import batch skipped. JobId: {JobId}, " +
				"BatchStartRow: {BatchStartRow}, BatchSize: {BatchSize}",
				JobId,
				firstIdx,
				mappings.Count);

			return;
		}

		await ExecuteInTransactionAsync(
			TransactionalAttribute.RetryOnConflict(20, 2),
			async (context, cancellationToken) =>
			{
				await context.GetRequiredService<IProducerRepository>()
					.AddSourceMappingsOnConflictDoNothingAsync(toAdd, cancellationToken);
				context.IntegrationEventScope.Add(new ProducerLookupChangedEvent());
			},
			CancellationToken);

		Logger.LogInformation(
			"Producer source mapping import batch processed. JobId: {JobId}, " +
			"BatchStartRow: {BatchStartRow}, BatchSize: {BatchSize}, " +
			"Created: {Created}, Skipped: {Skipped}, Errors: {Errors}",
			JobId,
			firstIdx,
			mappings.Count,
			toAdd.Count,
			mappings.Count - toAdd.Count,
			errors.Count - errorsBeforeBatch);
	}

	public record ProducerSourceMappingBatchItem(
		string ProducerName,
		MarketSourceKey Source,
		string SourceProducerName);

	public record ProducerSourceMappingCsvDto
	{
		[Name("ProducerName", "Producer")]
		public required string Producer { get; init; }

		[Name("Source", "SupplierName", "Supplier")]
		public required MarketSourceKey Source { get; init; }

		[Name("SourceProducerName", "SupplierProducerName", "SupplierProducer")]
		public required string SourceProducer { get; init; }
	}
}
