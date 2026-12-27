using System.Globalization;
using System.Text.RegularExpressions;

namespace Integrations.TruckDrive.Parsing;

public static partial class TruckDriveDeliveryDaysParser
{
	public static int? ParseOfferDays(string? text)
	{
		var value = text?.Trim();
		if (string.IsNullOrEmpty(value))
			return null;

		if (StartsWith(value, "В наличии") || StartsWith(value, "Сегодня"))
			return 0;
		if (StartsWith(value, "Завтра"))
			return 1;
		if (StartsWith(value, "Послезавтра"))
			return 2;

		var days = DaysRegex().Match(value);
		return days.Success ? GetMinimum(days) : null;
	}

	public static int? ParseMaximumDays(string? description)
	{
		if (string.IsNullOrWhiteSpace(description))
			return null;

		return DaysRegex()
			.Matches(description)
			.Select(x => (int?)ToInt(x.Groups["to"].Value))
			.Max();
	}

	private static int GetMinimum(Match match)
		=> ToInt(match.Groups["from"].Success ? match.Groups["from"].Value : match.Groups["to"].Value);

	private static int ToInt(string value) => int.Parse(value, CultureInfo.InvariantCulture);

	private static bool StartsWith(string value, string prefix)
		=> value.StartsWith(prefix, StringComparison.OrdinalIgnoreCase);

	[GeneratedRegex(
		@"(?<!\d)(?:(?<from>[0-9]{1,3})\s*[-–—]\s*)?(?<to>[0-9]{1,3})\s*(?:дней|день|дня|дн\b)",
		RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
	private static partial Regex DaysRegex();
}
