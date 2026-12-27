using Application.Common.Attributes;
using Application.Common.Interfaces.Cqrs;
using Application.Common.Interfaces.Persistence;
using Main.Entities.Product.Producer;
using Main.Modules.Product.Application.Dtos.Producer.SourceMappings;

namespace Main.Modules.Product.Application.Commands.ProducerSourceMappings.CreateProducerSourceMapping;

[AutoSave]
[Transactional(retryDelayMs: 20, retryCount: 2)]
public record CreateProducerSourceMappingCommand(NewProducerSourceMapping ProducerSourceMapping)
	: ICommand<CreateProducerSourceMappingResult>;

public record CreateProducerSourceMappingResult(ProducerSourceMappingDto ProducerSourceMapping);

public class CreateProducerSourceMappingHandler(
	IUnitOfWork unitOfWork)
	: ICommandHandler<CreateProducerSourceMappingCommand, CreateProducerSourceMappingResult>
{
	public async Task<CreateProducerSourceMappingResult> Handle(
		CreateProducerSourceMappingCommand request,
		CancellationToken cancellationToken)
	{
		var sourceProducerName = request.ProducerSourceMapping.SourceProducerName.Trim();
		var model = ProducerSourceMapping.Create(
			request.ProducerSourceMapping.ProducerId,
			sourceProducerName,
			request.ProducerSourceMapping.Source);

		await unitOfWork.AddAsync(model, cancellationToken);
		await unitOfWork.SaveChangesAsync(cancellationToken);

		return new CreateProducerSourceMappingResult(
			new ProducerSourceMappingDto
			{
				Id = model.Id,
				ProducerId = model.ProducerId,
				Source = model.Source,
				SourceProducerName = model.Name
			});
	}
}
