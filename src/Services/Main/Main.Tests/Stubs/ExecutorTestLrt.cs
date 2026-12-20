using Application.Common;
using Application.Common.Interfaces;
using Application.Common.Interfaces.Lrt;
using Locan.Core.Interfaces;
using Locan.Core.LocalizableMessages;

namespace Tests.Stubs;

public sealed class ExecutorTestLrt : ILrtNamedObject<NoneInputState>
{
	public const string LrtName = "test-executor-lrt";

	public Func<Guid, Guid, CancellationToken, Task> Handler { get; set; } = (_, _, _) => Task.CompletedTask;

	public string SystemName => LrtName;

	public ILocalizableMessage NameLocalizationMessage => new LocalizableMessage("test-executor-lrt.name");

	public ILocalizableMessage DescriptionLocalizationMessage
		=> new LocalizableMessage("test-executor-lrt.description");

	public Type InputType => typeof(NoneInputState);

	public Type StateType => typeof(NoneInputState);

	public Task ExecuteAsync(
		Guid jobId,
		Guid leaseHolderId,
		CancellationToken cancellationToken = default)
		=> Handler(jobId, leaseHolderId, cancellationToken);
}
