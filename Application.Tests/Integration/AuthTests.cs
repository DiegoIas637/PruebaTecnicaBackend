using System.Net;
using System.Net.Http.Headers;

namespace Application.Tests.Integration;

public class AuthTests : IntegrationTest
{
    [Fact]
    public async Task Valid_credentials_return_a_bearer_token_with_role_route_and_expiry()
    {
        var response = await ApiHost.PostLoginAsync("recolector.r07", "Recolector.R07!");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await Api.Read(response);
        Assert.Equal("Bearer", body.GetProperty("tipo").GetString());
        Assert.Equal("RECOLECTOR", body.GetProperty("rol").GetString());
        Assert.Equal("R07", body.GetProperty("ruta").GetString());
        Assert.Equal("2026-11-19T21:40:00-05:00", body.GetProperty("expira_en").GetString());
        Assert.Equal(3, body.GetProperty("token").GetString()!.Split('.').Length);
    }

    [Theory]
    [InlineData("recolector.r07", "incorrecta")]
    [InlineData("no.existe", "Recolector.R07!")]
    public async Task Wrong_password_or_unknown_user_return_the_same_401(string username, string password)
    {
        var response = await ApiHost.PostLoginAsync(username, password);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("Usuario o contraseña incorrectos.", (await Api.Read(response)).GetProperty("mensaje").GetString());
    }

    [Fact]
    public async Task Missing_credentials_return_field_errors()
    {
        var response = await ApiHost.PostLoginAsync(null, "");
        var fields = (await Api.Read(response)).GetProperty("errores").EnumerateArray().Select(e => e.GetProperty("campo").GetString()).ToList();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("usuario", fields);
        Assert.Contains("contrasena", fields);
    }

    [Fact]
    public async Task Passwords_are_stored_as_bcrypt_hashes()
    {
        var hash = (string)(await TestDatabase.ScalarAsync("SELECT [PasswordHash] FROM [dbo].[Users] WHERE [Username] = 'recolector.r07'"))!;

        Assert.StartsWith("$2a$12$", hash);
        Assert.DoesNotContain("Recolector.R07!", hash);
    }

    [Fact]
    public async Task A_tampered_token_is_rejected()
    {
        var token = (await Api.Read(await ApiHost.PostLoginAsync("coordinador.r07", "Coordinador.R07!"))).GetProperty("token").GetString()!;
        var parts = token.Split('.');
        var forged = $"{parts[0]}.{parts[1]}.{new string('A', parts[2].Length)}";

        var http = ApiHost.Anonymous();
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", forged);
        Assert.Equal(HttpStatusCode.Unauthorized, (await http.GetAsync(CollectionsPath)).StatusCode);
    }

    [Fact]
    public async Task An_expired_token_is_rejected()
    {
        var token = (await Api.Read(await ApiHost.PostLoginAsync("recolector.r07", "Recolector.R07!"))).GetProperty("token").GetString()!;
        var http = ApiHost.Anonymous();
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        Assert.Equal(HttpStatusCode.OK, (await http.GetAsync(CollectionsPath)).StatusCode);

        ApiHost.Clock.Advance(TimeSpan.FromHours(12) + TimeSpan.FromMinutes(2));

        Assert.Equal(HttpStatusCode.Unauthorized, (await http.GetAsync(CollectionsPath)).StatusCode);
    }
}

public class LoginRateLimitTests : IntegrationTest
{
    protected override ApiFactory CreateFactory() => new() { Settings = { ["RateLimiting:LoginPermitsPerMinute"] = "2" } };

    [Fact]
    public async Task Too_many_login_attempts_return_429()
    {
        await ApiHost.PostLoginAsync("recolector.r07", "x");
        await ApiHost.PostLoginAsync("recolector.r07", "x");

        Assert.Equal(HttpStatusCode.TooManyRequests, (await ApiHost.PostLoginAsync("recolector.r07", "x")).StatusCode);
    }
}
