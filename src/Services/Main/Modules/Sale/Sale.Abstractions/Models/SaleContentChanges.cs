namespace Main.Modules.Sale.Abstractions.Models;

[Flags]
public enum SaleContentChanges
{
	None = 0,
	Count = 1,
	Price = 2,
	Currency = 4,
	Removed = 8
}
