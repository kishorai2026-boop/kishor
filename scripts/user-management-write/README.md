# User Management Write Slice

Adds create/update, activation, unlock, password reset, and role assignment/removal.

The implementation follows the uploaded domain methods:

- `UpdateProfile`
- `SetPasswordHash`
- `Activate` / `Deactivate`
- `Unlock`
- `AssignRole` / `RemoveRole`

All write endpoints require `users.manage`.
