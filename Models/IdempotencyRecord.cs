using System.ComponentModel.DataAnnotations;

namespace LedgerApi.Models;

public class IdempotencyRecord
{
	[Key, MaxLength(100)]
	public string Key { get; set; } = "";
	public int FromAccountId { get; set; }
	public int ToAccountId { get; set; }
	public decimal Amount { get; set; }
	public Guid TransactionId { get; set; }
}