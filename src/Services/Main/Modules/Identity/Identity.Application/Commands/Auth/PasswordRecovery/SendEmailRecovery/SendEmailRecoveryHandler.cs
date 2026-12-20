using Application.Common.Attributes;
using Application.Common.Interfaces.Cqrs;
using Application.Common.Interfaces.Repositories;
using Locan.Core.Interfaces.Localizers;
using Main.Entities.Enums.Auth;
using Main.Entities.User;
using Main.Modules.Identity.Application.Interfaces.Persistence;
using Main.Modules.Identity.Application.Interfaces.Services;
using Main.Modules.Identity.Application.Interfaces.Services.PayloadProvider;
using Main.Modules.Identity.Application.Notifications;
using MediatR;
using Notification.Core.Interfaces.Notification;
using Notification.Core.Recipients;
using Security.Core.Interfaces;

namespace Main.Modules.Identity.Application.Commands.Auth.PasswordRecovery.SendEmailRecovery;

[Transactional]
[AutoSave]
public record SendEmailRecoveryCommand(string Email) : ICommand;

public class SendEmailRecoveryHandler(
	IJsonSigner jsonSigner,
	IUserRepository userRepository,
	INotificationService notificationService,
	IContextualLocalizer localizer,
	IResetPayloadProvider payloadProvider,
	IAuthLinkProvider appLinkProvider) : ICommandHandler<SendEmailRecoveryCommand>
{
	public async Task<Unit> Handle(SendEmailRecoveryCommand request, CancellationToken cancellationToken)
	{
		var user = await userRepository.GetUserByPrimaryEmailAsync(
			request.Email,
			Criteria<User>.New().Track(false).Build(),
			cancellationToken);

		if (user == null)
			return Unit.Value;

		var signed = jsonSigner.Sign(await payloadProvider.GetPayload(user.Id, ResetType.PasswordReset));
		var resetUrl = await appLinkProvider.CreatePasswordResetUrlAsync(signed, cancellationToken);

		await notificationService.QueueAsync(
			user.Id,
			new PasswordResetNotification(
				new PasswordResetNotificationData(localizer, resetUrl.AbsoluteUri)),
			[new EmailRecipient(request.Email)],
			cancellationToken);

		return Unit.Value;
	}
}
