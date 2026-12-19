using System.Linq.Expressions;
using Application.Common.Attributes;
using Application.Common.Interfaces.Projections;
using Search.Entities;
using Search.Reader.Application.Dtos.Producers;

namespace Search.Reader.Application.Projections;

[Lifetime(Lifetime.Singleton)]
public sealed class ProducerSearchDtoProjectionProvider : ProjectionProviderBase<Producer, ProducerSearchDto>
{
	public override Expression<Func<Producer, ProducerSearchDto>> Projection { get; } = producer =>
		new ProducerSearchDto
		{
			Id = producer.Id,
			Name = producer.Name,
			Description = producer.Description
		};
}
