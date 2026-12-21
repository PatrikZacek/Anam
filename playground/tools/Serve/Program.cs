using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.FileProviders;

// Usage: dotnet run --project tools/Serve -- [SITE_DIR] [PORT]
// Defaults: artifacts/site and 5310. Open http://localhost:5310/Anam/
string site = Path.GetFullPath(args.Length > 0 ? args[0] : Path.Combine(AppContext.BaseDirectory, "../../../../../artifacts/site"));
int port = args.Length > 1 ? int.Parse(args[1]) : 5310;
if (!File.Exists(Path.Combine(site, "index.html")))
{
    Console.Error.WriteLine($"No index.html in {site}. Run build.ps1 first.");
    return 1;
}

var builder = WebApplication.CreateSlimBuilder();
builder.WebHost.UseUrls($"http://localhost:{port}");
var app = builder.Build();

var types = new FileExtensionContentTypeProvider();
types.Mappings[".wasm"] = "application/wasm";
types.Mappings[".dat"] = "application/octet-stream";
types.Mappings[".jsonl"] = "application/x-ndjson";
var files = new PhysicalFileProvider(site);

app.MapGet("/", () => Results.Redirect("/Anam/"));
app.UseDefaultFiles(new DefaultFilesOptions { FileProvider = files, RequestPath = "/Anam" });
// Plain files only, like GitHub Pages: no precompressed .br/.gz negotiation.
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = files, RequestPath = "/Anam", ContentTypeProvider = types,
    OnPrepareResponse = c => c.Context.Response.Headers.CacheControl = "no-cache"
});

Console.WriteLine($"Serving {site} at http://localhost:{port}/Anam/");
app.Run();
return 0;
