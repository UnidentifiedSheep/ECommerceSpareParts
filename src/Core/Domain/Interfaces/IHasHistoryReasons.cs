using Locan.Core.Interfaces;

namespace Domain.Interfaces;

public interface IHasHistoryReasons
{
	IReadOnlyCollection<ILocalizableMessage> FlushHistoryReasons();
}
