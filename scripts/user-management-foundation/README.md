# NoviqRTG User Management Foundation

Adds the read-only first user-management slice:

- paged user list
- search and inactive-user filtering
- get user by ID
- role names in responses
- `users.read` authorization
- service and endpoint registration

Run from `C:\NoviqRTG`:

```powershell
powershell -ExecutionPolicy Bypass -File `
  .\scripts\user-management-foundation\Create-UserManagementFoundation.ps1 `
  -RepositoryRoot C:\NoviqRTG

dotnet build .\backend\Noviq.Rtg.Server.slnx
```

Endpoints:

```text
GET /api/users?page=1&pageSize=50
GET /api/users/{userId}
```

Create/update, password reset, activation, and role assignment are intentionally
left for the next slice because those operations must match the existing domain
entity mutation methods exactly.
