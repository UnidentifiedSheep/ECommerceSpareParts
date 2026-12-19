using Application.Common.Models.History;

namespace Application.Common.Interfaces.History;

public interface IHistoryActivityRenderer
{
	Task<IReadOnlyList<HistoryActivityDto>> RenderAsync(
		IReadOnlyList<HistoryActivityDto> activities,
		CancellationToken cancellationToken = default);
}
