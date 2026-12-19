using System.Linq.Expressions;
using Application.Common.Attributes;
using Application.Common.Interfaces.Projections;
using Main.Entities.Notification;
using Main.Modules.Notifications.Application.Dtos;

namespace Main.Modules.Notifications.Application.Projections;

[Lifetime(Lifetime.Singleton)]
public sealed class InAppNotificationDtoProjectionProvider
	: ProjectionProviderBase<InAppNotification, InAppNotificationDto>
{
	public override Expression<Func<InAppNotification, InAppNotificationDto>> Projection { get; } =
		x => new InAppNotificationDto
		{
			Id = x.Id,
			UserId = x.UserId,
			Text = x.Text,
			CreateAt = x.CreateAt,
			SeenAt = x.SeenAt
		};
}
