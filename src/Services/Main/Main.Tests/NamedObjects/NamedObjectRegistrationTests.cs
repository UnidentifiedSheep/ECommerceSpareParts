using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using NamedObject.Core.Interfaces;

namespace Tests.NamedObjects;

public sealed class NamedObjectRegistrationTests
{
	[Fact]
	public async Task RegisteredNamedObjects_HaveUniqueSystemNamesPerBaseType()
	{
		await using var provider = (ServiceProvider)new ServiceProviderBuilder().Build(
			new ServiceProviderArguments
			{
				PgsqlConnectionString = "Host=localhost;Database=unused;Username=unused;Password=unused",
				CacheConnectionString = "localhost:1,abortConnect=false,connectTimeout=100"
			});
		await using var scope = provider.CreateAsyncScope();

		var baseTypes = provider.GetRequiredService<ServiceCollection>()
			.Select(descriptor => descriptor.ServiceType)
			.Where(type => !type.IsGenericTypeDefinition && typeof(INamedObject).IsAssignableFrom(type))
			.Distinct()
			.ToList();
		baseTypes.Should().NotBeEmpty();

		var duplicates = baseTypes
			.SelectMany(type => scope.ServiceProvider
				.GetServices(type)
				.Cast<INamedObject>()
				.GroupBy(namedObject => namedObject.SystemName, StringComparer.OrdinalIgnoreCase)
				.Where(group => group.Count() > 1)
				.Select(group =>
					$"{type.Name}: '{group.Key}' used by {string.Join(", ", group.Select(x => x.GetType().Name))}"))
			.ToList();

		duplicates.Should().BeEmpty();
	}
}
