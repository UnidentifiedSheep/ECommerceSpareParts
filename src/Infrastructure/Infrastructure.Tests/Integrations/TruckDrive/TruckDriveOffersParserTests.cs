using Integrations.TruckDrive.Models;
using Integrations.TruckDrive.Parsing;

namespace Infrastructure.Tests.Integrations.TruckDrive;

public sealed class TruckDriveOffersParserTests
{
	[Fact]
	public void Parse_RealPage_ReturnsAllOffers()
	{
		var page = Parse(TruckDrivePages.Found);

		Assert.Equal(TruckDrivePageStatus.Found, page.Status);
		Assert.Equal(21, page.Offers.Count);
		Assert.Contains("Фильтр воздушный", page.ProductName);
		Assert.All(page.Offers, x => Assert.True(x.Price > 1000));
		Assert.All(page.Offers, x => Assert.NotNull(x.DeliveryDays));
		Assert.True(page.Offers.Count(x => x.StoreName == "ЦС Москва") > 1);

		var cheapest = page.Offers.MinBy(x => x.Price)!;
		Assert.Equal(4576, cheapest.Price);
		Assert.Equal("c949e48a-8e69-11eb-8156-001dd8b741ce", cheapest.StoreId);
		Assert.Equal(7, cheapest.Quantity);
		Assert.Equal(2, cheapest.DeliveryDays);
	}

	[Fact]
	public void Parse_NothingFoundPage_ReturnsNotFound()
		=> Assert.Equal(TruckDrivePageStatus.NotFound, Parse(TruckDrivePages.NotFound).Status);

	[Theory]
	[InlineData("")]
	[InlineData("<html><body><h1>Технические работы</h1></body></html>")]
	public void Parse_UnknownMarkup_IsNotTreatedAsNotFound(string html)
		=> Assert.Equal(TruckDrivePageStatus.Unrecognized, Parse(html).Status);

	[Fact]
	public void Parse_ProductWithoutReadableOffers_ReturnsUnrecognized()
		=> Assert.Equal(TruckDrivePageStatus.Unrecognized, Parse(TruckDrivePages.Product("<p>new</p>")).Status);

	[Fact]
	public void Parse_ZeroPrices_ReturnsPricesHidden()
	{
		var html = TruckDrivePages.Product(TruckDrivePages.Offer(price: "<span>  0</span>"));

		Assert.Equal(TruckDrivePageStatus.PricesHidden, Parse(html).Status);
	}

	[Fact]
	public void Parse_DiscountedOffer_TakesActualPrice()
	{
		var offer = ParseOffer(
			TruckDrivePages.Offer(
				price: """
						<span class="offer__product-actual-price"> 2 224</span>
						<div class="offer__product-old-price"> 2 441</div>
						"""));

		Assert.Equal(2224, offer.Price);
	}

	[Theory]
	[InlineData(" 7&nbsp;шт", 7)]
	[InlineData(">10&nbsp;шт", 10)]
	[InlineData("1 200&nbsp;шт", 1200)]
	public void Parse_Quantity(string text, int expected)
		=> Assert.Equal(expected, ParseOffer(TruckDrivePages.Offer(quantity: text)).Quantity);

	[Fact]
	public void Parse_ReadsQuantityCoefficient()
		=> Assert.Equal(4, ParseOffer(TruckDrivePages.Offer(coefficient: "4,000")).QuantityCoefficient);

	[Fact]
	public void Parse_SameStoreTwice_KeepsCheapest()
	{
		var offer = ParseOffer(
			TruckDrivePages.Offer(price: "<span>500</span>") + TruckDrivePages.Offer(price: "<span>300,50</span>"));

		Assert.Equal(300.50m, offer.Price);
	}

	[Fact]
	public void Parse_OnlyAnalogues_ReturnsNotFound()
	{
		var html = TruckDrivePages.Product(
			TruckDrivePages.Offer(),
			"LX273",
			"MANN",
			"catalog-products-table-analogs");

		Assert.Equal(TruckDrivePageStatus.NotFound, Parse(html).Status);
	}

	[Fact]
	public void Parse_Analogues_KeepsOnlyReadableOnes()
	{
		const string wrapper = "catalog-products-table-analogs";
		var html = TruckDrivePages.Product(TruckDrivePages.Offer()) +
			TruckDrivePages.Product(
				TruckDrivePages.Offer(price: "<span>700</span>") +
				TruckDrivePages.Offer("store-2", "<span>650</span>"),
				"LX 273",
				"MANN",
				wrapper) +
			TruckDrivePages.Product(TruckDrivePages.Offer(price: "<span>0</span>"), "HIDDEN", "MANN", wrapper) +
			TruckDrivePages.Product(string.Empty, "EMPTY", "MANN", wrapper) +
			TruckDrivePages.Product(TruckDrivePages.Offer(), "NOBRAND", string.Empty, wrapper);

		var page = Parse(html);

		Assert.Equal(4118, Assert.Single(page.Offers).Price);
		var analogue = Assert.Single(page.Analogues);
		Assert.Equal(("MANN", "LX 273"), (analogue.Brand, analogue.Number));
		Assert.Equal([700m, 650m], analogue.Offers.Select(x => x.Price));
	}

	[Theory]
	[InlineData("a-152", "m-filter", TruckDrivePageStatus.Found)]
	[InlineData("A152", "MANN", TruckDrivePageStatus.NotFound)]
	[InlineData("A153", "M-FILTER", TruckDrivePageStatus.NotFound)]
	public void Parse_ChecksNumberAndBrand(string number, string brand, TruckDrivePageStatus expected)
	{
		var html = TruckDrivePages.Product(TruckDrivePages.Offer());

		Assert.Equal(expected, TruckDriveOffersParser.Parse(html, number, brand).Status);
	}

	private static TruckDriveOffersPage Parse(string html) => TruckDriveOffersParser.Parse(html, "A152", "M-FILTER");

	private static TruckDriveOffer ParseOffer(string offers)
		=> Assert.Single(Parse(TruckDrivePages.Product(offers)).Offers);
}
