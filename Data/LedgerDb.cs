using LedgerApi.Models;
using Microsoft.EntityFrameworkCore;

namespace LedgerApi.Data;

public class LedgerDb(DbContextOptions<LedgerDb> options) : DbContext(options)
{
	public const int CashAccountId = -1;

	public DbSet<Account> Accounts => Set<Account>();
	public DbSet<LedgerTransaction> Transactions => Set<LedgerTransaction>();
	public DbSet<LedgerEntry> LedgerEntries => Set<LedgerEntry>();
	public DbSet<IdempotencyRecord> IdempotencyRecords => Set<IdempotencyRecord>();

	protected override void ConfigureConventions(ModelConfigurationBuilder builder) =>
		builder.Properties<decimal>().HavePrecision(18, 4);

	protected override void OnModelCreating(ModelBuilder builder) =>
		builder.Entity<Account>().HasData(new Account { Id = CashAccountId, Name = "Cash" });
}