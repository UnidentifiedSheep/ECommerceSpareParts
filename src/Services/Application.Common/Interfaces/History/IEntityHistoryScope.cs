namespace Application.Common.Interfaces.History;

public interface IEntityHistoryScope
{
	Guid ChangeSetId { get; }

	void Reset();
}
