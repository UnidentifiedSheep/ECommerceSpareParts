using CsvHelper;
using CsvHelper.Configuration;
using CsvHelper.TypeConversion;
using MarketSources.Models;

namespace MarketSources.Csv;

public sealed class MarketSourceKeyCsvConverter : DefaultTypeConverter
{
	public override object? ConvertFromString(string? text, IReaderRow row, MemberMapData memberMapData)
	{
		try
		{
			return new MarketSourceKey(text!);
		}
		catch (ArgumentException)
		{
			return base.ConvertFromString(text, row, memberMapData);
		}
	}
}
