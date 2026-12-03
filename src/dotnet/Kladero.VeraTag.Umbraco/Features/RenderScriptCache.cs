using System.Security.Cryptography;
using Kladero.VeraTag.Umbraco.Backend;
using Kladero.VeraTag.Umbraco.Contracts;
using Kladero.VeraTag.Umbraco.Decoding;
using Kladero.VeraTag.Umbraco.Errors;
using Kladero.VeraTag.Umbraco.Settings;
using Kladero.VeraTag.Umbraco.Storage;
using Microsoft.AspNetCore.Hosting;
using J = Kladero.VeraTag.Umbraco.Contracts.VeraTagJsonValue;

namespace Kladero.VeraTag.Umbraco.Features;

public sealed class RenderScriptCache(IWebHostEnvironment environment, BackendGateway backend, VeraTagEndpoints endpoints, ConnectionState state, VeraTagRepositories snapshots)
{
    public string Root => Path.Combine(environment.ContentRootPath, "App_Data", "veratag", "render-scripts");
    private static string Key(string file) => "renderer:" + file;
    private static string StatusKey(string file) => "renderer-status:" + file;
    private string PathFor(string file, string version) => Path.Combine(Root, Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(file + "\n" + version))) + ".js");

    public IReadOnlyList<RendererRequirement> Requirements() => snapshots.Read()?.Placements.Values.Select(p => p.Renderer).GroupBy(r => r.FileName, StringComparer.Ordinal).Select(group => group.First()).OrderBy(r => r.FileName, StringComparer.Ordinal).ThenBy(r => r.RequiredVersion, StringComparer.Ordinal).ToArray() ?? [];

    public async Task<byte[]?> OpenCurrentAsync(string file, string version, CancellationToken cancellationToken)
    {
        if (!RendererRequirement.IsValidFileName(file) || !RendererRequirement.IsValidVersion(version)) return null;
        if (!Requirements().Contains(new RendererRequirement(file, version))) return null;
        if (state.Read(Key(file)) is not J.ObjectValue metadata) return null;
        if (WireValues.RequiredText(metadata.Properties, "version") != version) return null;
        var path = PathFor(file, version);
        if (!File.Exists(path)) return null;
        var bytes = await File.ReadAllBytesAsync(path, cancellationToken).ConfigureAwait(false);
        return Convert.ToHexString(SHA256.HashData(bytes)) == WireValues.RequiredText(metadata.Properties, "hash") ? bytes : null;
    }

    public async Task<RendererFetchStatus> FetchAndStoreAsync(RendererRequirement requirement, CancellationToken cancellationToken)
    {
        var file = requirement.FileName;
        var version = requirement.RequiredVersion;
        var previous = state.Read(Key(file)) is J.ObjectValue metadata ? WireValues.RequiredText(metadata.Properties, "version") : null;
        if (await OpenCurrentAsync(file, version, cancellationToken).ConfigureAwait(false) is not null)
            return new RendererFetchStatus(file, version, version, true, null, ReadStatus(requirement).LastFetchAt);
        RendererFetchStatus status;
        string? temporary = null;
        try
        {
            var response = await backend.SendAsync(HttpMethod.Get, endpoints.GetRenderScriptUri(version), cancellationToken).ConfigureAwait(false);
            Directory.CreateDirectory(Root);
            var path = PathFor(file, version);
            temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            var bytes = response.Bytes.ToArray();
            await File.WriteAllBytesAsync(temporary, bytes, cancellationToken).ConfigureAwait(false);
            File.Move(temporary, path, true);
            state.Save(Key(file), new { version, hash = Convert.ToHexString(SHA256.HashData(bytes)) });
            if (previous is not null && previous != version) File.Delete(PathFor(file, previous));
            status = new RendererFetchStatus(file, version, version, true, null, DateTimeOffset.UtcNow);
        }
        catch (VeraTagError error) { status = new RendererFetchStatus(file, version, previous, false, error.SafeMessage, DateTimeOffset.UtcNow); }
        catch (IOException) { status = new RendererFetchStatus(file, version, previous, false, "Renderer cache could not be written.", DateTimeOffset.UtcNow); }
        catch (UnauthorizedAccessException) { status = new RendererFetchStatus(file, version, previous, false, "Renderer cache is not writable.", DateTimeOffset.UtcNow); }
        finally { if (temporary is not null && File.Exists(temporary)) File.Delete(temporary); }
        state.Save(StatusKey(file), status);
        return status;
    }

    private RendererFetchStatus ReadStatus(RendererRequirement requirement)
    {
        if (state.Read(StatusKey(requirement.FileName)) is not J.ObjectValue status) return new RendererFetchStatus(requirement.FileName, requirement.RequiredVersion, null, false, null, null);
        var p = status.Properties;
        string? NullableText(string key) => p[key] is J.NullValue ? null : WireValues.Text(p[key]);
        var time = NullableText("lastFetchAt");
        var cached = NullableText("cachedVersion");
        return new RendererFetchStatus(requirement.FileName, requirement.RequiredVersion, cached, WireValues.Bool(p["lastFetchOk"]) && cached == requirement.RequiredVersion, NullableText("lastFetchErrorMessage"), time is null ? null : DateTimeOffset.Parse(time, System.Globalization.CultureInfo.InvariantCulture));
    }

    public RenderScriptStatusResponse Status()
    {
        var statuses = Requirements().Select(ReadStatus).ToArray();
        var ok = statuses.All(s => s.LastFetchOk);
        return new RenderScriptStatusResponse(ok, ok ? "Required renderer versions are available." : "One or more required renderers are unavailable.", statuses);
    }

    public async Task<RenderScriptStatusResponse> ReconcileAsync(CancellationToken cancellationToken)
    {
        foreach (var requirement in Requirements()) await FetchAndStoreAsync(requirement, cancellationToken).ConfigureAwait(false);
        var retained = Requirements().Select(r => PathFor(r.FileName, r.RequiredVersion)).ToHashSet(StringComparer.Ordinal);
        foreach (var requirement in Requirements())
            if (ReadStatus(requirement).CachedVersion is { } cached) retained.Add(PathFor(requirement.FileName, cached));
        if (Directory.Exists(Root)) foreach (var path in Directory.EnumerateFiles(Root, "*.js")) if (!retained.Contains(path)) File.Delete(path);
        return Status();
    }

    public void Reset()
    {
        if (Directory.Exists(Root)) foreach (var path in Directory.EnumerateFiles(Root)) File.Delete(path);
    }
}
