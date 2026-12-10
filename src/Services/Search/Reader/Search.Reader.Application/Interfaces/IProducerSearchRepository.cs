using Application.Common.Models;
using Search.Entities;

namespace Search.Reader.Application.Interfaces;

public interface IProducerSearchRepository
{
	Task<IReadOnlyCollection<Producer>> Search(
		string? query,
		Pagination pagination,
		CancellationToken cancellationToken = default);
}
