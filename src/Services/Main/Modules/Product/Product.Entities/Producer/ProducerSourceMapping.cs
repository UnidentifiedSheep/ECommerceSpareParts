using System.Linq.Expressions;
using MarketSources.Models;
using BulkValidation.Core.Attributes;
using Domain;
using Domain.Interfaces;
using Main.Entities.Product.DomainEvents.Producer;

namespace Main.Entities.Product.Producer;

public class ProducerSourceMapping : Entity<ProducerSourceMapping, int>,
	ILinqEntity<ProducerSourceMapping, int>
{
	private ProducerSourceMapping()
	{
	}

	public int Id { get; private set; }

	public int ProducerId { get; private set; }

	[ValidateTuple("SourceName")]
	public MarketSourceKey Source { get; private set; }

	public string Name { get; private set; } = string.Empty;

	[ValidateTuple("SourceName")]
	public string NormalizedName { get; private set; } = string.Empty;

	public static Expression<Func<ProducerSourceMapping, int>> GetKeySelector() => x => x.Id;

	public static Expression<Func<ProducerSourceMapping, bool>> GetEqualityExpression(int key)
		=> x =>
			x.Id == key;

	public static ProducerSourceMapping Create(
		int producerId,
		string sourceProducerName,
		MarketSourceKey source)
		=> new()
		{
			ProducerId = producerId,
			Source = source,
			Name = sourceProducerName.Trim(),
			NormalizedName = Producer.ToNormalizedName(sourceProducerName)
		};

	public override void OnCreated()
		=> AddDomainEvent(new ProducerSourceMappingChangedDomainEvent(ProducerId));

	public override void OnUpdated()
		=> AddDomainEvent(new ProducerSourceMappingChangedDomainEvent(ProducerId));

	public override void OnDeleted()
		=> AddDomainEvent(new ProducerSourceMappingChangedDomainEvent(ProducerId));

	public override int GetId() => Id;
}
