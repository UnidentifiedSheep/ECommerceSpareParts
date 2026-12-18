using System.Linq.Expressions;
using Domain;
using Domain.Extensions;
using Domain.Interfaces;
using Domain.Validation;
using Main.Entities.Sale.Enums;

namespace Main.Entities.Sale.Sale;

public class Sale : AuditableEntity<Sale, Guid>,
	ILinqEntity<Sale, Guid>,
	IGenerateAutomaticDomainEvents,
	IVersionable<uint>
{
	private readonly List<SaleContent> _contents = [];

	private Sale()
	{
	}

	private Sale(
		Guid userId,
		Guid organizationId,
		Guid transactionId,
		int currencyId,
		string storageCode,
		DateTime saleDate)
	{
		Id = Guid.CreateVersion7();
		TransactionId = transactionId;
		CurrencyId = currencyId;
		UserId = userId;
		OrganizationId = organizationId;
		StorageCode = storageCode;
		SaleDatetime = saleDate;
		State = SaleState.Draft;
	}

	public Guid Id { get; }

	public Guid UserId { get; private set; }

	public Guid OrganizationId { get; private set; }

	public Guid TransactionId { get; private set; }

	public int CurrencyId { get; private set; }


	public string StorageCode { get; private set; } = null!;

	public string? Comment { get; private set; }

	public DateTime SaleDatetime { get; private set; }

	public SaleState State { get; private set; }

	public IReadOnlyList<SaleContent> Contents => _contents;

	public static Expression<Func<Sale, Guid>> GetKeySelector() => x => x.Id;

	public static Expression<Func<Sale, bool>> GetEqualityExpression(Guid key) => x => x.Id == key;

	public uint RowVersion { get; private set; }

	public static Sale Create(
		Guid userId,
		Guid organizationId,
		Guid transactionId,
		int currencyId,
		string storageCode,
		DateTime saleDate)
		=> new(
			userId,
			organizationId,
			transactionId,
			currencyId,
			storageCode,
			saleDate);

	public decimal CalculateTotal() => _contents.Sum(content => content.TotalSum);

	public void SetComment(string? comment)
		=> Comment =
			comment.NullIfWhiteSpace()?.EnsureMaxLength(256, SaleCommentMaxMessage.Instance);

	public void AddContent(SaleContent content)
	{
		if (content.SaleId != Guid.Empty && content.SaleId != Id)
			throw new InvalidOperationException("Content already added to another sale");
		content.SetSaleId(Id);
		_contents.Add(content);
	}

	public void RemoveContent(SaleContent content)
	{
		if (content.SaleId != GetId())
			throw new InvalidOperationException("Invalid sale id in sale content");
		content.NotifyChanging(SaleContentChangeKinds.Removed);
		_contents.Remove(content);
	}

	public void SetDateTime(DateTime dateTime)
	{
		if (SaleDatetime == dateTime) return;
		SaleDatetime = dateTime;
		NotifyFinancialInfoChanged();
	}

	public void SetCurrency(int currencyId)
	{
		if (CurrencyId == currencyId) return;
		CurrencyId = currencyId;
		foreach (var content in _contents)
			content.NotifyChanging(SaleContentChangeKinds.Currency);
		NotifyFinancialInfoChanged();
	}


	public void SetTransactionId(Guid transactionId) => TransactionId = transactionId;

	public void Complete()
	{
		if (State == SaleState.Deleted)
			throw new InvalidOperationException("Cannot complete deleted sale");

		if (Contents.Count == 0)
			throw new InvalidOperationException("Cannot complete empty sale");

		State = SaleState.Completed;
		NotifyFinancialInfoChanged();
	}

	public void Delete()
	{
		if (State == SaleState.Deleted)
			return;

		State = SaleState.Deleted;
		foreach (var content in _contents)
			content.NotifyChanging(SaleContentChangeKinds.Removed);
		NotifyFinancialInfoChanged();
	}

	private void NotifyFinancialInfoChanged()
	{
		foreach (var content in _contents)
			content.NotifyFinancialInfoChanged();
	}

	public override void OnUpdated()
	{
		if (State == SaleState.Deleted)
			AddEntityDeleteDomainEvent();
		else
			base.OnUpdated();
	}

	public override Guid GetId() => Id;
}
