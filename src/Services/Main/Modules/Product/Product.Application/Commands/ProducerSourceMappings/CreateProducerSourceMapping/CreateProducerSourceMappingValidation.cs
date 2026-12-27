using Application.Common.Extensions;
using FluentValidation;
using Main.Entities.Product;
using MarketSources.Enums;
using MarketSources.Interfaces;
using NamedObject.Core.Interfaces;

namespace Main.Modules.Product.Application.Commands.ProducerSourceMappings.CreateProducerSourceMapping;

public class CreateProducerSourceMappingValidation : AbstractValidator<CreateProducerSourceMappingCommand>
{
	public CreateProducerSourceMappingValidation(INamedObjectRegistry<IMarketSource> marketSources)
	{
		RuleFor(x => x.ProducerSourceMapping.Source)
			.MarketSourceWithRole(marketSources, MarketSourceRoles.Supplier | MarketSourceRoles.Competitor);

		RuleFor(x => x.ProducerSourceMapping.SourceProducerName)
			.NotEmpty()
			.Must(x => !string.IsNullOrWhiteSpace(x))
			.WithLocalizableError(ProducerSourceMappingSourceProducerNameRequiredMessage.Instance);
	}
}
