using Application.Common.Abstractions;
using BulkValidation.Core.Interfaces;
using Main.Entities.Product;

namespace Main.Modules.Product.Application.Commands.Products.MergeProducts;

public class MergeProductsDbValidation : AbstractDbValidation<MergeProductsCommand>
{
	public override void Build(IValidationPlan plan, MergeProductsCommand request)
		=> plan
			.ValidateProductExistsId(request.SourceId)
			.ValidateProductExistsId(request.TargetId);
}
