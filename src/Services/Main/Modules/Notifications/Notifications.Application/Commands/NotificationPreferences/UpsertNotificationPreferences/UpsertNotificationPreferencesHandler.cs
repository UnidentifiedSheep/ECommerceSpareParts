using Application.Common.Attributes;
using Application.Common.Interfaces.Cqrs;
using Application.Common.Interfaces.Persistence;
using Application.Common.Interfaces.Repositories;
using Main.Entities.User;
using Main.Modules.Notifications.Application.Dtos.NotificationPreference;
using MediatR;
using Notification.Core.Recipients;

namespace Main.Modules.Notifications.Application.Commands.NotificationPreferences.UpsertNotificationPreferences;

[Transactional]
[AutoSave]
public record UpsertNotificationPreferencesCommand(
	Guid UserId,
	IReadOnlyCollection<UpsertUserNotificationPreferenceDto> Preferences) : ICommand;

public class UpsertNotificationPreferencesHandler(
	IRepository<UserNotificationPreference, UserNotificationPreferenceKey> repository,
	IUnitOfWork unitOfWork
) : ICommandHandler<UpsertNotificationPreferencesCommand>
{
	public async Task<Unit> Handle(
		UpsertNotificationPreferencesCommand request,
		CancellationToken cancellationToken)
	{
		if (request.Preferences.Count == 0) return Unit.Value;
		var channels = request.Preferences.Select(x => x.ChannelName).ToList();

		var preferences = (await repository.ListAsync(
				Criteria<UserNotificationPreference>
					.New()
					.Where(x => x.UserId == request.UserId)
					.Where(x => channels.Contains(x.ChannelName))
					.Track()
					.Build(),
				cancellationToken))
			.ToDictionary(x => x.ChannelName);

		var toAdd = new List<UserNotificationPreference>();

		foreach (var patch in request.Preferences)
		{
			UserNotificationPreference preference;
			if (preferences.TryGetValue(patch.ChannelName, out var value))
				preference = value;
			else
			{
				preference = UserNotificationPreference.Create(request.UserId, patch.ChannelName);
				toAdd.Add(preference);
			}

			preference.SetEnabled(patch.IsEnabled);

			if (preference.ChannelName == InAppRecipient.ChannelName)
				preference.Enable();
		}

		await unitOfWork.AddRangeAsync(toAdd, cancellationToken);
		return Unit.Value;
	}
}
