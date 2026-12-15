using Search.Entities;

namespace Search.Reader.Application.Interfaces;

public interface ICharacteristicRepository
{
	IReadOnlyDictionary<int, Characteristic> GetAll();
}
