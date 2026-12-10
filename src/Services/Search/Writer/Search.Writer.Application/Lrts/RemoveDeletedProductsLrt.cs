using Application.Common;
using Application.Common.Interfaces;
using Locan.Core.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Search.Abstractions;
using Search.Abstractions.Options;
using Search.Writer.Application.Interfaces;

namespace Search.Writer.Application.Lrts;

public sealed class RemoveDeletedProductsLrt(
	IProductIndexWriter writer,
	IOptionsMonitor<DeletedProductsCleanupOptions> options,
	TimeProvider timeProvider,
	ILogger<RemoveDeletedProductsLrt> logger) : ILrtNamedObject<NoneInputState>
{
	public const string Name = nameof(RemoveDeletedProductsLrt);

	public string SystemName => Name;

	public Type InputType => typeof(NoneInputState);

	public Type StateType => typeof(NoneInputState);

	public ILocalizableMessage NameLocalizationMessage => LrtDeletedProductsRemovalNameMessage.Instance;

	public ILocalizableMessage DescriptionLocalizationMessage => LrtDeletedProductsRemovalDescriptionMessage.Instance;

	public async Task ExecuteAsync(Guid jobId, Guid leaseHolderId, CancellationToken cancellationToken = default)
	{
		var deletedBefore = timeProvider.GetUtcNow().UtcDateTime.AddDays(-options.CurrentValue.RetentionDays);
		var deleted = await writer.DeleteDeletedBefore(deletedBefore, cancellationToken);
		logger.LogInformation(
			"Removed {DeletedCount} product documents marked as deleted at or before {DeletedBefore}.",
			deleted,
			deletedBefore);
	}
}
