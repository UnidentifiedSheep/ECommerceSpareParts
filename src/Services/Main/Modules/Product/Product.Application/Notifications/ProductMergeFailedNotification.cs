using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Locan.Core.Interfaces.Localizers;
using Main.Entities.Product;
using Notification.Core.Interfaces.Notification;

namespace Main.Modules.Product.Application.Notifications;

public sealed class ProductMergeFailedNotification(ProductMergeFailedNotificationData model)
	: INotification<ProductMergeFailedNotificationData>, ITextNotification
{
	public const string NotificationSystemName = "ProductMergeFailed";

	public string SystemName => NotificationSystemName;

	public ProductMergeFailedNotificationData Model { get; } = model;
}

public sealed record ProductMergeFailedNotificationData : INotificationModel, INotificationModelWithTitle
{
	public ProductMergeFailedNotificationData()
	{
	}

	[SetsRequiredMembers]
	public ProductMergeFailedNotificationData(
		ILocalizer localizer,
		CultureInfo culture,
		Guid jobId,
		int sourceId,
		int targetId,
		string reason)
	{
		JobId = jobId;
		SourceId = sourceId;
		TargetId = targetId;
		Reason = reason;
		Title = localizer.Get(NotificationsProductMergeFailedTitleMessage.Instance, culture);
		AsText = localizer.Get(
			new NotificationsProductMergeFailedTextMessage()
				.WithSourceId(sourceId)
				.WithTargetId(targetId)
				.WithReason(reason),
			culture);
	}

	public required Guid JobId { get; init; }

	public required int SourceId { get; init; }

	public required int TargetId { get; init; }

	public required string Reason { get; init; }

	public required string Title { get; init; }

	public required string AsText { get; init; }
}
