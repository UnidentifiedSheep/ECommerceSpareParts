using Carter;

namespace Search.Reader.Api.EndPoints.Producers;

public class SearchProducersEndPoints : ICarterModule
{
	public void AddRoutes(IEndpointRouteBuilder app)
		=> app.MapGroup("/producers").WithTags("Producers").SearchProducers();
}
