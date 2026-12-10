using Search.Entities;

namespace Search.Writer.Application.Interfaces;

public interface IProducerIndexWriter
{
	Task Upsert(IReadOnlyCollection<Producer> producers, CancellationToken cancellationToken = default);

	Task Delete(IReadOnlyCollection<int> ids, CancellationToken cancellationToken = default);
}
