namespace Main.Modules.Sale.Abstractions.Models;

public sealed record IssuedSale(Guid SaleId, IReadOnlyList<int> SaleContentIds);
