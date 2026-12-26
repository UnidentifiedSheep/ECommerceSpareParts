using HotChocolate;
using HotChocolate.Types.Composite;
using Main.Api.GraphQl.Analytics.Queries;
using Main.Api.GraphQl.Jobs.Queries;
using Main.Api.GraphQl.Logistics.Queries;
using Main.Api.GraphQl.MarketSources.Queries;
using Main.Api.GraphQl.Pricing.Queries;

namespace Main.Api.GraphQl.Queries;

[GraphQLName("Query")]
public sealed class RootQuery
{
	[GraphQLName("analytics")]
	public AnalyticsQueries Analytics => new();

	[GraphQLName("users")]
	public UserQueries Users => new();

	[GraphQLName("roles")]
	public RoleQueries Roles => new();

	[GraphQLName("options")]
	public OptionQueries Options => new();

	[GraphQLName("organizations")]
	public OrganizationQueries Organizations => new();

	[GraphQLName("transactions")]
	public TransactionQueries Transactions => new();

	[GraphQLName("purchases")]
	public PurchaseQueries Purchases => new();

	[GraphQLName("orders")]
	public OrderQueries Orders => new();

	[GraphQLName("sales")]
	public SaleQueries Sales => new();

	[GraphQLName("products")]
	[Shareable]
	public ProductQueries Product => new();

	[GraphQLName("productGroups")]
	public ProductGroupQueries ProductGroups => new();

	[GraphQLName("characteristics")]
	public CharacteristicQueries Characteristics => new();

	[GraphQLName("catalogueCandidates")]
	public CatalogueCandidateQueries CatalogueCandidate => new();

	[GraphQLName("producers")]
	[Shareable]
	public ProducerQueries Producer => new();

	[GraphQLName("storages")]
	public StorageQueries Storages => new();

	[GraphQLName("uploads")]
	public UploadQueries Uploads => new();

	[GraphQLName("storageContents")]
	public StorageContentQueries StorageContent => new();

	[GraphQLName("notifications")]
	public NotificationQueries Notification => new();

	[GraphQLName("documents")]
	public DocumentQueries Documents => new();

	[GraphQLName("currencies")]
	public CurrencyQueries Currencies => new();

	[GraphQLName("jobs")]
	public JobQueries Jobs => new();

	[GraphQLName("jobSchedules")]
	public JobScheduleQueries JobSchedules => new();

	[GraphQLName("markupGroups")]
	public MarkupGroupQueries MarkupGroups => new();

	[GraphQLName("priceAppliers")]
	public PriceApplierQueries PriceAppliers => new();

	[GraphQLName("deliverySchedules")]
	public DeliveryScheduleQueries DeliverySchedules => new();

	[GraphQLName("marketSources")]
	public MarketSourceQueries MarketSources => new();
}
