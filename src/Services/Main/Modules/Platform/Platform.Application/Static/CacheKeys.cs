namespace Main.Modules.Platform.Application.Static;

public static class CacheKeys
{
	public static class Settings
	{
		public const string All = "settings:all";

		public static TimeSpan Ttl { get; } = TimeSpan.FromMinutes(10);
	}
}
