namespace Main.Entities.Sale.Enums;

[Flags]
public enum SaleContentChangeKinds
{
	None = 0,
	Count = 1,
	Price = 2,
	Currency = 4,
	Removed = 8
}
