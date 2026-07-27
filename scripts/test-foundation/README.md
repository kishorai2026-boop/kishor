# Noviq RTG Test Foundation Package

This package creates:

- `Noviq.Rtg.Domain.Tests`
- `Noviq.Rtg.Api.IntegrationTests`
- SQL Server-isolated API tests
- authentication and authorization tests
- correlation and audit endpoint tests
- coverage defaults
- solution registration

## Install

Extract under:

```text
C:\NoviqRTG\scripts\test-foundation
```

Then run:

```powershell
powershell -ExecutionPolicy Bypass -File `
  .\scripts\test-foundation\Create-TestFoundation.ps1 `
  -RepositoryRoot C:\NoviqRTG
```
