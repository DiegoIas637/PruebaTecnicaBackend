using PruebaTecnicaBackend.Adapters.Inbound.Http;
using PruebaTecnicaBackend.Adapters.Inbound.Http.Documentation;
using PruebaTecnicaBackend.Adapters.Inbound.Http.Security;
using PruebaTecnicaBackend.Adapters.Outbound.Cache;
using PruebaTecnicaBackend.Adapters.Outbound.Catalog;
using PruebaTecnicaBackend.Adapters.Outbound.Persistence;
using PruebaTecnicaBackend.Application;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddApplication(builder.Configuration)
    .AddJsonCatalog(builder.Configuration)
    .AddSqlitePersistence(builder.Configuration)
    .AddInMemoryCache(builder.Configuration)
    .AddHttpAdapter()
    .AddSimulatedSession(builder.Configuration)
    .AddApiDocumentation();

var app = builder.Build();

await app.PrepareDatabaseAsync();

app.UseSecurityHeaders();

if (app.Environment.IsDevelopment())
    app.UseApiDocumentation();

app.UseDefaultFiles();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();

public partial class Program;
