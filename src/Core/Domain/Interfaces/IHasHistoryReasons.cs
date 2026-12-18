using Domain.CommonEntities.History;

namespace Domain.Interfaces;

public interface IHasHistoryReasons
{
	IReadOnlyCollection<EntityHistoryReason> FlushHistoryReasons();
}
