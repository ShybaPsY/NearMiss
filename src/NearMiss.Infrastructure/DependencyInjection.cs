using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NearMiss.Application.Incidents;
using NearMiss.Application.Users;
using NearMiss.Infrastructure.Identity;
using NearMiss.Infrastructure.Incidents;
using NearMiss.Infrastructure.Persistence;
using NearMiss.Infrastructure.Tenancy;

namespace NearMiss.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString)
    {
        services.AddHttpContextAccessor();
        services.AddScoped<WorkspaceScope>();
        services.AddDbContext<NearMissDbContext>(options => options.UseNpgsql(connectionString));
        services.AddScoped<IIncidentRepository, IncidentRepository>();
        services.AddScoped<IIncidentQueries, IncidentQueries>();
        services.AddScoped<IUserDirectory, UserDirectory>();
        return services;
    }
}
