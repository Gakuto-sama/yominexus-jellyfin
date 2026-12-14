using System.Net;
using System.Security.Claims;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using YomiNexusConnector;

internal static class RouteChecks
{
    internal static async Task Run()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Logging.ClearProviders();
        builder.Services.AddControllers().AddApplicationPart(typeof(ConnectorController).Assembly);
        builder.Services.AddAuthentication("test").AddScheme<AuthenticationSchemeOptions, TestAuth>("test", _ => {});
        builder.Services.AddAuthorization(options => options.AddPolicy("RequiresElevation",
            policy => policy.RequireRole("Admin")));
        await using var app = builder.Build();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapControllers();
        // An invalid destination keeps the authenticated control case entirely local.
        Plugin.Instance.Configuration.ServerUrl = "invalid";
        await app.StartAsync();
        using var client = new HttpClient(new HttpClientHandler { UseProxy = false, AllowAutoRedirect = false })
            { BaseAddress = new Uri(app.Urls.Single() + "/YomiNexus/") };
        foreach (var operation in new[] { "list", "search", "create" })
        {
            foreach (var signedIn in new[] { false, true })
            {
                using var request = new HttpRequestMessage(HttpMethod.Post, "requests/" + operation);
                request.Content = new StringContent("{}", Encoding.UTF8, "application/json");
                request.Headers.Add("X-Emby-Token", "dummy-not-a-jellyfin-session");
                if (signedIn) request.Headers.Add("X-Test-User", "member");
                using var response = await client.SendAsync(request);
                var expected = signedIn ? HttpStatusCode.ServiceUnavailable : HttpStatusCode.Unauthorized;
                if (response.StatusCode != expected) throw new Exception($"{operation} expected {expected}, got {response.StatusCode}");
            }
        }
        client.DefaultRequestHeaders.Add("X-Test-User", "member");
        using var status = await client.GetAsync("status");
        if (status.StatusCode != HttpStatusCode.Forbidden) throw new Exception("Status must require elevation");
        await app.StopAsync();
    }

    private sealed class TestAuth(IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger, UrlEncoder encoder) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            if (Request.Headers["X-Test-User"] != "member")
                return Task.FromResult(AuthenticateResult.NoResult());
            var identity = new ClaimsIdentity(new[] { new Claim(ClaimTypes.Name, "member") }, Scheme.Name);
            return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name)));
        }
    }
}
