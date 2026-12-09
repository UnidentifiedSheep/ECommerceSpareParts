using System.Linq.Expressions;
using Application.Common.Interfaces;
using Application.Common.Interfaces.Lrt;
using Domain.CommonEntities.Job;
using Domain.CommonEnums;
using LinqKit;

namespace Main.Modules.Jobs.Application.Extensions;

public static class JobKindExtensions
{
	private static readonly Func<Job, JobKind> CompiledKindSelector = GetKindExpression().Compile();

	[Expandable(nameof(GetKindExpression))]
	public static JobKind GetKind(this Job job) => CompiledKindSelector(job);

	public static JobKind GetKind(this ILrtNamedObject lrt)
		=> lrt is IMultiStepLrt ? JobKind.MultiStep : JobKind.SingleRun;

	public static IQueryable<Job> WhereKinds(this IQueryable<Job> query, IReadOnlyCollection<JobKind> kinds)
		=> kinds.Count == 0 ? query : query.AsExpandable().Where(job => kinds.Contains(job.GetKind()));

	private static Expression<Func<Job, JobKind>> GetKindExpression()
		=> job => job is MultiStepJob ? JobKind.MultiStep : JobKind.SingleRun;
}
