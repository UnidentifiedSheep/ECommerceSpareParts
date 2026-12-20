namespace Extensions;

public static class Rounding
{
	public static decimal RoundToStep(decimal value, decimal step) => Math.Round(value / step) * step;
}
