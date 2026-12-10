using Search.Entities;

namespace Search.Writer.Application.Interfaces;

public interface IProducerSearchDocumentProvider
{
	Task<Dictionary<int, Producer?>> GetByIds(IEnumerable<int> ids, CancellationToken cancellationToken = default);
}
