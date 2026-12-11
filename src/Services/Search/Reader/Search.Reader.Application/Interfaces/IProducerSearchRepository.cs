using Application.Common.Models;
using Search.Entities;

namespace Search.Reader.Application.Interfaces;

public interface IProducerSearchRepository
{
	IReadOnlyCollection<Producer> Search(string? query, Pagination pagination);
}
