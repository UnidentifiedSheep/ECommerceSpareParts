using System.Collections.Frozen;
using MarketSources.Models;
using Main.Modules.Product.Application.Interfaces.Services;
using ProducerEntity = Main.Entities.Product.Producer.Producer;

namespace Main.Modules.Product.Application.Models.Producer;

public sealed class SourceProducerLookup(
	IProducerLookup inner,
	IReadOnlyDictionary<ProducerSourceLookupKey, int> sourceMappings) : IProducerLookup
{
	private readonly FrozenDictionary<ProducerSourceLookupKey, int> _sourceMappings =
		sourceMappings.ToFrozenDictionary();

	public int? ResolveId(string producer, MarketSourceKey? source = null)
	{
		if (string.IsNullOrWhiteSpace(producer))
			return null;

		if (source.HasValue)
		{
			var sourceKey = new ProducerSourceLookupKey(
				source.Value,
				ProducerEntity.ToNormalizedName(producer));

			if (_sourceMappings.TryGetValue(sourceKey, out var producerId))
				return producerId;
		}

		return inner.ResolveId(producer);
	}
}

public readonly record struct ProducerSourceLookupKey(MarketSourceKey Source, string NormalizedName);
