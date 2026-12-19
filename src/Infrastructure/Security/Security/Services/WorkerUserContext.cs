using Microsoft.Extensions.Options;
using Security.Core.Interfaces;
using Security.Core.Models;

namespace Security.Services;

public class WorkerUserContext(IOptions<SystemOptions> options) : IUserContext
{
	public bool IsAuthenticated => true;

	public Guid UserId => options.Value.SystemId;

	public Guid? UserIdOrNull => options.Value.SystemId;

	public IReadOnlySet<string> Roles => new HashSet<string>();

	public IReadOnlySet<string> Permissions => new HashSet<string>();
}
