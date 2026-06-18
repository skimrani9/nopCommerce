using CoverageSessionManager.Core.Configuration;
using CoverageSessionManager.Infrastructure.Configuration;
using CoverageSessionManager.Infrastructure.Sessions;
using CoverageSessionManager.Contracts;

var builder = WebApplication.CreateBuilder(args);

var toolsDirectory = ResolveToolsDirectory();
var config = CoverageConfigLoader.Load(Path.Combine(toolsDirectory, "config", "coverage-services.json"));
var repoRoot = CoverageConfigLoader.ResolveRepoRoot(config, toolsDirectory);

var sessionOrchestrator = new CoverageSessionOrchestrator(config, toolsDirectory);
var tcWindowOrchestrator = new TcWindowOrchestrator(config, sessionOrchestrator.StateStore, repoRoot);

builder.Services.AddSingleton(config);
builder.Services.AddSingleton<ICoverageSessionClient>(sessionOrchestrator);
builder.Services.AddSingleton(sessionOrchestrator);
builder.Services.AddSingleton<ITcWindowClient>(tcWindowOrchestrator);
builder.Services.AddControllers();
builder.WebHost.UseUrls(config.HostUrl);

var app = builder.Build();
app.MapControllers();
app.MapGet("/health", () => Results.Ok(new { status = "healthy" }));
app.Run();

static string ResolveToolsDirectory()
{
    var candidates = new List<string> { Directory.GetCurrentDirectory(), AppContext.BaseDirectory };
    var dir = AppContext.BaseDirectory;
    for (var i = 0; i < 8; i++)
    {
        dir = Path.GetFullPath(Path.Combine(dir, ".."));
        candidates.Add(dir);
    }

    foreach (var candidate in candidates.Distinct())
    {
        if (File.Exists(Path.Combine(candidate, "config", "coverage-services.json")))
            return candidate;
    }

    throw new FileNotFoundException("Unable to locate tools/CoverageSessionManager directory.");
}
