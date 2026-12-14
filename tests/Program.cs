using YomiNexusConnector;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Text;

await RouteChecks.Run();

foreach (var invalid in new[]{"http://user:pass@127.0.0.1:1", "http://127.0.0.1:1?secret=x", "http://127.0.0.1:1#fragment", "file:///tmp/a", "not-a-url", " http://localhost"}) {
    Plugin.Instance.Configuration.ServerUrl=invalid;
    var context=new DefaultHttpContext();
    context.Request.ContentType="application/json";
    context.Request.Body=new MemoryStream(Encoding.UTF8.GetBytes("{}"));
    context.Request.ContentLength=2;
    context.Request.Headers["X-Emby-Token"]="fake-token-for-test-12345";
    var controller=new ConnectorController {ControllerContext=new ControllerContext{HttpContext=context}};
    if (await controller.Bridge(default) is not ObjectResult {StatusCode:503}) throw new Exception("Bridge accepted invalid URL");
    if (await controller.Requests("list",default) is not ObjectResult {StatusCode:503}) throw new Exception("Requests accepted invalid URL");
    if (await controller.Status(default) is not BadRequestObjectResult problem ||
        System.Text.Json.JsonSerializer.SerializeToElement(problem.Value).GetProperty("code").GetString() != "invalid_url") throw new Exception("Status accepted invalid URL");
}
foreach(var valid in new[]{"http://localhost:8080", "https://example.test/prefix/", "http://[::1]:8080"}) {
    var target=ConnectorController.Target(valid,"yominexus/requests/list");
    if (!target.AbsoluteUri.StartsWith(valid.TrimEnd('/')+"/",StringComparison.Ordinal)) throw new Exception("Base path lost");
}
Console.WriteLine("All route validation and base path checks passed.");

namespace YomiNexusConnector {
    public sealed class StubConfiguration {public string ServerUrl {get;set;}="";}
    public sealed class Plugin {
        public static Plugin Instance {get;}=new();
        public static bool Active=>true;
        public StubConfiguration Configuration {get;}=new();
    }
}
