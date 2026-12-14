using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace YomiNexusConnector;

[ApiController]
[Route("YomiNexus")]
public sealed class ConnectorController : ControllerBase
{
    private static readonly HttpClient Client = new(new HttpClientHandler {
        AllowAutoRedirect = false, UseCookies = false }) { Timeout = TimeSpan.FromSeconds(65),
        MaxResponseContentBufferSize = 20 * 1024 * 1024 };
    private sealed record BridgeCopy(Uri Target, EntityTagHeaderValue? UpstreamTag,
        string Source, string Prefix, string Script, string BrowserTag);
    private static volatile BridgeCopy? _bridgeCopy;

    internal static bool ValidServer(string value) => Uri.TryCreate(value, UriKind.Absolute, out var uri)
        && (uri.Scheme == "http" || uri.Scheme == "https") && string.IsNullOrEmpty(uri.UserInfo)
        && !string.IsNullOrWhiteSpace(uri.Host) && !value.Any(char.IsWhiteSpace)
        && string.IsNullOrEmpty(uri.Query) && string.IsNullOrEmpty(uri.Fragment);

    internal static Uri Target(string server, string path)
    {
        if (!ValidServer(server))
            throw new InvalidOperationException("Invalid container URL.");
        return new Uri(server.TrimEnd('/') + "/" + path);
    }

    private static Uri Target(string path) => Target(Plugin.Instance!.Configuration.ServerUrl, path);

    private void NoCache() { Response.Headers.CacheControl = "no-store"; Response.Headers["X-Content-Type-Options"] = "nosniff"; }

    [AllowAnonymous]
    [HttpGet("loader.js")]
    public IActionResult Loader()
    {
        NoCache();
        if (!Plugin.Active) return NoContent();
        using var resource = typeof(Plugin).Assembly.GetManifestResourceStream("YomiNexusConnector.loader.js")!;
        using var reader = new StreamReader(resource);
        return Content(reader.ReadToEnd(), "text/javascript", Encoding.UTF8);
    }

    [AllowAnonymous]
    [HttpGet("bridge.js")]
    public async Task<IActionResult> Bridge(CancellationToken cancellationToken)
    {
        NoCache();
        if (!Plugin.Active) return NoContent();
        try
        {
            Uri target = Target("bridge.js");
            BridgeCopy? previous = _bridgeCopy;
            using var upstream = new HttpRequestMessage(HttpMethod.Get, target);
            if (previous?.Target == target && previous.UpstreamTag is { } validator)
                upstream.Headers.IfNoneMatch.Add(validator);
            using var response = await Client.SendAsync(upstream, cancellationToken);
            string prefix = Request.PathBase + "/YomiNexus/requests/";
            BridgeCopy copy;
            if (response.StatusCode == HttpStatusCode.NotModified && upstream.Headers.IfNoneMatch.Count != 0 && previous is not null)
            {
                copy = previous.Prefix == prefix ? previous :
                    PrepareBridge(target, previous.UpstreamTag, previous.Source, prefix);
            }
            else
            {
                if (!response.IsSuccessStatusCode) return StatusCode(503);
                string source = await response.Content.ReadAsStringAsync(cancellationToken);
                copy = PrepareBridge(target, response.Headers.ETag, source, prefix);
            }
            _bridgeCopy = copy;
            Response.Headers.CacheControl = "private, no-cache";
            Response.Headers.ETag = "W/" + copy.BrowserTag;
            if (Request.GetTypedHeaders().IfNoneMatch.Any(tag =>
                tag.Tag.ToString() is "*" || tag.Tag.ToString() == copy.BrowserTag))
                return StatusCode(304);
            return Content(copy.Script, "text/javascript", Encoding.UTF8);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidOperationException)
        {
            // Empty failed script: Jellyfin's native UI remains available. No retry loop.
            return StatusCode(503, "YomiNexus is unavailable.");
        }
    }

