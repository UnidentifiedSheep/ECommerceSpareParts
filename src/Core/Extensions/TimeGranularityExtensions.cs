using Enums.Time;

namespace Extensions;

public static class TimeGranularityExtensions
{
	public static DateOnly ToPeriodStart(this DateOnly day, TimeGranularity granularity)
		=> granularity switch
		{
			TimeGranularity.Day => day,
			TimeGranularity.Month => new DateOnly(day.Year, day.Month, 1),
			TimeGranularity.Year => new DateOnly(day.Year, 1, 1),
			_ => throw new ArgumentOutOfRangeException(nameof(granularity), granularity, null)
		};

	public static DateOnly ToPeriodEnd(this DateOnly periodStart, TimeGranularity granularity)
		=> granularity switch
		{
			TimeGranularity.Day => periodStart,
			TimeGranularity.Month => periodStart.AddMonths(1).AddDays(-1),
			TimeGranularity.Year => periodStart.AddYears(1).AddDays(-1),
			_ => throw new ArgumentOutOfRangeException(nameof(granularity), granularity, null)
		};
}
