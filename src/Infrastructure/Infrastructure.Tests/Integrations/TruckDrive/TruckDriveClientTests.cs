using System.Net;
using Extensions.Options;
using Integrations.Common;
using Integrations.MarketSource.Connections;
using Integrations.TruckDrive;
using Integrations.TruckDrive.Models;

namespace Infrastructure.Tests.Integrations.TruckDrive;

public sealed class TruckDriveClientTests
{
	private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

	private static string HiddenPrices
		=> TruckDrivePages.Product(TruckDrivePages.Offer(price: "<span>0</span>"));

	private static string VisiblePrices => TruckDrivePages.Product(TruckDrivePages.Offer());

	private readonly StubHandler _handler = new();

	[Fact]
	public async Task GetOffersAsync_WithVisiblePrices_SendsOneRequest()
	{
		_handler.Enqueue(VisiblePrices);

		var response = await CreateClient().GetOffersAsync("A152", "M-FILTER", false, CancellationToken);

		Assert.Equal(TruckDrivePageStatus.Found, response.ValueOrThrow.Status);
		var request = Assert.Single(_handler.Requests);
		Assert.Equal("POST /mvcget/ajax/LoadControl/", request.Line);
		Assert.Contains("name=\"search_brandname\"", request.Body);
		Assert.Contains("search_searchstring=A152&search_brandname=M-FILTER", request.Body);
	}

	[Theory]
	[InlineData(false, "1")]
	[InlineData(true, "500")]
	public async Task GetOffersAsync_PageSizeDependsOnAnalogues(bool withAnalogues, string pageSize)
	{
		_handler.Enqueue(VisiblePrices);

		await CreateClient().GetOffersAsync("A152", "M-FILTER", withAnalogues, CancellationToken);

		var body = Assert.Single(_handler.Requests).Body.ReplaceLineEndings("\n");
		Assert.Contains($"name=\"cp_pagesize\"\n\n{pageSize}\n", body);
		Assert.Contains($"name=\"offers_productoffers_perpage\"\n\n{pageSize}\n", body);
	}

	[Fact]
	public async Task GetOffersAsync_WithHiddenPrices_OpensGuestSessionAndRetriesOnce()
	{
		_handler.Enqueue(HiddenPrices);
		_handler.Enqueue("<html></html>");
		_handler.Enqueue(VisiblePrices);

		var response = await CreateClient().GetOffersAsync("A152", "M-FILTER", false, CancellationToken);

		Assert.Equal(TruckDrivePageStatus.Found, response.ValueOrThrow.Status);
		Assert.Equal(
			["POST /mvcget/ajax/LoadControl/", "GET /", "POST /mvcget/ajax/LoadControl/"],
			_handler.Requests.Select(x => x.Line));
	}

	[Fact]
	public async Task GetOffersAsync_WhenPricesStayHidden_StopsAfterOneRetry()
	{
		_handler.Enqueue(HiddenPrices);
		_handler.Enqueue("<html></html>");
		_handler.Enqueue(HiddenPrices);

		var response = await CreateClient().GetOffersAsync("A152", "M-FILTER", false, CancellationToken);

		Assert.Equal(TruckDrivePageStatus.PricesHidden, response.ValueOrThrow.Status);
		Assert.Equal(3, _handler.Requests.Count);
	}

	[Fact]
	public async Task GetOffersAsync_WhenRefused_ReturnsFail()
	{
		_handler.Enqueue("denied", HttpStatusCode.Forbidden);

		var response = await CreateClient().GetOffersAsync("A152", "M-FILTER", false, CancellationToken);

		Assert.False(response.Success);
		Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
		Assert.Single(_handler.Requests);
	}

	[Fact]
	public async Task GetStoreDescriptionsAsync_SendsIdsAndReadsResponse()
	{
		_handler.Enqueue(
			"""[{"type":"ПрайсЛисты","id":"store-1","description":"6 дней","deliveryProbability":95,"hasReturn":true,"returnDaysCount":14,"hideDeliveryDates":false}]""");

		var response = await CreateClient().GetStoreDescriptionsAsync(["store-1"], CancellationToken);

		var store = Assert.Single(response.ValueOrThrow);
		Assert.Equal(95, store.DeliveryProbability);
		Assert.Equal(14, store.ReturnDaysCount);
		Assert.Equal("[\"store-1\"]", Assert.Single(_handler.Requests).Body);
	}

	private TruckDriveClient CreateClient()
		=> new(new HttpClient(_handler), new StubConnectionProvider(), new ProjectJsonOptions());

	private sealed class StubHandler : HttpMessageHandler
	{
		private readonly Queue<HttpResponseMessage> _responses = [];

		public List<(string Line, string Body)> Requests { get; } = [];

		public void Enqueue(string body, HttpStatusCode statusCode = HttpStatusCode.OK)
			=> _responses.Enqueue(
				new HttpResponseMessage(statusCode)
				{
					Content = new StringContent(body)
				});

		protected override async Task<HttpResponseMessage> SendAsync(
			HttpRequestMessage request,
			CancellationToken cancellationToken)
		{
			var body = request.Content == null
				? string.Empty
				: await request.Content.ReadAsStringAsync(cancellationToken);
			Requests.Add(($"{request.Method} {request.RequestUri!.AbsolutePath}", body));
			return _responses.Dequeue();
		}
	}
}
