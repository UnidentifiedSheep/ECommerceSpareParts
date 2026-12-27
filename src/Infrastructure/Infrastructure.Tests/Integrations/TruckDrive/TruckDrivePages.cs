namespace Infrastructure.Tests.Integrations.TruckDrive;

internal static class TruckDrivePages
{
	public static string Found => Read("found");

	public static string NotFound => Read("not-found");

	public static string Product(string offers, string number = "A152", string brand = "M-FILTER", string wrapper = "")
		=> $"""
			<div class="catalog-products-wrapper {wrapper}">
			<div class="catalog-products-table__product-item">
			<div data-brand="{brand}">{brand}</div>
			<div class="catalog-products-table__product-art"><a href="#">{number}</a></div>
			<div class="offers">{offers}</div>
			</div></div>
			""";

	public static string Offer(
		string storeId = "store-1",
		string price = "<span> 4 118</span>",
		string quantity = " 7&nbsp;шт",
		string delivery = "Завтра",
		string coefficient = "1,000")
		=> $"""
			<div class="offer" style="display: none;">
			<span class="offer__store_desc">ЦС Москва</span>
			<div class="offer__product-quantity">{quantity}</div>
			<div class="offer__product-delivery-time" store-id="{storeId}">
			<div class="offer__product-delivery-info-link">{delivery}</div></div>
			<div class="offer__product-price">{price}</div>
			<input id="input-{storeId}" class="offer__quantity-input" value="1"/>
			</div>
			<input id="input-{storeId}" type="hidden" name="[0].coefficient" value="{coefficient}"/>
			""";

	private static string Read(string name)
	{
		var assembly = typeof(TruckDrivePages).Assembly;
		var resource = assembly.GetManifestResourceNames().Single(x => x.EndsWith($".Pages.{name}.html"));
		using var reader = new StreamReader(assembly.GetManifestResourceStream(resource)!);
		return reader.ReadToEnd();
	}
}
