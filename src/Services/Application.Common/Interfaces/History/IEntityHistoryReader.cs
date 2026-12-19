using Application.Common.Models;
using Application.Common.Models.History;

namespace Application.Common.Interfaces.History;

public interface IEntityHistoryReader
{
	Task<IReadOnlyList<HistoryActivityDto>> GetActivitiesAsync(
		string aggregateType,
		string aggregateKey,
		Pagination pagination,
		CancellationToken cancellationToken = default);
}
