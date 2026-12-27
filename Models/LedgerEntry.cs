namespace LedgerApi.Models;

public class LedgerEntry
{
	public long Id { get; set; }
	public Guid LedgerTransactionId { get; set; }
	public int AccountId { get; set; }
	public decimal Amount { get; set; }
}