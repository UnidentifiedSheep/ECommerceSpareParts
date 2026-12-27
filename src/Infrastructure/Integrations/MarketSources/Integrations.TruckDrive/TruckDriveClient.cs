using System.Globalization;
using System.Net.Http.Json;
using Extensions.Options;
using Integrations.Client.Core;
using Integrations.Common;
using Integrations.MarketSource.Connections;
using Integrations.TruckDrive.Interfaces;
using Integrations.TruckDrive.Models;
using Integrations.TruckDrive.Parsing;

namespace Integrations.TruckDrive;

public class TruckDriveClient(
	HttpClient client,
	IConnectionProvider<TruckDriveConnection> connectionProvider,
	ProjectJsonOptions jsonOptions) : ClientBase(jsonOptions), ITruckDriveClient
{
	private const int ProductPageSize = 1;

	private const int AnaloguesPageSize = 500;

	private static readonly KeyValuePair<string, string>[] ControlParameters =
	[
		new("cp_controltype", "zw_productoffers.ascx"),
		new("cp_uniquekey", "offers_productoffers"),
		new("cp_issaveuservalues", "true"),
		new("cp_apimode", "true"),
		new("cp_cartapimode", "true"),
		new("cp_donotloadvendordescription", "false"),
		new("cp_donotusetecdoccrossnumbers", "false"),
		new("cp_donotusewsgcrossnumbers", "false"),
		new("cp_donotloadproductimages", "false"),
		new("cp_donotloadtecdocproductimages", "false"),
		new("cp_donotloadproductproperties", "true"),
		new("cp_donotloadtecdocproductproperties", "false"),
		new("cp_donotloadproductcrossnumbers", "true"),
		new("cp_donotloadtecdocproductcrossnumbers", "false"),
		new("cp_apicrossesmaxcount", "0"),
		new("cp_catalogcrossessmaxcount", "0"),
		new("cp_wsgcrossessmaxcount", "0"),
		new("cp_fastestexternalsourcesofferstopcount", "15"),
		new("cp_cheapestexternalsourcesofferstopcount", "15"),
		new("cp_considerrepositoryratingintopexternalsourcesoffers", "false"),
		new("cp_sitetemplatesid", "e654917b-3c24-11ee-81da-001dd8bb1b3d"),
		new("cp_hidecontrolifempty", "false"),
		new("cp_disableserverrendering", "true"),
		new("cp_columnscount", "1"),
		new("cp_isdrawvertical", "false"),
		new("cp_ignoreinstanceid", "false"),
		new("cp_productpage", "/details/"),
		new("cp_searchpage", "/offers/"),
		new("cp_isprimary", "true"),
		new("cp_instanceid", "offers")
	];

	public async Task<Response<TruckDriveOffersPage>> GetOffersAsync(
		string number,
		string brand,
		bool withAnalogues,
		CancellationToken token = default)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(number);
		ArgumentException.ThrowIfNullOrWhiteSpace(brand);

		var connection = await connectionProvider.GetConnectionAsync(token);

		var pageSize = withAnalogues ? AnaloguesPageSize : ProductPageSize;

		var page = await LoadOffersAsync(
			connection,
			number,
			brand,
			pageSize,
			token);
		if (page is not { Success: true, Value.Status: TruckDrivePageStatus.PricesHidden })
			return page;

		var visit = await OpenGuestSessionAsync(connection, token);

		return visit.Success
			? await LoadOffersAsync(
				connection,
				number,
				brand,
				pageSize,
				token)
			: Response<TruckDriveOffersPage>.FromFail(visit);
	}

	public async Task<Response<IReadOnlyList<TruckDriveStoreDescription>>> GetStoreDescriptionsAsync(
		IReadOnlyCollection<string> storeIds,
		CancellationToken token = default)
	{
		if (storeIds.Count == 0)
			return Response<IReadOnlyList<TruckDriveStoreDescription>>.Ok([]);

		var connection = await connectionProvider.GetConnectionAsync(token);

		using var request = CreateRequest(HttpMethod.Post, connection, "/core/api/Stocks/Descriptions");
		request.Content = JsonContent.Create(storeIds);

		using var response = await client.SendAsync(request, token);
		return await ReadResponse<List<TruckDriveStoreDescription>, IReadOnlyList<TruckDriveStoreDescription>>(
			response,
			x => x,
			token);
	}

	private async Task<Response<TruckDriveOffersPage>> LoadOffersAsync(
		TruckDriveConnection connection,
		string number,
		string brand,
		int pageSize,
		CancellationToken token)
	{
		using var request = CreateRequest(HttpMethod.Post, connection, "/mvcget/ajax/LoadControl/");
		request.Content = CreateOffersContent(number, brand, pageSize);

		var page = await SendPageRequestAsync(request, token);

		return page.Success
			? Response<TruckDriveOffersPage>.Ok(TruckDriveOffersParser.Parse(page.ValueOrThrow, number, brand))
			: Response<TruckDriveOffersPage>.FromFail(page);
	}

	private async Task<Response<string>> OpenGuestSessionAsync(
		TruckDriveConnection connection,
		CancellationToken token)
	{
		using var request = CreateRequest(HttpMethod.Get, connection, "/");
		return await SendPageRequestAsync(request, token);
	}

	private async Task<Response<string>> SendPageRequestAsync(HttpRequestMessage request, CancellationToken token)
	{
		using var response = await client.SendAsync(request, token);

		return response.IsSuccessStatusCode
			? Response<string>.Ok(await response.Content.ReadAsStringAsync(token))
			: Response<string>.Fail(response.StatusCode, response.ReasonPhrase);
	}

	private static MultipartFormDataContent CreateOffersContent(string number, string brand, int pageSize)
	{
		var perPage = pageSize.ToString(CultureInfo.InvariantCulture);
		var rawUrl = $"/offers/?search_searchstring={Uri.EscapeDataString(number)}" +
			$"&search_brandname={Uri.EscapeDataString(brand)}" +
			$"&search_searchtype=1&tab-search-line=search-by-articles&offers_productoffers_perpage={perPage}";

		KeyValuePair<string, string>[] searchParameters =
		[
			new("rawurl", rawUrl),
			new("search_searchstring", number),
			new("search_brandname", brand),
			new("search_searchtype", "1"),
			new("tab-search-line", "search-by-articles"),
			new("offers_productoffers_perpage", perPage),
			new("cp_pagesize", perPage)
		];

		var content = new MultipartFormDataContent();

		foreach (var (name, value) in ControlParameters.Concat(searchParameters))
			content.Add(new StringContent(value), $"\"{name}\"");

		return content;
	}

	private static HttpRequestMessage CreateRequest(
		HttpMethod method,
		TruckDriveConnection connection,
		string relativeUrl)
		=> new(method, new Uri(new Uri(connection.BaseUrl), relativeUrl));
}
