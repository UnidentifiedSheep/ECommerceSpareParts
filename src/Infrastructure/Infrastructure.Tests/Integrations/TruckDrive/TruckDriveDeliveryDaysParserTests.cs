using Integrations.TruckDrive.Parsing;

namespace Infrastructure.Tests.Integrations.TruckDrive;

public sealed class TruckDriveDeliveryDaysParserTests
{
	[Theory]
	[InlineData("В наличии", 0)]
	[InlineData("Завтра", 1)]
	[InlineData("от 2 дн. ", 2)]
	[InlineData("от 11 дн.", 11)]
	[InlineData("уточняйте", null)]
	[InlineData(null, null)]
	public void ParseOfferDays(string? text, int? expected)
		=> Assert.Equal(expected, TruckDriveDeliveryDaysParser.ParseOfferDays(text));

	[Theory]
	[InlineData(
		"Срок поставки в наши магазины в Москве 6 дней. Срок поставки 9 дней в наши магазины в Санкт-Петербурге. По доставке в г. Краснодар просим уточнять.",
		9)]
	[InlineData("Поставка 8 дней. При заказе товаров в наш магазин в Новосибирске поставка 21 день.", 21)]
	[InlineData("Срок выдачи - в течении 5 часов. Срок доставки в Москву 1-3 дня, в Санкт-Петербург 2-4 дня.", 4)]
	[InlineData("При заказе до 19.00 доставка на следующий день до 12.00 в магазины МКАД 32 км.", null)]
	[InlineData("Доставка 2 раза в день, при заказе до 12 часов. Доставка в Воронеж 1 день.", 1)]
	[InlineData(null, null)]
	public void ParseMaximumDays(string? description, int? expected)
		=> Assert.Equal(expected, TruckDriveDeliveryDaysParser.ParseMaximumDays(description));
}
