namespace LedgerApi.Models;

public class LedgerTransaction
{
	public Guid Id { get; set; }
	public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
	public List<LedgerEntry> Entries { get; set; } = new();
}