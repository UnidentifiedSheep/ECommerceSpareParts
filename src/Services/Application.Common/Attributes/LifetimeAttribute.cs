namespace Application.Common.Attributes;

[AttributeUsage(AttributeTargets.Class)]
public class LifetimeAttribute(Lifetime lifetime) : Attribute
{
	public Lifetime Lifetime => lifetime;
}
