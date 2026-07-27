using Microsoft.Extensions.DependencyInjection;
using Noviq.Rtg.Application.RoleManagement;

namespace Noviq.Rtg.Infrastructure.RoleManagement;

public static class RoleManagementExtensions
{
    public static IServiceCollection AddRoleManagement(
        this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddScoped<
            IRoleManagementService,
            RoleManagementService>();

        services.AddScoped<
            IRoleManagementWriter,
            RoleManagementWriter>();

        return services;
    }
}
