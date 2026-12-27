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

namespace Main.Modules.Product.Application.Lrts.ProducerSupplierMappingImport;

public class ProducerSupplierMappingImportLrt(
	IS3Service s3Service,
	ILogger<ProducerSupplierMappingImportLrt> logger,
	IOptions<S3BucketsOptions> bucketsOptions,
	IApplicationTransactionFactory transactionService,
	IContextualLocalizer stringLocalizer)
	: CsvImportLrtBase<ProducerSupplierMappingImportInputState, ProducerSupplierMappingImportState,
		ProducerSupplierMappingImportLrt.ProducerSupplierMappingCsvDto,
		ProducerSupplierMappingImportLrt.ProducerSupplierMappingBatchItem>(
		bucketsOptions,
		transactionService,
		logger,
		s3Service,
		stringLocalizer)
{
	private IReadOnlySet<MarketSourceKey> _marketSources = new HashSet<MarketSourceKey>();
	private IProducerLookup _producerLookup = ProducerLookup.Empty;

	public override string SystemName => nameof(ProducerSupplierMappingImportLrt);

	public override ILocalizableMessage NameLocalizationMessage
		=> LrtProducerSupplierMappingImportNameMessage.Instance;

	public override ILocalizableMessage DescriptionLocalizationMessage
		=> LrtProducerSupplierMappingImportDescriptionMessage.Instance;

	protected override ILocalizableMessage GetTooManyErrorsLocalizationMessage
		=> ProducerTooManyErrorsWhileProcessingBatchMessage.Instance;

	protected override async Task BeforeRead(ProducerSupplierMappingImportState state)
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
		ProducerSupplierMappingCsvDto row,
		ProducerSupplierMappingImportState state,
		List<CsvImportError> errors,
		out ProducerSupplierMappingBatchItem item)
	{
		item = null!;

		if (!_marketSources.Contains(row.Supplier))
		{
			errors.Add(CreateError(rowIdx, StringLocalizer.Get(MarketSourceUnavailableMessage.Instance)));
			return false;
		}

		try
		{
			item = new ProducerSupplierMappingBatchItem(
				Producer.Create(row.Producer).Name,
				row.Supplier,
				row.SupplierProducer);
			return true;
		}
		catch (Exception ex)
		{
			errors.Add(CreateError(rowIdx, GetErrorMessage(ex)));
			return false;
		}
	}

	protected override async Task ProcessBatch(
		IReadOnlyList<(int idx, ProducerSupplierMappingBatchItem item)> mappings,
		ProducerSupplierMappingImportState state,
		List<CsvImportError> errors)
	{
		if (mappings.Count == 0)
			return;

		var firstIdx = mappings[0].idx;
		var errorsBeforeBatch = errors.Count;
		var toAdd = new List<ProducerSupplierMapping>();
		var uniqueMappings = new HashSet<(string NormalizedName, MarketSourceKey Supplier)>();

		foreach (var (idx, item) in mappings)
		{
			var producerId = _producerLookup.ResolveId(item.ProducerName);
			if (producerId is null)
			{
				errors.Add(
					CreateError(
						idx,
						StringLocalizer.Get(ProducerSupplierMappingProducerNotFoundInBatchMessage.Instance)));
				continue;
			}

			var supplierProducerName = item.SupplierProducerName.TrimSafe();
			if (string.IsNullOrWhiteSpace(supplierProducerName))
			{
				errors.Add(
					CreateError(
						idx,
						StringLocalizer.Get(
							ProducerSupplierMappingSupplierProducerNameRequiredMessage.Instance)));
				continue;
			}

			if (!uniqueMappings.Add((Producer.ToNormalizedName(supplierProducerName), item.Supplier)))
			{
				errors.Add(
					CreateError(
						idx,
						StringLocalizer.Get(ProducerSupplierMappingDuplicateInBatchMessage.Instance)));
				continue;
			}

			toAdd.Add(
				ProducerSupplierMapping.Create(
					producerId.Value,
					supplierProducerName,
					item.Supplier));
		}

		if (toAdd.Count == 0)
		{
			Logger.LogInformation(
				"Producer supplier mapping import batch skipped. JobId: {JobId}, " +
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
					.AddSupplierMappingsOnConflictDoNothingAsync(toAdd, cancellationToken);
				context.IntegrationEventScope.Add(new ProducerLookupChangedEvent());
			},
			CancellationToken);

		Logger.LogInformation(
			"Producer supplier mapping import batch processed. JobId: {JobId}, " +
			"BatchStartRow: {BatchStartRow}, BatchSize: {BatchSize}, " +
			"Created: {Created}, Skipped: {Skipped}, Errors: {Errors}",
			JobId,
			firstIdx,
			mappings.Count,
			toAdd.Count,
			mappings.Count - toAdd.Count,
			errors.Count - errorsBeforeBatch);
	}

	public record ProducerSupplierMappingBatchItem(
		string ProducerName,
		MarketSourceKey Supplier,
		string SupplierProducerName);

	public record ProducerSupplierMappingCsvDto
	{
		[Name("ProducerName", "Producer")]
		public required string Producer { get; init; }

		[Name("SupplierName", "Supplier")]
		public required MarketSourceKey Supplier { get; init; }

		[Name("SupplierProducerName", "SupplierProducer")]
		public required string SupplierProducer { get; init; }
	}
}
