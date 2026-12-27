using LedgerApi.Data;
using LedgerApi.Models;
using Microsoft.AspNetCore.Mvc;

namespace LedgerApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AccountsController(LedgerDb db) : ControllerBase
{
	// POST api/accounts : creates an account with a zero balance
	[HttpPost]
	public async Task<ActionResult<Account>> Create(CreateAccountRequest request)
	{
		var account = new Account { Name = request.Name };
		db.Accounts.Add(account);
		await db.SaveChangesAsync();
		return CreatedAtAction(nameof(Get), new { id = account.Id }, account);
	}

	// GET api/accounts/1 : returns one account
	[HttpGet("{id}")]
	public async Task<ActionResult<Account>> Get(int id)
	{
		var account = await db.Accounts.FindAsync(id);
		if (account is null) return NotFound();
		return account;
	}
}

public record CreateAccountRequest(string Name);