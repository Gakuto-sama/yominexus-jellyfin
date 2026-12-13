using System.Reflection;
using System.Runtime.Loader;
using System.Text.Json;
using System.Text.RegularExpressions;
using MediaBrowser.Common.Configuration;
using MediaBrowser.Common.Plugins;
using MediaBrowser.Controller;
using MediaBrowser.Controller.Plugins;
using MediaBrowser.Model.Plugins;
using MediaBrowser.Model.Serialization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace YomiNexusConnector;

public sealed class Configuration : BasePluginConfiguration
{
    public bool Enabled { get; set; } = false;
    public string ServerUrl { get; set; } = string.Empty;
    public string AdministrationUrl { get; set; } = string.Empty;
}

public sealed class Plugin : BasePlugin<Configuration>, IHasWebPages
{
    public Plugin(IApplicationPaths paths, IXmlSerializer serializer) : base(paths, serializer) {
        // Jellyfin keeps settings by assembly name, while catalog upgrades match by GUID.
        var previous = Path.Combine(paths.PluginConfigurationsPath, "MangaManagerConnector.xml");
        if (!File.Exists(ConfigurationFilePath) && File.Exists(previous))
            File.Copy(previous, ConfigurationFilePath, overwrite: false);
        Instance = this;
    }
    public static Plugin? Instance { get; private set; }
    public static bool Active => Instance?.Configuration.Enabled == true && ConnectorController.ValidServer(Instance.Configuration.ServerUrl);
    internal static readonly Guid PluginId = new("948e05fb-afca-42dc-82a0-6404a0dce0be");
    public override Guid Id => PluginId;
    public override string Name => "YomiNexus Connector";
    public IEnumerable<PluginPageInfo> GetPages() => [new PluginPageInfo {
        Name = "YomiNexusConnector", EmbeddedResourcePath = "YomiNexusConnector.config.html" }];
}

public sealed class ServiceRegistrator : IPluginServiceRegistrator
{
    public void RegisterServices(IServiceCollection services, IServerApplicationHost applicationHost)
        => services.AddHostedService<Registration>();
}

public sealed class Registration(ILogger<Registration> logger) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken)
    {
        const string interfaceName = "Jellyfin.Plugin.FileTransformation.PluginInterface";
        MethodInfo? register = AssemblyLoadContext.All.SelectMany(context => context.Assemblies)
            .Select(assembly => assembly.GetType(interfaceName))
            .FirstOrDefault(type => type is not null)
            ?.GetMethod("RegisterTransformation", BindingFlags.Public | BindingFlags.Static);

        if (register is null)
        {
            logger.LogWarning("YomiNexus Connector requires a compatible File Transformation plugin.");
            return Task.CompletedTask;
        }

        try
        {
            void Register(Guid id, string pattern, string method)
            {
                string payload = JsonSerializer.Serialize(new
                {
                    id,
                    fileNamePattern = pattern,
                    callbackAssembly = typeof(WebPatch).Assembly.FullName,
                    callbackClass = typeof(WebPatch).FullName,
                    callbackMethod = method
                });
                Type parameter = register.GetParameters().Single().ParameterType;
                object argument = parameter == typeof(string) ? payload
                    : parameter == typeof(JsonElement) ? JsonSerializer.Deserialize<JsonElement>(payload)
                    : parameter.GetMethod("Parse", [typeof(string)])?.Invoke(null, [payload])
                        ?? throw new InvalidOperationException("Unsupported File Transformation registration API.");
                register.Invoke(null, [argument]);
            }

            Register(Plugin.PluginId, "index.html", nameof(WebPatch.Transform));
            Register(new Guid("8301f0f1-3f61-4a7a-b68a-842806a98022"), @"\.chunk\.js$", nameof(WebPatch.TransformComics));
        }
        catch (Exception error)
        {
            logger.LogWarning(error, "YomiNexus Connector could not register its web transformation.");
        }

        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}

public sealed class PatchRequest
{
    public string Contents { get; set; } = string.Empty;
}

public static class WebPatch
{
    private const string Marker = "yominexus-connector";
    private static readonly Regex ArchiveLoad = new(
        @"async\s+load\(\)\s*\{\s*(?:const|let|var)\s+[$\w]+\s*=\s*await\s+fetch\(this\.url\)",
        RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(250));

    public static string TransformComics(PatchRequest request)
    {
        string script = request.Contents;
        if (!Plugin.Active) return script;
        if (!script.Contains(".extractFiles()", StringComparison.Ordinal)
            || !script.Contains("swiper-slide-img", StringComparison.Ordinal)
            || script.Contains("__yomiNexusComicPages", StringComparison.Ordinal))
        {
            return script;
        }

        MatchCollection matches = ArchiveLoad.Matches(script);
        if (matches.Count != 1)
        {
            return script;
        }

        Match match = matches[0];
        return script.Insert(match.Index + match.Value.IndexOf('{') + 1,
            "if(globalThis.__yomiNexusComicPages){const pages=await globalThis.__yomiNexusComicPages(this.url);if(pages){this.urls=pages;return;}}");
    }

    public static string Transform(PatchRequest request)
    {
        string html = request.Contents;
        if (!Plugin.Active) return html;
        int end = html.LastIndexOf("</body>", StringComparison.OrdinalIgnoreCase);
        if (end < 0 || html.Contains(Marker, StringComparison.Ordinal))
        {
            return html;
        }

        return html.Insert(end, $"<script id=\"{Marker}\" src=\"../YomiNexus/loader.js\" defer></script>");
    }
}
