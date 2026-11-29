using PruebaTecnicaBackend.Application.Configuration;
using PruebaTecnicaBackend.Application.Ports.Inbound;
using PruebaTecnicaBackend.Application.UseCases;

namespace PruebaTecnicaBackend.Application;

public static class ApplicationRegistration
{
    public static IServiceCollection AddApplication(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<BusinessRulesOptions>(configuration.GetSection(BusinessRulesOptions.Section));
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<IRegisterCollection, RegisterCollection>();
        services.AddScoped<IListCollections, ListCollections>();
        return services;
    }
}
