using Domain.Interfaces.Events;
using Main.Modules.Sale.Abstractions.Models;

namespace Main.Modules.Sale.Abstractions;

public sealed record SaleContentChanging(int SaleContentId, SaleContentChanges Changes, int Count)
	: IBeforeSaveDomainEvent, IBatchableDomainEvent;
