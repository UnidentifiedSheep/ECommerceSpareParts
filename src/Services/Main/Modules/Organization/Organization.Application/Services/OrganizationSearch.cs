using Application.Common.Interfaces.Repositories;
using Application.Common.Querying;
using Main.Modules.Organization.Abstractions;

namespace Main.Modules.Organization.Application.Services;

public sealed class OrganizationSearch(
	IReadRepository<Entities.Organization.Organization.Organization, Guid> organizations)
	: IOrganizationSearch
{
	public IQueryable<Guid> MatchingIds(string term)
	{
		var words = TextSearch.Words(term);
		if (!TextSearch.IsSearchable(words))
			return organizations.Query.Where(_ => false).Select(organization => organization.Id);

		return organizations.Query
			.WhereContainsAllWords(organization => organization.Name, words)
			.Select(organization => organization.Id);
	}
}
