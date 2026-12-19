using System.Linq.Expressions;
using Application.Common.Attributes;
using Application.Common.Interfaces.Projections;
using Main.Entities.Product.Producer;
using Main.Modules.Product.Application.Dtos.Producer;
using Main.Modules.Product.Application.Dtos.Producer.Aliases;
using Main.Modules.Product.Application.Dtos.Producer.SupplierMappings;

namespace Main.Modules.Product.Application.Projections;

[Lifetime(Lifetime.Singleton)]
public sealed class ProducerDtoProjectionProvider : ProjectionProviderBase<Producer, ProducerDto>
{
	public override Expression<Func<Producer, ProducerDto>> Projection { get; } = x => new ProducerDto
	{
		Id = x.Id,
		Name = x.Name,
		Description = x.Description
	};
}

[Lifetime(Lifetime.Singleton)]
public sealed class
	ProducerAliasDtoProjectionProvider : ProjectionProviderBase<ProducerAlias, ProducerAliasDto>
{
	public override Expression<Func<ProducerAlias, ProducerAliasDto>> Projection { get; } = x =>
		new ProducerAliasDto
		{
			ProducerId = x.ProducerId, Alias = x.Alias
		};
}

[Lifetime(Lifetime.Singleton)]
public sealed class
	ProducerSupplierMappingDtoProjectionProvider : ProjectionProviderBase<ProducerSupplierMapping,
	ProducerSupplierMappingDto>
{
	public override Expression<Func<ProducerSupplierMapping, ProducerSupplierMappingDto>>
		Projection { get; } = x => new ProducerSupplierMappingDto
	{
		Id = x.Id,
		ProducerId = x.ProducerId,
		Supplier = x.Supplier,
		SupplierProducerName = x.Name
	};
}
