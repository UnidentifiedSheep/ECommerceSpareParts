using Application.Common.Dtos;
using Application.Common.Interfaces.Cqrs;
using Locan.Core.Interfaces.Localizers;
using NamedObject.Core.Interfaces;

namespace Application.Common.Queries.NamedObjects;

public record GetNamedObjectsQuery(string GroupName) : IQuery<GetNamedObjectsResult>;

public record GetNamedObjectsResult(IReadOnlyList<NamedObjectDto> NamedObjects);

public class GetNamedObjectsHandler(
	INamedObjectGroupResolver resolver,
	IContextualLocalizer localizer)
	: IQueryHandler<GetNamedObjectsQuery, GetNamedObjectsResult>
{
	public Task<GetNamedObjectsResult> Handle(
		GetNamedObjectsQuery request,
		CancellationToken cancellationToken)
	{
		var resolved = resolver
			.GetByGroupName(request.GroupName)
			.All
			.Select(x =>
			{
				var name = x is ILocalizableName named ? localizer.Get(named.NameLocalizationMessage) : null;
				var description = x is ILocalizableDescription described
					? localizer.Get(described.DescriptionLocalizationMessage)
					: null;

				return new NamedObjectDto
				{
					SystemName = x.SystemName,
					Name = name,
					Description = description
				};
			})
			.ToList();

		return Task.FromResult(new GetNamedObjectsResult(resolved));
	}
}
