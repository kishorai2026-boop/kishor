using Microsoft.Extensions.DependencyInjection;
using Noviq.Rtg.Application.UserManagement;

namespace Noviq.Rtg.Infrastructure.UserManagement;

public static class UserManagementExtensions
{
    public static IServiceCollection AddUserManagement(
        this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddScoped<
            IUserManagementService,
            UserManagementService>();

        services.AddScoped<
            IUserManagementWriter,
            UserManagementWriter>();

        return services;
    }
}
