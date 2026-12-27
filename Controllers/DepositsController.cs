using LedgerApi.Data;
using LedgerApi.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LedgerApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class DepositsController(LedgerDb db) : ControllerBase
{
	[HttpPost]
	public async Task<IActionResult> Create(DepositRequest request)
	{
		var amount = request.Amount;
		if (amount <= 0) return BadRequest("Amount must be more than zero.");
		if (request.AccountId == LedgerDb.CashAccountId) return BadRequest("Choose a customer account.");

		// Everything below is saved together, or not at all
		await using var dbTransaction = await db.Database.BeginTransactionAsync();

		await db.Accounts.Where(a => a.Id == LedgerDb.CashAccountId)
			.ExecuteUpdateAsync(s => s.SetProperty(a => a.Balance, a => a.Balance - amount));

		var updated = await db.Accounts.Where(a => a.Id == request.AccountId)
			.ExecuteUpdateAsync(s => s.SetProperty(a => a.Balance, a => a.Balance + amount));

		if (updated == 0) return NotFound("Account not found.");

		var transaction = new LedgerTransaction { Id = Guid.NewGuid() };
		transaction.Entries.Add(new LedgerEntry { AccountId = LedgerDb.CashAccountId, Amount = -amount });
		transaction.Entries.Add(new LedgerEntry { AccountId = request.AccountId, Amount = amount });

		db.Transactions.Add(transaction);
		await db.SaveChangesAsync();
		await dbTransaction.CommitAsync();

		return Ok(new { transactionId = transaction.Id });
	}
}

public record DepositRequest(int AccountId, decimal Amount);