namespace Search.Reader.Application.Static;

public static class CacheKeys
{
	public static class CatalogueCharacteristics
	{
		public static TimeSpan Ttl { get; } = TimeSpan.FromMinutes(10);

		public static string Unfiltered => "catalogue-characteristics:unfiltered";
	}
}
