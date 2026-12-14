using Search.Entities;

namespace Search.Writer.Application.Interfaces;

public interface ICharacteristicIndexWriter
{
	Task Apply(IReadOnlyCollection<Characteristic> characteristics, CancellationToken cancellationToken = default);

	Task Delete(IReadOnlyCollection<int> ids, CancellationToken cancellationToken = default);
}
