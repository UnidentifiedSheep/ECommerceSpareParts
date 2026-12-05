using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Locan.Core.Interfaces.Localizers;
using Main.Entities.Product;
using Notification.Core.Interfaces.Notification;

namespace Main.Modules.Product.Application.Notifications;

public sealed class ProductMergeCompletedNotification(ProductMergeCompletedNotificationData model)
	: INotification<ProductMergeCompletedNotificationData>, ITextNotification
{
	public const string NotificationSystemName = "ProductMergeCompleted";

	public string SystemName => NotificationSystemName;

	public ProductMergeCompletedNotificationData Model { get; } = model;
}

public sealed record ProductMergeCompletedNotificationData : INotificationModel, INotificationModelWithTitle
{
	public ProductMergeCompletedNotificationData()
	{
	}

	[SetsRequiredMembers]
	public ProductMergeCompletedNotificationData(
		ILocalizer localizer,
		CultureInfo culture,
		Guid jobId,
		int sourceId,
		string sourceSku,
		int targetId)
	{
		JobId = jobId;
		SourceId = sourceId;
		SourceSku = sourceSku;
		TargetId = targetId;
		Title = localizer.Get(NotificationsProductMergeCompletedTitleMessage.Instance, culture);
		AsText = localizer.Get(
			new NotificationsProductMergeCompletedTextMessage()
				.WithSourceId(sourceId)
				.WithSourceSku(sourceSku)
				.WithTargetId(targetId),
			culture);
	}

	public required Guid JobId { get; init; }

	public required int SourceId { get; init; }

	public required string SourceSku { get; init; }

	public required int TargetId { get; init; }

	public required string Title { get; init; }

	public required string AsText { get; init; }
}
