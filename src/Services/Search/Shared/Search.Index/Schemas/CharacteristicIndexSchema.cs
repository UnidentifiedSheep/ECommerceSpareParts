using Search.Entities;
using Search.Index.Fields;

namespace Search.Index.Schemas;

public sealed class CharacteristicIndexSchema : IndexSchema<Characteristic>
{
	public CharacteristicIndexSchema() => Id = MapId(characteristic => characteristic.Id);

	public override string IndexName => "characteristics";

	public override int Version => 1;

	public IdIndexField<Characteristic, int> Id { get; }
}
