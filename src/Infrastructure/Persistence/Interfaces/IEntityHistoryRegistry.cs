using System.Diagnostics.CodeAnalysis;
using Persistence.History;

namespace Persistence.Interfaces;

public interface IEntityHistoryRegistry
{
	bool TryGet(Type clrType, [NotNullWhen(true)] out EntityHistoryTypeOptions? options);
}
