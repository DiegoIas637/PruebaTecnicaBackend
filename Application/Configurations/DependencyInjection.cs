using Application.Interfaces;
using Application.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Application.Configurations;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<BusinessRulesOptions>(configuration.GetSection(BusinessRulesOptions.Section));
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<ICollectionService, CollectionService>();
        services.AddScoped<IAuthService, AuthService>();
        return services;
    }
}
