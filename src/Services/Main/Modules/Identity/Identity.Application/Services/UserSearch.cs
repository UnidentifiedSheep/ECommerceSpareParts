using Application.Common.Interfaces.Repositories;
using Application.Common.Querying;
using Main.Entities.User;
using Main.Entities.User.ValueObjects;
using Main.Modules.Identity.Abstractions.Interfaces;
using Main.Modules.Identity.Application.Interfaces.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Main.Modules.Identity.Application.Services;

public sealed class UserSearch(IReadRepository<User, Guid> users, IUserRepository userRepository)
	: IUserSearch
{
	public IQueryable<Guid> MatchingIds(string term)
	{
		var normalized = UserName.ToNormalized(term);
		if (normalized.Length < TextSearch.MinContainsLength)
			return users.Query.Where(_ => false).Select(user => user.Id);

		var pattern = LikePattern.Contains(normalized);

		return users.Query
			.Where(user => EF.Functions.Like(
				user.UserName.NormalizedValue,
				pattern,
				"\\"))
			.Select(user => user.Id);
	}

	public IQueryable<UserMatch> MatchWithRank(string term)
		=> userRepository
			.SearchWithRank(users.Query, term)
			.Select(match => new UserMatch
			{
				UserId = match.User.Id, Rank = match.Rank
			});
}
