using Application.Common.Attributes;
using Application.Common.Interfaces.Cqrs;
using Application.Common.Interfaces.Persistence;

namespace Main.Modules.Organization.Application.Commands.Organizations.CreateOrganization;

[Transactional]
[AutoSave]
public record CreateOrganizationCommand(Guid OwnerId, string Name, string SystemName)
	: ICommand<CreateOrganizationResult>;

public record CreateOrganizationResult(Guid OrganizationId);

public class CreateOrganizationHandler(IUnitOfWork unitOfWork)
	: ICommandHandler<CreateOrganizationCommand, CreateOrganizationResult>
{
	public async Task<CreateOrganizationResult> Handle(
		CreateOrganizationCommand request,
		CancellationToken cancellationToken)
	{
		var organization = Entities.Organization.Organization.Organization.CreateBusiness(
			request.Name,
			request.SystemName,
			request.OwnerId);

		await unitOfWork.AddAsync(organization, cancellationToken);

		return new CreateOrganizationResult(organization.Id);
	}
}
