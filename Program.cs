using LedgerApi.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

// Tells the app how to create LedgerDb. This must be above builder.Build().
builder.Services.AddDbContext<LedgerDb>(options =>
	options.UseSqlServer(builder.Configuration.GetConnectionString("Ledger")));

var app = builder.Build();

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();
public partial class Program { }