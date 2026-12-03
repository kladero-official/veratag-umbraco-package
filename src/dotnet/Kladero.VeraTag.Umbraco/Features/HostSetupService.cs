using Kladero.VeraTag.Umbraco.Settings;

namespace Kladero.VeraTag.Umbraco.Features;

public sealed class HostSetupService(RenderScriptCache cache, ConnectionState state)
{
    public HostSetupResponse Read()
    {
        bool writable;
        string? temporary = null;
        try
        {
            Directory.CreateDirectory(cache.Root);
            temporary = Path.Combine(cache.Root, Guid.NewGuid().ToString("N") + ".probe");
            File.WriteAllText(temporary, "vera[tag]");
            File.Delete(temporary);
            writable = true;
        }
        catch (IOException) { writable = false; }
        catch (UnauthorizedAccessException) { writable = false; }
        var lastRun = state.ReadText("last-job-tick");
        var running = lastRun.Length > 0 && DateTimeOffset.TryParse(lastRun, out var time) && time > DateTimeOffset.UtcNow.AddMinutes(-3);
        // Only conditions the package observes itself are listed. Persistent storage and header forwarding cannot be
        // detected from inside the application; the installation documentation covers them.
        var checks = new HostSetupEntry[] {
            new("renderer_cache_writable", "Renderer cache directory writable", writable ? "ok" : "action_required", writable ? "The private cache directory is writable." : "Grant the application write access to its private renderer cache."),
            new("background_host_running", "Continuous background hosting", running ? "ok" : "warning", running ? "A native background job recently ran." : "Keep the Umbraco host continuously running; a scheduler invocation has not yet been observed.")
        };
        return new HostSetupResponse("Extension setup", checks, "Recheck environment", checks.Any(c => c.State == "action_required"));
    }
}
