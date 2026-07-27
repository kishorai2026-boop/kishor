# Noviq RTG Test Foundation

## Database strategy

- Domain tests do not use a database.
- API integration tests use a unique Microsoft SQL Server LocalDB database.
- The production `NoviqRtg` database is never used.
- Each `TestWebApplicationFactory` creates and deletes its own database.

## Requirements

- Windows with SQL Server LocalDB, SQL Server Express, or SQL Server Developer.
- To use a different SQL Server instance, set:

```powershell
$env:NOVIQ_TEST_SQLSERVER="Server=localhost;User ID=sa;Password=<password>;TrustServerCertificate=True"
```

The factory appends a unique database name automatically.

## Run

```powershell
dotnet test .\backend\Noviq.Rtg.Server.slnx
```

## Coverage

```powershell
dotnet test .\backend\Noviq.Rtg.Server.slnx `
  --collect:"XPlat Code Coverage"
```
