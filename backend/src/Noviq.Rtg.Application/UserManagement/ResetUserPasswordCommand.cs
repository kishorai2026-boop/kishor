namespace Noviq.Rtg.Application.UserManagement;

public sealed record ResetUserPasswordCommand(
    string Password,
    bool MustChangePassword = true);
