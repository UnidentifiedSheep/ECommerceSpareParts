using Application.Common;
using Application.Common.Interfaces.Persistence;
using Contracts.Characteristics;
using Locan.Core.Interfaces;
using Main.Entities.Product;
using Main.Entities.Product.Product;
using Main.Modules.Product.Application.Lrts.Base.Synchronization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Main.Modules.Product.Application.Lrts;

public class CharacteristicSynchronizationLrt(
	IApplicationTransactionFactory transactionService,
	ILogger<CharacteristicSynchronizationLrt> logger) : SynchronizationLrtBase<
	NoneInputState,
	int,
	CharacteristicUpdatedEvent>(
	transactionService,
	logger)
{
	public override string SystemName => nameof(CharacteristicSynchronizationLrt);

	public override ILocalizableMessage NameLocalizationMessage
		=> LrtCharacteristicSynchronizationNameMessage.Instance;

	public override ILocalizableMessage DescriptionLocalizationMessage
		=> LrtCharacteristicSynchronizationDescriptionMessage.Instance;

	protected override async Task<SynchronizationPage<int, CharacteristicUpdatedEvent>> GetPageAsync(
		int? lastProcessedId,
		int batchSize,
		CancellationToken cancellationToken)
	{
		var query = TransactionContext.Repositories.GetForRead<Characteristic, int>().Query;
		if (lastProcessedId is { } id)
			query = query.Where(x => x.Id > id);

		var characteristics = await query
			.OrderBy(x => x.Id)
			.Select(x => new { x.Id, x.Name, x.NormalizedName })
			.Take(batchSize)
			.ToListAsync(cancellationToken);

		var updatedAt = DateTime.UtcNow;
		return new SynchronizationPage<int, CharacteristicUpdatedEvent>(
			characteristics.Select(x => x.Id).ToList(),
			characteristics
				.Select(x => new CharacteristicUpdatedEvent
				{
					Id = x.Id,
					Name = x.Name,
					NormalizedName = x.NormalizedName,
					UpdatedAt = updatedAt
				})
				.ToList());
	}
}
