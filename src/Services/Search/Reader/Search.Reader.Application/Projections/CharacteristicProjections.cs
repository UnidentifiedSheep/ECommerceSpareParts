using System.Linq.Expressions;
using Application.Common.Attributes;
using Application.Common.Interfaces.Projections;
using Search.Entities;
using Search.Reader.Application.Dtos.Characteristics;

namespace Search.Reader.Application.Projections;

[Lifetime(Lifetime.Singleton)]
public sealed class CharacteristicDtoProjectionProvider : ProjectionProviderBase<Characteristic, CharacteristicDto>
{
	public override Expression<Func<Characteristic, CharacteristicDto>> Projection { get; } = characteristic =>
		new CharacteristicDto
		{
			Id = characteristic.Id,
			Name = characteristic.Name,
			NormalizedName = characteristic.NormalizedName
		};
}
