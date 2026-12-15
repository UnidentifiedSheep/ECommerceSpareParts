using Search.Entities;

namespace Search.Reader.Application.Extensions;

public static class CharacteristicDictionaryExtensions
{
	public static Characteristic Get(this IReadOnlyDictionary<int, Characteristic> characteristics, int characteristicId)
		=> characteristics.TryGetValue(characteristicId, out var characteristic)
			? characteristic
			: new Characteristic
			{
				Id = characteristicId,
				Name = $"#{characteristicId}",
				NormalizedName = $"#{characteristicId}"
			};
}
