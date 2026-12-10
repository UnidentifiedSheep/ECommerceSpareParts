namespace Search.Reader.Persistence.Interfaces;

public interface IReplicaIndex
{
	string Name { get; }

	bool IsReady { get; }
}