    private static BridgeCopy PrepareBridge(Uri target, EntityTagHeaderValue? upstreamTag, string source, string prefix)
    {
        string script = source.Replace("/yominexus/requests/", prefix, StringComparison.Ordinal);
        string hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(script)));
        return new(target, upstreamTag, source, prefix, script, $"\"{hash}\"");
    }

    [Authorize(Policy = "RequiresElevation")]
    [HttpGet("status")]
    public async Task<IActionResult> Status(CancellationToken cancellationToken)
    {
        NoCache();
        if (!ValidServer(Plugin.Instance!.Configuration.ServerUrl))
            return BadRequest(new { code = "invalid_url", error = "Enter an HTTP or HTTPS URL without credentials, query parameters or fragments." });
        try
        {
            using var response = await Client.GetAsync(Target("health"), cancellationToken);
            if (!response.IsSuccessStatusCode) return StatusCode(503, new { code = "upstream_error", error = "The container did not respond using the expected protocol." });
            using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
            if (!document.RootElement.TryGetProperty("service", out var service) || service.GetString() != "yominexus"
                || !document.RootElement.TryGetProperty("protocol", out var protocol) || protocol.GetInt32() != 1)
                return StatusCode(503, new { code = "incompatible", error = "Incompatible service or protocol." });
            return Ok(new { connected = true, enabled = Plugin.Active,
                dependency = AppDomain.CurrentDomain.GetAssemblies().Any(a => a.GetType("Jellyfin.Plugin.FileTransformation.PluginInterface") != null),
                protocol = 1, version = typeof(Plugin).Assembly.GetName().Version?.ToString() });
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException or InvalidOperationException)
        { return StatusCode(503, new { code = "connection_failed", error = "Connection failed. Check the internal URL and container network." }); }
    }

    [Authorize]
    [HttpPost("requests/{operation}")]
    [RequestSizeLimit(16384)]
    public async Task<IActionResult> Requests(string operation, CancellationToken cancellationToken)
    {
        NoCache();
        if (!Plugin.Active || operation is not ("search" or "create" or "list")) return NotFound();
        if (Request.ContentType?.Split(';')[0].Trim() != "application/json") return BadRequest();
        if (Request.ContentLength is <= 0 or > 16384) return BadRequest();
        string token = Request.Headers["X-Emby-Token"].ToString();
        string authorization = Request.Headers.Authorization.ToString();
        var authToken = Regex.Match(authorization, "Token=\"([a-zA-Z0-9._~-]{16,512})\"").Groups[1].Value;
        if (!string.IsNullOrEmpty(authToken))
        {
            if (!string.IsNullOrEmpty(token) && token != authToken) return BadRequest();
            token = authToken;
        }
        if (string.IsNullOrEmpty(token) && string.IsNullOrEmpty(authorization)) return Unauthorized();
        try
        {
            using var upstream = new HttpRequestMessage(HttpMethod.Post, Target("yominexus/requests/" + operation));
            using var memory = new MemoryStream();
            var buffer = new byte[4096];
            int count;
            while ((count = await Request.Body.ReadAsync(buffer, cancellationToken)) > 0)
            {
                if (memory.Length + count > 16384) return BadRequest();
                memory.Write(buffer, 0, count);
            }
            if (memory.Length == 0) return BadRequest();
            upstream.Content = new ByteArrayContent(memory.ToArray());
            upstream.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
            if (!string.IsNullOrEmpty(token)) upstream.Headers.TryAddWithoutValidation("X-Emby-Token", token);
            if (!string.IsNullOrEmpty(authorization)) upstream.Headers.TryAddWithoutValidation("Authorization", authorization);
            using var response = await Client.SendAsync(upstream, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            foreach (var key in new[] { "X-YomiNexus-Pages" })
                if (response.Headers.TryGetValues(key, out var values)) Response.Headers[key] = string.Join(",", values);
            Response.StatusCode = (int)response.StatusCode;
            Response.ContentType = response.Content.Headers.ContentType?.ToString() ?? "application/json";
            await response.Content.CopyToAsync(Response.Body, cancellationToken);
            return new EmptyResult();
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or IOException or InvalidOperationException)
        {
            if (Response.HasStarted) { HttpContext.Abort(); return new EmptyResult(); }
            return StatusCode(503, new { error = "YomiNexus is unavailable. Try again when the service is back online." });
        }
    }
}
