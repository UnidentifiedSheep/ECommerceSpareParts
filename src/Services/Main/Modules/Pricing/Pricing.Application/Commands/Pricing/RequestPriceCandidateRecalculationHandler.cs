using Application.Common.Attributes;
using Application.Common.Interfaces.Cqrs;
using Application.Common.Interfaces.Lrt;
using Application.Common.Interfaces.Services;
using MediatR;
using Pricing.Application.Dtos.Price;
using Pricing.Application.Lrts.PriceCandidateCalculation;

namespace Pricing.Application.Commands.Pricing;

[Transactional]
[AutoSave]
public record RequestPriceCandidateRecalculationCommand(
	IReadOnlyCollection<PriceRecalculationRequestDto> RecalculationRequests) : ICommand;

public class RequestPriceCandidateRecalculationHandler(
	IJobService jobService,
	IJobProvider<PriceCandidateCalculationLrt, PriceCandidateCalculationState> jobProvider)
	: ICommandHandler<RequestPriceCandidateRecalculationCommand>
{
	public async Task<Unit> Handle(
		RequestPriceCandidateRecalculationCommand requests,
		CancellationToken cancellationToken)
	{
		var items = requests
			.RecalculationRequests
			.Select(x => jobProvider.Create(
				new PriceCandidateCalculationState
				{
					ProductId = x.ProductId, StorageCode = x.StorageCode
				}))
			.ToList();

		await jobService.TryEnqueueJobsAsync(items, cancellationToken);
		return Unit.Value;
	}
}
