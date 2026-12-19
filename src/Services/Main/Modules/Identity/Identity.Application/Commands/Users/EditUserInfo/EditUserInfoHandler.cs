using Application.Common.Attributes;
using Application.Common.Interfaces.Cqrs;
using Application.Common.Interfaces.Repositories;
using Enums;
using Main.Entities.Exceptions;
using Main.Entities.User;
using Main.Modules.Identity.Application.Dtos.Users;
using Main.Modules.Identity.Application.Extensions;

namespace Main.Modules.Identity.Application.Commands.Users.EditUserInfo;

[Transactional]
[AutoSave]
public record EditUserInfoCommand(Guid UserId, UserInfoDto UserInfo) : ICommand<EditUserInfoResult>;

public record EditUserInfoResult(Guid UserId);

public class EditUserInfoHandler(IRepository<User, Guid> repository)
	: ICommandHandler<EditUserInfoCommand, EditUserInfoResult>
{
	public async Task<EditUserInfoResult> Handle(
		EditUserInfoCommand request,
		CancellationToken cancellationToken)
	{
		var criteria = Criteria<User>
			.New()
			.Where(x => x.Id == request.UserId)
			.Include(x => x.UserInfo)
			.WhereDoesNotHaveRole(Role.System)
			.Track()
			.Build();

		var user = await repository.FirstOrDefaultAsync(criteria, cancellationToken) ??
			throw new UserNotFoundException(request.UserId);

		user.SetUserInfo(
			request.UserInfo.Name,
			request.UserInfo.Surname,
			request.UserInfo.Description);

		return new EditUserInfoResult(user.Id);
	}
}
