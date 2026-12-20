using Main.Modules.Sale.Abstractions.Models;

namespace Main.Modules.Sale.Abstractions.Interfaces;

public interface ISaleIssuer
{
	Task<IssuedSale> IssueAsync(IssueSaleRequest request, CancellationToken cancellationToken = default);
}
