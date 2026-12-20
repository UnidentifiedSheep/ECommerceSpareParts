using Application.Common.Attributes;
using Application.Common.Interfaces.Cqrs;
using Application.Common.Interfaces.Repositories;
using Main.Entities.Auth;
using Main.Entities.Exceptions;
using MediatR;

namespace Main.Modules.Identity.Application.Commands.Auth;

[Transactional]
[AutoSave]
public record AddPermissionToRoleCommand(string RoleName, string PermissionName) : ICommand;

public class AddPermissionToRoleHandler(IRepository<Role, string> repository)
	: ICommandHandler<AddPermissionToRoleCommand>
{
	public async Task<Unit> Handle(AddPermissionToRoleCommand request, CancellationToken cancellationToken)
	{
		var criteria = Criteria<Role>
			.New()
			.Include(x => x.RolePermissions)
			.Track()
			.Where(x => x.Name == RoleNames.Normalize(request.RoleName))
			.Build();

		var role = await repository.FirstOrDefaultAsync(criteria, cancellationToken) ??
			throw new RoleNotFoundException(request.RoleName);

		role.AddPermission(request.PermissionName);
		return Unit.Value;
	}
}
