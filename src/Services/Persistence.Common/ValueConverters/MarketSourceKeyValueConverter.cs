using MarketSources.Models;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Persistence.Common.ValueConverters;

public sealed class MarketSourceKeyValueConverter()
	: ValueConverter<MarketSourceKey, string>(key => key.Value, value => new MarketSourceKey(value));
