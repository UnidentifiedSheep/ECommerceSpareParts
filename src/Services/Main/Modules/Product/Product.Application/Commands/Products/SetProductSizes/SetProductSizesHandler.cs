using Application.Common.Attributes;
using Application.Common.Interfaces.Cqrs;
using Application.Common.Interfaces.Persistence;
using Application.Common.Interfaces.Repositories;
using Enums.Units;
using Main.Entities.Product.Product;
using MediatR;

namespace Main.Modules.Product.Application.Commands.Products.SetProductSizes;

[AutoSave]
[Transactional]
public record SetProductSizesCommand(
	int ProductId,
	decimal Length,
	decimal Width,
	decimal Height,
	DimensionUnit Unit) : ICommand;

public class SetProductSizesHandler(IRepository<ProductSize, int> repository, IUnitOfWork unitOfWork)
	: ICommandHandler<SetProductSizesCommand>
{
	public async Task<Unit> Handle(SetProductSizesCommand request, CancellationToken cancellationToken)
	{
		var height = request.Height;
		var length = request.Length;
		var width = request.Width;
		var unit = request.Unit;
		var sizes = await repository.GetById(request.ProductId, cancellationToken);

		if (sizes == null)
		{
			sizes = ProductSize.Create(
				request.ProductId,
				length,
				width,
				height,
				unit);
			await unitOfWork.AddAsync(sizes, cancellationToken);
		}

		sizes.SetLength(length);
		sizes.SetWidth(width);
		sizes.SetHeight(height);
		sizes.SetUnit(unit);

		return Unit.Value;
	}
}
