using System.Globalization;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using Integrations.TruckDrive.Models;

namespace Integrations.TruckDrive.Parsing;

public static partial class TruckDriveOffersParser
{
	private const string AnaloguesSelector = ".catalog-products-table-analogs";

	public static TruckDriveOffersPage Parse(string html, string number, string brand)
	{
		using var document = new HtmlParser().ParseDocument(html);

		var items = document
			.QuerySelectorAll(".catalog-products-table__product-item")
			.ToLookup(x => x.Closest(AnaloguesSelector) != null);
		var products = items[false].ToList();

		if (products.Count == 0)
			return HasNoResults(document)
				? CreatePage(TruckDrivePageStatus.NotFound)
				: CreatePage(TruckDrivePageStatus.Unrecognized);

		if (products.Any(x => GetBrand(x) == null || GetNumber(x) == null))
			return CreatePage(TruckDrivePageStatus.Unrecognized);

		var product = products.FirstOrDefault(x => IsRequested(x, number, brand));
		if (product == null)
			return CreatePage(TruckDrivePageStatus.NotFound);

		var page = ParseProduct(product);
		return page.Status == TruckDrivePageStatus.Found
			? page with { Analogues = items[true].Select(ParseAnalogue).OfType<TruckDriveAnalogue>().ToList() }
			: page;
	}

	private static TruckDriveAnalogue? ParseAnalogue(IElement product)
	{
		if (GetBrand(product) is not { Length: > 0 } brand || GetNumber(product) is not { } number)
			return null;

		var page = ParseProduct(product);

		return page.Status == TruckDrivePageStatus.Found
			? new TruckDriveAnalogue
			{
				Number = number,
				Brand = brand,
				ProductName = page.ProductName,
				Offers = page.Offers
			}
			: null;
	}

	private static TruckDriveOffersPage ParseProduct(IElement product)
	{
		var rows = product
			.QuerySelectorAll(".offer")
			.Where(x => x.QuerySelector("[store-id]") != null)
			.ToList();
		var prices = rows.ConvertAll(ParsePrice);

		if (prices.Any(x => x == 0) && !prices.Any(x => x > 0))
			return CreatePage(TruckDrivePageStatus.PricesHidden);

		var coefficients = GetCoefficients(product);
		var offers = rows
			.Zip(prices, (row, price) => ParseOffer(row, price, coefficients))
			.OfType<TruckDriveOffer>()
			.GroupBy(x => x.StoreId, StringComparer.OrdinalIgnoreCase)
			.Select(x => x.MinBy(offer => offer.Price)!)
			.ToList();

		return offers.Count == 0
			? CreatePage(TruckDrivePageStatus.Unrecognized)
			: new TruckDriveOffersPage
			{
				Status = TruckDrivePageStatus.Found,
				ProductName = GetText(product.QuerySelector(".catalog-products-table__product-name")),
				Offers = offers
			};
	}

	private static TruckDriveOffer? ParseOffer(
		IElement row,
		decimal? price,
		IReadOnlyDictionary<string, int> coefficients)
	{
		var storeId = row.QuerySelector("[store-id]")?.GetAttribute("store-id")?.Trim();
		var quantity = ParseQuantity(row.QuerySelector(".offer__product-quantity")?.TextContent);

		if (string.IsNullOrEmpty(storeId) || price is not { } value || value <= 0 || quantity == null)
			return null;

		var offerId = row.QuerySelector(".offer__quantity-input")?.Id;

		return new TruckDriveOffer
		{
			StoreId = storeId,
			StoreName = GetText(row.QuerySelector(".offer__store_desc")),
			Price = value,
			Quantity = quantity.Value,
			QuantityCoefficient = offerId == null ? 1 : coefficients.GetValueOrDefault(offerId, 1),
			DeliveryDays = TruckDriveDeliveryDaysParser.ParseOfferDays(
				row.QuerySelector(".offer__product-delivery-info-link")?.TextContent)
		};
	}

	private static decimal? ParsePrice(IElement row)
	{
		var price = row.QuerySelector(".offer__product-price .offer__product-actual-price") ??
			row.QuerySelector(".offer__product-price span");

		return ParseDecimal(price?.TextContent);
	}

	private static int? ParseQuantity(string? text)
	{
		var digits = QuantityRegex().Match(text ?? string.Empty).Value;
		return int.TryParse(
			RemoveWhiteSpace(digits),
			NumberStyles.None,
			CultureInfo.InvariantCulture,
			out var quantity)
			? quantity
			: null;
	}

	private static Dictionary<string, int> GetCoefficients(IElement product)
	{
		var result = new Dictionary<string, int>();

		foreach (var input in product.QuerySelectorAll("input[name$='.coefficient']"))
			if (input.Id is { } id && ParseDecimal(input.GetAttribute("value")) is { } value and >= 1)
				result[id] = (int)decimal.Ceiling(value);

		return result;
	}

	private static decimal? ParseDecimal(string? text)
		=> decimal.TryParse(
			RemoveWhiteSpace(text).Replace(',', '.'),
			NumberStyles.AllowDecimalPoint,
			CultureInfo.InvariantCulture,
			out var value)
			? value
			: null;

	private static bool IsRequested(IElement product, string number, string brand)
		=> string.Equals(
				GetBrand(product),
				brand.Trim(),
				StringComparison.OrdinalIgnoreCase) &&
			NormalizeNumber(GetNumber(product)!) == NormalizeNumber(number);

	private static string? GetBrand(IElement product)
		=> product.QuerySelector("[data-brand]")?.GetAttribute("data-brand")?.Trim();

	private static string? GetNumber(IElement product)
		=> GetText(product.QuerySelector(".catalog-products-table__product-art a"));

	private static bool HasNoResults(IParentNode document)
		=> document.QuerySelector(".search-without-results") != null ||
			document.QuerySelector(AnaloguesSelector) != null;

	private static string? GetText(INode? node)
	{
		var text = node?.TextContent.Trim();
		return string.IsNullOrEmpty(text) ? null : text;
	}

	private static string NormalizeNumber(string value)
		=> new(value.Where(char.IsLetterOrDigit).Select(char.ToUpperInvariant).ToArray());

	private static string RemoveWhiteSpace(string? value)
		=> new((value ?? string.Empty).Where(x => !char.IsWhiteSpace(x)).ToArray());

	private static TruckDriveOffersPage CreatePage(TruckDrivePageStatus status) => new() { Status = status };

	[GeneratedRegex(@"[0-9][0-9\s]*")]
	private static partial Regex QuantityRegex();
}
