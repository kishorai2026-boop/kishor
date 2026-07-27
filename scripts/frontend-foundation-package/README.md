# NoviqRTG Frontend Foundation Package

Extract to:

```text
C:\NoviqRTG\scripts\frontend-foundation-package
```

Install:

```powershell
powershell -ExecutionPolicy Bypass -File `
  .\scripts\frontend-foundation-package\Create-FrontendFoundation.ps1 `
  -RepositoryRoot C:\NoviqRTG
```

Then:

```powershell
cd C:\NoviqRTG\frontend
corepack enable
pnpm install
pnpm lint
pnpm typecheck
pnpm test
pnpm build
```
