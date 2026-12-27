# Ledger API

A money transfer API built with ASP.NET Core 9, Entity Framework Core and SQL Server.

## What it does
- Records every deposit and transfer as two ledger entries that add up to zero
- Uses row locks (UPDLOCK, ROWLOCK) so simultaneous transfers can't overspend
- Locks accounts in ID order to avoid deadlocks between opposite transfers
- Uses an Idempotency-Key header so a retried transfer doesn't pay twice

## Endpoints
- POST /api/accounts
- GET /api/accounts/{id}
- POST /api/deposits
- POST /api/transfers (needs an Idempotency-Key header)

## Run it
1. Install the .NET 9 SDK and SQL Server LocalDB.
2. In Visual Studio's Package Manager Console, run `Update-Database -Project LedgerApi`.
3. Start the app.

## Tests
Run them from Test Explorer. They check repeated requests and 20 simultaneous transfers.

## Limitations
This is a learning project. It has no authentication, and deposits are not idempotent yet.