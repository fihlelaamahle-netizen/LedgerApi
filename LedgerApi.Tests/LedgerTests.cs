using System.Net;
using System.Net.Http.Json;
using LedgerApi.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace LedgerApi.Tests;

public class LedgerTests
{
	record Account(int Id, decimal Balance);
	record Result(Guid TransactionId);

	// Starts the app on a fresh test database with two accounts; the first has R100
	static async Task<(HttpClient, int, int)> Setup()
	{
		var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(b => b.UseSetting(
			"ConnectionStrings:Ledger",
			@"Server=(localdb)\MSSQLLocalDB;Database=LedgerDb_Tests;Trusted_Connection=True"));

		using (var scope = factory.Services.CreateScope())
		{
			var db = scope.ServiceProvider.GetRequiredService<LedgerDb>();
			// Safety check: never delete your real database
			Assert.Equal("LedgerDb_Tests", db.Database.GetDbConnection().Database);
			await db.Database.EnsureDeletedAsync();
			await db.Database.MigrateAsync();
		}

		var client = factory.CreateClient(new WebApplicationFactoryClientOptions
		{
			BaseAddress = new Uri("https://localhost")
		});

		var a = await CreateAccount(client, "A");
		var b = await CreateAccount(client, "B");
		var deposit = await client.PostAsJsonAsync("/api/deposits", new { accountId = a, amount = 100 });
		deposit.EnsureSuccessStatusCode();
		return (client, a, b);
	}

	static async Task<int> CreateAccount(HttpClient client, string name)
	{
		var response = await client.PostAsJsonAsync("/api/accounts", new { name });
		return (await response.Content.ReadFromJsonAsync<Account>())!.Id;
	}

	static Task<HttpResponseMessage> Transfer(HttpClient client, int from, int to, decimal amount, string key)
	{
		var request = new HttpRequestMessage(HttpMethod.Post, "/api/transfers")
		{
			Content = JsonContent.Create(new { fromAccountId = from, toAccountId = to, amount })
		};
		request.Headers.Add("Idempotency-Key", key);
		return client.SendAsync(request);
	}

	static async Task<decimal> Balance(HttpClient client, int id) =>
		(await client.GetFromJsonAsync<Account>($"/api/accounts/{id}"))!.Balance;

	[Fact]
	public async Task Same_key_sent_many_times_moves_money_once()
	{
		var (client, a, b) = await Setup();

		var responses = await Task.WhenAll(Enumerable.Range(0, 10)
			.Select(_ => Transfer(client, a, b, 10, "same-key")));

		Assert.All(responses, r => Assert.Equal(HttpStatusCode.OK, r.StatusCode));
		var results = await Task.WhenAll(responses.Select(r => r.Content.ReadFromJsonAsync<Result>()));
		Assert.Single(results.Select(r => r!.TransactionId).Distinct());
		Assert.Equal(90, await Balance(client, a));
		Assert.Equal(10, await Balance(client, b));
	}

	[Fact]
	public async Task Simultaneous_transfers_never_overspend()
	{
		var (client, a, b) = await Setup();

		// 20 transfers of R10 at once, but there is only enough for 10
		var responses = await Task.WhenAll(Enumerable.Range(0, 20)
			.Select(i => Transfer(client, a, b, 10, $"key-{i}")));

		Assert.Equal(10, responses.Count(r => r.StatusCode == HttpStatusCode.OK));
		Assert.Equal(10, responses.Count(r => r.StatusCode == HttpStatusCode.BadRequest));
		Assert.Equal(0, await Balance(client, a));
		Assert.Equal(100, await Balance(client, b));
	}
}