namespace Search.Reader.Application.Interfaces;

public interface ICharacteristicNameRepository
{
	IReadOnlyDictionary<int, string> GetNames();
}
