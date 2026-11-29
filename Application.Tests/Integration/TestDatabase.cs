using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;

namespace Application.Tests.Integration;

public static partial class TestDatabase
{
    private const string Server = @"(localdb)\MSSQLLocalDB";
    private const string ScriptDatabaseName = "MilkCollectionDb";
    private const string NamePrefix = "MilkCollectionTests_";
    private static readonly Lazy<Task> Initialization = new(CreateAsync);

    public static string Name { get; } = $"{NamePrefix}{Guid.NewGuid():N}";

    public static string ConnectionString =>
        $"Server={Server};Database={Name};Trusted_Connection=True;TrustServerCertificate=True";

    private static string MasterConnectionString =>
        $"Server={Server};Database=master;Trusted_Connection=True;TrustServerCertificate=True";

    public static Task EnsureCreatedAsync() => Initialization.Value;

    public static async Task<string> CloneDemoTripAsync()
    {
        await EnsureCreatedAsync();
        var tripId = $"V-T-{Guid.NewGuid():N}"[..20];
        await ExecuteAsync($"""
            INSERT INTO [dbo].[Trips] ([Id], [Route], [Plate], [MilkType], [CapacityLiters], [PayloadGrams], [LoadedLiters], [LoadedGrams])
            SELECT '{tripId}', [Route], [Plate], [MilkType], [CapacityLiters], [PayloadGrams], [LoadedLiters], [LoadedGrams]
            FROM [dbo].[Trips] WHERE [Id] = 'V-R07-1119';

            INSERT INTO [dbo].[Collections] (
                [Id], [TripId], [Tank], [Farm], [MaskedFarmerId], [Status], [Reason], [HeightCm], [TemperatureC], [Antibiotic],
                [Liters], [Grams], [ValueCop], [MeasurementEnd], [RecordedAt], [ReceivedAt])
            SELECT NEWID(), '{tripId}', [Tank], [Farm], [MaskedFarmerId], [Status], [Reason], [HeightCm], [TemperatureC], [Antibiotic],
                   [Liters], [Grams], [ValueCop], [MeasurementEnd], [RecordedAt], [ReceivedAt]
            FROM [dbo].[Collections] WHERE [TripId] = 'V-R07-1119';
            """);
        return tripId;
    }

    public static async Task ExecuteAsync(string sql)
    {
        await using var connection = new SqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    public static async Task<object?> ScalarAsync(string sql)
    {
        await using var connection = new SqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(sql, connection);
        return await command.ExecuteScalarAsync();
    }

    private static async Task CreateAsync()
    {
        await using (var master = new SqlConnection(MasterConnectionString))
        {
            await master.OpenAsync();
            await DropStaleDatabasesAsync(master);
            await using var create = new SqlCommand(
                $"CREATE DATABASE [{Name}]; ALTER DATABASE [{Name}] SET READ_COMMITTED_SNAPSHOT ON;", master);
            await create.ExecuteNonQueryAsync();
        }

        AppDomain.CurrentDomain.ProcessExit += (_, _) => Drop();

        await using var connection = new SqlConnection(ConnectionString);
        await connection.OpenAsync();
        var scripts = Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "scripts"), "*.sql")
            .Where(f => !Path.GetFileName(f).StartsWith("01_", StringComparison.Ordinal))
            .Order(StringComparer.Ordinal);
        foreach (var script in scripts)
        {
            var sql = (await File.ReadAllTextAsync(script)).Replace($"[{ScriptDatabaseName}]", $"[{Name}]");
            foreach (var batch in BatchSeparator().Split(sql).Where(b => !string.IsNullOrWhiteSpace(b)))
            {
                await using var command = new SqlCommand(batch, connection);
                await command.ExecuteNonQueryAsync();
            }
        }
    }

    private static async Task DropStaleDatabasesAsync(SqlConnection master)
    {
        var stale = new List<string>();
        await using (var list = new SqlCommand($"SELECT name FROM sys.databases WHERE name LIKE '{NamePrefix}%'", master))
        await using (var reader = await list.ExecuteReaderAsync())
            while (await reader.ReadAsync())
                stale.Add(reader.GetString(0));

        foreach (var name in stale)
        {
            try
            {
                await using var drop = new SqlCommand(
                    $"ALTER DATABASE [{name}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{name}];", master);
                await drop.ExecuteNonQueryAsync();
            }
            catch (SqlException)
            {
            }
        }
    }

    private static void Drop()
    {
        try
        {
            SqlConnection.ClearAllPools();
            using var master = new SqlConnection(MasterConnectionString);
            master.Open();
            using var drop = new SqlCommand(
                $"ALTER DATABASE [{Name}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{Name}];", master);
            drop.ExecuteNonQuery();
        }
        catch (SqlException)
        {
        }
    }

    [GeneratedRegex(@"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase)]
    private static partial Regex BatchSeparator();
}
