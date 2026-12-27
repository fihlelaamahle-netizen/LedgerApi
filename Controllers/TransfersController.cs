using LedgerApi.Data;
using LedgerApi.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace LedgerApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TransfersController(LedgerDb db) : ControllerBase
{
	[HttpPost]
	public async Task<IActionResult> Create(
		TransferRequest request,
		[FromHeader(Name = "Idempotency-Key")] string? key)
	{
		var (fromId, toId, amount) = request;

		if (string.IsNullOrWhiteSpace(key) || key.Length > 100)
			return BadRequest("Send an Idempotency-Key header of up to 100 characters.");
		if (amount <= 0 || decimal.Round(amount, 4) != amount)
			return BadRequest("Enter a positive amount with at most 4 decimals.");
		if (fromId == toId) return BadRequest("Choose two different accounts.");
		if (fromId == LedgerDb.CashAccountId || toId == LedgerDb.CashAccountId)
			return BadRequest("Choose customer accounts.");

		await using var dbTransaction = await db.Database.BeginTransactionAsync();

		// Claim the key first. The primary key stops a second copy getting through.
		var record = new IdempotencyRecord
		{
			Key = key,
			FromAccountId = fromId,
			ToAccountId = toId,
			Amount = amount,
			TransactionId = Guid.NewGuid()
		};
		db.IdempotencyRecords.Add(record);

		try
		{
			await db.SaveChangesAsync();
		}
		catch (DbUpdateException e) when (e.InnerException is SqlException { Number: 2627 or 2601 })
		{
			await dbTransaction.RollbackAsync();
			db.ChangeTracker.Clear();
			var old = await db.IdempotencyRecords.SingleAsync(r => r.Key == key);

			if (old.FromAccountId != fromId || old.ToAccountId != toId || old.Amount != amount)
				return Conflict("This key was already used for a different transfer.");

			return Ok(new { transactionId = old.TransactionId });
		}

		// Lock the lower id first, so opposite transfers can't deadlock
		var first = await LockAccount(Math.Min(fromId, toId));
		var second = await LockAccount(Math.Max(fromId, toId));
		if (first is null || second is null) return NotFound("Account not found.");

		var from = first.Id == fromId ? first : second;
		var to = first.Id == toId ? first : second;

		if (from.Balance < amount) return BadRequest("Insufficient funds.");

		from.Balance -= amount;
		to.Balance += amount;

		var transaction = new LedgerTransaction { Id = record.TransactionId };
		transaction.Entries.Add(new LedgerEntry { AccountId = fromId, Amount = -amount });
		transaction.Entries.Add(new LedgerEntry { AccountId = toId, Amount = amount });
		db.Transactions.Add(transaction);

		await db.SaveChangesAsync();
		await dbTransaction.CommitAsync();

		return Ok(new { transactionId = transaction.Id });
	}

	private async Task<Account?> LockAccount(int id)
	{
		var rows = await db.Accounts
			.FromSql($"SELECT * FROM Accounts WITH (UPDLOCK, ROWLOCK) WHERE Id = {id}")
			.ToListAsync();
		return rows.SingleOrDefault();
	}
}

public record TransferRequest(int FromAccountId, int ToAccountId, decimal Amount);