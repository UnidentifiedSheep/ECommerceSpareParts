using Locan.Core.Interfaces;
using Main.Entities.Product;
using Main.Entities.Product.Product;
using Main.Modules.Product.Abstractions;
using Main.Modules.Product.Abstractions.Dtos.Product;
using Main.Modules.Product.Abstractions.Models.ProductMerge;
using Microsoft.EntityFrameworkCore;
using Persistence.Context;

namespace Main.Modules.Product.Persistence.ProductMerging;

public sealed class ProductCharacteristicMergeParticipant(UnifiedDbContext context) : IProductMergeParticipant
{
	public int Order => 15;

	public string SystemName => "characteristics";

	public ILocalizableMessage Label => ProductMergeParticipantCharacteristicsMessage.Instance;

	public Task<int> CountAsync(int sourceId, CancellationToken cancellationToken = default)
		=> context.Set<ProductCharacteristic>().CountAsync(x => x.ProductId == sourceId, cancellationToken);

	public async Task MergeAsync(int sourceId, int targetId, CancellationToken cancellationToken = default)
	{
		var characteristics = context.Set<ProductCharacteristic>();

		await characteristics
			.Where(x => x.ProductId == sourceId)
			.Where(x => !characteristics.Any(t => t.ProductId == targetId && t.CharacteristicId == x.CharacteristicId))
			.ExecuteUpdateAsync(s => s.SetProperty(x => x.ProductId, targetId), cancellationToken);

		await characteristics.Where(x => x.ProductId == sourceId).ExecuteDeleteAsync(cancellationToken);
	}

	public async Task ApplyPreviewAsync(ProductMergePreview preview, CancellationToken cancellationToken = default)
	{
		var ids = new[] { preview.SourceId, preview.TargetId };
		var characteristics = await context.Set<ProductCharacteristic>()
			.Where(x => ids.Contains(x.ProductId))
			.Join(
				context.Set<Characteristic>(),
				value => value.CharacteristicId,
				characteristic => characteristic.Id,
				(value, characteristic) => new { value.ProductId, value.Value, Characteristic = characteristic })
			.ToListAsync(cancellationToken);

		var target = characteristics.Where(x => x.ProductId == preview.TargetId).ToList();
		var targetValues = target.ToDictionary(x => x.Characteristic.Id, x => x.Value);
		var source = characteristics.Where(x => x.ProductId == preview.SourceId).ToList();

		var conflicting = source
			.Where(x => targetValues.TryGetValue(x.Characteristic.Id, out var value) && value != x.Value)
			.Select(x => x.Characteristic.Name)
			.ToList();
		if (conflicting.Count > 0)
			preview.Warnings.Add(
				new ProductMergeWarningCharacteristicValuesDifferMessage().WithNames(string.Join(", ", conflicting)));

		preview.Characteristics = target
			.Concat(source.Where(x => !targetValues.ContainsKey(x.Characteristic.Id)))
			.Select(x => new ProductCharacteristicDto
			{
				ProductId = preview.TargetId,
				Value = x.Value,
				Characteristic = new CharacteristicDto
				{
					Id = x.Characteristic.Id,
					Name = x.Characteristic.Name,
					NormalizedName = x.Characteristic.NormalizedName
				}
			})
			.ToList();
	}
}
