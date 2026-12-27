using Application.Common.Extensions;
using FluentValidation;
using Main.Entities.Product;
using MarketSources.Enums;
using MarketSources.Interfaces;
using NamedObject.Core.Interfaces;

namespace Main.Modules.Product.Application.Commands.ProducerSupplierMappings.CreateProducerSupplierMapping;

public class CreateProducerSupplierMappingValidation : AbstractValidator<CreateProducerSupplierMappingCommand>
{
	public CreateProducerSupplierMappingValidation(INamedObjectRegistry<IMarketSource> marketSources)
	{
		RuleFor(x => x.ProducerSupplierMapping.Supplier)
			.MarketSourceWithRole(marketSources, MarketSourceRoles.Supplier | MarketSourceRoles.Competitor);

		RuleFor(x => x.ProducerSupplierMapping.SupplierProducerName)
			.NotEmpty()
			.Must(x => !string.IsNullOrWhiteSpace(x))
			.WithLocalizableError(ProducerSupplierMappingSupplierProducerNameRequiredMessage.Instance);
	}
}
