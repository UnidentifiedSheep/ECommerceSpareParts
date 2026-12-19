using Application.Common.Attributes;
using Application.Common.Interfaces.Cqrs;
using Application.Common.Interfaces.Persistence;
using Application.Common.Interfaces.Repositories;
using Enums.Units;
using Main.Entities.Product.Product;
using MediatR;

namespace Main.Modules.Product.Application.Commands.Products.SetProductWeight;

[AutoSave]
[Transactional]
public record SetProductWeightCommand(int ProductId, decimal Weight, WeightUnit Unit) : ICommand;

public class SetProductWeightHandler(
	IRepository<ProductWeight, int> repository,
	IUnitOfWork unitOfWork) : ICommandHandler<SetProductWeightCommand>
{
	public async Task<Unit> Handle(SetProductWeightCommand request, CancellationToken cancellationToken)
	{
		var weight = await repository.GetById(request.ProductId, cancellationToken);

		if (weight == null)
		{
			weight = ProductWeight.Create(
				request.ProductId,
				request.Weight,
				request.Unit);
			await unitOfWork.AddAsync(weight, cancellationToken);
		}
		else
			weight.Update(request.Weight, request.Unit);

		return Unit.Value;
	}
}
