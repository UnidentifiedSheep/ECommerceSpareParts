using System.Globalization;
using Application.Common.Interfaces.Cqrs;
using Application.Common.Interfaces.Lrt;
using Application.Common.Interfaces.Services;
using Attributes;
using Domain.CommonEnums;
using Main.Entities.Product.Exceptions;
using Main.Modules.Product.Application.Lrts.ProductMerge;
using Security.Core.Interfaces;

namespace Main.Modules.Product.Application.Commands.Products.MergeProducts;

[Transactional]
[AutoSave]
public record MergeProductsCommand(int SourceId, int TargetId, Guid? NotifyUserId) : ICommand<MergeProductsResult>;

public record MergeProductsResult(Guid JobId, JobKind Kind);

public class MergeProductsHandler(
	IJobService jobService,
	IJobProvider<ProductMergeLrt, ProductMergeInputState> jobProvider,
	IUserContext userContext) : ICommandHandler<MergeProductsCommand, MergeProductsResult>
{
	public async Task<MergeProductsResult> Handle(MergeProductsCommand request, CancellationToken cancellationToken)
	{
		if (request.SourceId == request.TargetId)
			throw new ProductMergeSelfException();

		var job = jobProvider.Create(
			new ProductMergeInputState
			{
				SourceId = request.SourceId,
				TargetId = request.TargetId,
				RequestedBy = userContext.UserId,
				NotifyUserId = request.NotifyUserId,
				Culture = CultureInfo.CurrentUICulture.Name
			});

		var jobIds = await jobService.TryEnqueueJobsAsync([job], cancellationToken);
		if (jobIds.Count == 0)
			throw new ProductMergeAlreadyQueuedException(request.SourceId, request.TargetId);

		return new MergeProductsResult(jobIds[0], job.Kind);
	}
}
