using Application.Common;
using Application.Common.Interfaces.Persistence;
using Contracts.Producer;
using Locan.Core.Interfaces;
using Main.Entities.Product;
using Main.Entities.Product.Producer;
using Main.Modules.Product.Application.Lrts.Base.Synchronization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Main.Modules.Product.Application.Lrts;

public class ProducerSynchronizationLrt(
	IApplicationTransactionFactory transactionService,
	ILogger<ProducerSynchronizationLrt> logger) : SynchronizationLrtBase<
	NoneInputState,
	int,
	ProducerUpdatedEvent>(
	transactionService,
	logger)
{

	public override string SystemName => nameof(ProducerSynchronizationLrt);

	public override ILocalizableMessage NameLocalizationMessage
		=> LrtProducerSynchronizationNameMessage.Instance;

	public override ILocalizableMessage DescriptionLocalizationMessage
		=> LrtProducerSynchronizationDescriptionMessage.Instance;

	protected override async Task<SynchronizationPage<int, ProducerUpdatedEvent>> GetPageAsync(
		int? lastProcessedId,
		int batchSize,
		CancellationToken cancellationToken)
	{
		var query = TransactionContext.Repositories.GetForRead<Producer, int>().Query;
		if (lastProcessedId is { } id)
			query = query.Where(x => x.Id > id);

		var updatedAt = DateTime.UtcNow;
		var events = await query
			.OrderBy(x => x.Id)
			.Take(batchSize)
			.Select(x => new ProducerUpdatedEvent
			{
				Id = x.Id,
				Name = x.Name,
				Description = x.Description,
				Aliases = x.Aliases.Select(alias => alias.Alias).OrderBy(alias => alias).ToList(),
				UpdatedAt = updatedAt
			})
			.ToListAsync(cancellationToken);

		return new SynchronizationPage<int, ProducerUpdatedEvent>(events.Select(x => x.Id).ToList(), events);
	}
}
