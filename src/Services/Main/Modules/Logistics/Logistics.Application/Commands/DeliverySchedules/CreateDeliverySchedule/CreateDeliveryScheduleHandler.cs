using Application.Common.Attributes;
using Application.Common.Interfaces.Cqrs;
using Application.Common.Interfaces.Persistence;
using Main.Entities.Logistics.Enums;
using Main.Entities.Logistics.Schedule;
using MarketSources.Models;
using MediatR;

namespace Main.Modules.Logistics.Application.Commands.DeliverySchedules.CreateDeliverySchedule;

[AutoSave]
[Transactional]
public record CreateDeliveryScheduleCommand(
	MarketSourceKey Supplier,
	string StorageCode,
	DeliveryDays Days,
	TimeOnly ArrivalTime) : ICommand;

public class CreateDeliveryScheduleHandler(IUnitOfWork unitOfWork) : ICommandHandler<CreateDeliveryScheduleCommand>
{
	public async Task<Unit> Handle(CreateDeliveryScheduleCommand request, CancellationToken cancellationToken)
	{
		var schedule = DeliverySchedule.Create(
			request.Supplier,
			request.StorageCode,
			request.Days,
			request.ArrivalTime);
		await unitOfWork.AddAsync(schedule, cancellationToken);
		return Unit.Value;
	}
}
