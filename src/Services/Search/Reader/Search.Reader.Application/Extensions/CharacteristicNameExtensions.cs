namespace Search.Reader.Application.Extensions;

public static class CharacteristicNameExtensions
{
	public static string NameOf(this IReadOnlyDictionary<int, string> names, int characteristicId)
		=> names.TryGetValue(characteristicId, out var name) ? name : $"#{characteristicId}";
}
