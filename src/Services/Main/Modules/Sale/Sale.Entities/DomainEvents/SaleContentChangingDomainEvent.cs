using Domain.Interfaces.Events;
using Main.Entities.Sale.Enums;

namespace Main.Entities.Sale.DomainEvents;

public sealed record SaleContentChangingDomainEvent(int SaleContentId, SaleContentChangeKinds Changes, int Count)
	: IBeforeSaveDomainEvent, IBatchableDomainEvent;
