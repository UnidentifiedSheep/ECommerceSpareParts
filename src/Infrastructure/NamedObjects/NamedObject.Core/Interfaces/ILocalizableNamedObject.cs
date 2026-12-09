using Locan.Core.Interfaces;

namespace NamedObject.Core.Interfaces;

public interface ILocalizableName
{
	ILocalizableMessage NameLocalizationMessage { get; }
}

public interface ILocalizableDescription
{
	ILocalizableMessage DescriptionLocalizationMessage { get; }
}

public interface ILocalizableNamedObject : INamedObject, ILocalizableName, ILocalizableDescription;
