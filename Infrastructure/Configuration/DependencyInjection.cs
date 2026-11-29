using Application.Interfaces;
using Domain.Interfaces;
using Infrastructure.Context;
using Infrastructure.Interfaces;
using Infrastructure.Repositories;
using Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Infrastructure.Configuration;

public static class DependencyInjection
{
    public const string ConnectionStringName = "Default";

    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<JwtOptions>().Bind(configuration.GetSection(JwtOptions.Section)).ValidateDataAnnotations().ValidateOnStart();
        services.AddOptions<CacheOptions>().Bind(configuration.GetSection(CacheOptions.Section)).ValidateDataAnnotations().ValidateOnStart();
        services.AddOptions<PasswordHashingOptions>().Bind(configuration.GetSection(PasswordHashingOptions.Section)).ValidateDataAnnotations().ValidateOnStart();

        services.AddDbContext<AppDbContext>((sp, o) =>
        {
            var connectionString = sp.GetRequiredService<IConfiguration>().GetConnectionString(ConnectionStringName)
                                   ?? throw new InvalidOperationException($"Connection string '{ConnectionStringName}' is not configured.");
            o.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure(maxRetryCount: 3));
        });

        services.AddMemoryCache();
        services.AddOptions<MemoryCacheOptions>()
            .Configure<IOptions<CacheOptions>>((memory, cache) => memory.SizeLimit = cache.Value.MaxEntries);

        services.AddSingleton<ITripCacheInvalidator, TripCacheInvalidator>();
        services.AddScoped<TripRepository>();
        services.AddScoped<ITripRepository>(sp =>
        {
            var repository = sp.GetRequiredService<TripRepository>();
            var options = sp.GetRequiredService<IOptions<CacheOptions>>();
            return options.Value.Enabled
                ? new CachedTripRepository(repository, sp.GetRequiredService<IMemoryCache>(), sp.GetRequiredService<ITripCacheInvalidator>(), options)
                : repository;
        });
        services.AddScoped<ICatalogRepository, CatalogRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddSingleton<IPasswordHasher, BCryptPasswordHasher>();
        services.AddSingleton<ITokenService, JwtTokenService>();
        return services;
    }
}
