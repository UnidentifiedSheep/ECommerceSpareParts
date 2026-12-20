using Main.Api.GraphQl.DataLoaders;
using Main.Api.GraphQl.Types;
using Main.Api.GraphQl.Types.Organization;
using Main.Api.GraphQl.Types.Product;
using Main.Api.GraphQl.Types.Sale;
using Main.Api.GraphQl.Types.User;
using SchemaGeneration.Abstractions.Enums;

namespace Main.Api.GraphQl.References;

public static class GqlReferenceFactory
{
	public static string TypeName(SchemaEntity entity)
		=> entity switch
		{
			SchemaEntity.Product => "Product",
			SchemaEntity.Organization => "Organization",
			SchemaEntity.User => "User",
			SchemaEntity.Storage => "Storage",
			SchemaEntity.Currency => "Currency",
			SchemaEntity.SaleContent => "SaleContent",
			_ => throw new NotSupportedException($"Reference entity '{entity}' is not supported.")
		};

	public static object Create(SchemaEntity entity, object key)
		=> entity switch
		{
			SchemaEntity.Product => new GqlProduct(Key<int>(entity, key)),
			SchemaEntity.Organization => new GqlOrganization(Key<Guid>(entity, key)),
			SchemaEntity.User => new GqlUser(Key<Guid>(entity, key)),
			SchemaEntity.Storage => new GqlStorage(Key<string>(entity, key)),
			_ => throw new NotSupportedException($"Reference entity '{entity}' cannot be created synchronously.")
		};

	public static async ValueTask<object?> CreateAsync(
		SchemaEntity entity,
		object? key,
		IServiceProvider services,
		CancellationToken cancellationToken)
	{
		if (key is null)
			return null;

		switch (entity)
		{
			case SchemaEntity.Currency:
				var currency = await services.GetRequiredService<ICurrencyByIdDataLoader>()
					.LoadAsync(Key<int>(entity, key), cancellationToken);
				return currency is null ? null : new GqlCurrency(currency);
			case SchemaEntity.SaleContent:
				var content = await services.GetRequiredService<ISaleContentByIdDataLoader>()
					.LoadAsync(Key<int>(entity, key), cancellationToken);
				return content is null ? null : new GqlSaleContent(content);
			default:
				return Create(entity, key);
		}
	}

	private static T Key<T>(SchemaEntity entity, object key)
		=> key is T value
			? value
			: throw new ArgumentException($"Key '{key}' of type '{key.GetType().Name}' does not match reference entity '{entity}'.");
}
