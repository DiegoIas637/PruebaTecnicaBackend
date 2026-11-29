using Microsoft.AspNetCore.Authentication;

namespace PruebaTecnicaBackend.Adapters.Inbound.Http.Security;

public static class SecurityRegistration
{
    public static IServiceCollection AddSimulatedSession(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<SessionOptions>(configuration.GetSection(SessionOptions.Section));
        services.AddAuthentication(SimulatedSessionHandler.SchemeName)
            .AddScheme<AuthenticationSchemeOptions, SimulatedSessionHandler>(SimulatedSessionHandler.SchemeName, null);
        services.AddAuthorization();
        return services;
    }
}
