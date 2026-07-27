# NoviqRTG Frontend Authentication

Extract under `C:\NoviqRTG\scripts\frontend-authentication-package`.

```powershell
cd C:\NoviqRTG
powershell -ExecutionPolicy Bypass -File `
  .\scripts\frontend-authentication-package\Install-FrontendAuthentication.ps1 `
  -RepositoryRoot C:\NoviqRTG

cd .\frontend
pnpm lint
pnpm typecheck
pnpm test
pnpm build
```
