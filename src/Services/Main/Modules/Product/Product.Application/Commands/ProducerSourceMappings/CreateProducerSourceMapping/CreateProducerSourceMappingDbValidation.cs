using Application.Common.Abstractions;
using BulkValidation.Core.Interfaces;
using Main.Entities.Product;
using Main.Entities.Product.Producer;

namespace Main.Modules.Product.Application.Commands.ProducerSourceMappings.CreateProducerSourceMapping;

public class
	CreateProducerSourceMappingDbValidation : AbstractDbValidation<CreateProducerSourceMappingCommand>
{
	public override void Build(IValidationPlan plan, CreateProducerSourceMappingCommand request)
		=> plan.ValidateProducerExistsId(request.ProducerSourceMapping.ProducerId)
			.ValidateProducerSourceMappingNotExistsSourceName(
				(
					request.ProducerSourceMapping.Source,
					Producer.ToNormalizedName(request.ProducerSourceMapping.SourceProducerName)));
}
