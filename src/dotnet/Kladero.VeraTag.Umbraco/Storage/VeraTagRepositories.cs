using System.Data;
using System.Security.Cryptography;
using System.Text;
using Kladero.VeraTag.Umbraco.Contracts;
using Kladero.VeraTag.Umbraco.Decoding;
using Kladero.VeraTag.Umbraco.Errors;
using Kladero.VeraTag.Umbraco.Settings;
using Umbraco.Cms.Infrastructure.Scoping;
using J = Kladero.VeraTag.Umbraco.Contracts.VeraTagJsonValue;

namespace Kladero.VeraTag.Umbraco.Storage;

/// <summary>Atomically stores the validated wire snapshot and its relational index.</summary>
public sealed class VeraTagRepositories(IScopeProvider scopes, VeraTagSettingsRepository settings)
{
    public J.ObjectValue? ReadRaw() => settings.Read("snapshot") switch
    {
        null => null,
        J.ObjectValue value => value,
        _ => throw new VeraTagError(VeraTagErrorCode.PersistenceError, 500, "Invalid stored snapshot.", "persistence", "snapshot")
    };

    public Snapshot? Read() => ReadRaw() is { } raw ? VeraTagJsonDecoders.DecodeSnapshot(VeraTagJsonCodec.Encode(raw)) : null;

    public long Replace(J.ObjectValue raw, bool pull)
    {
        var snapshot = VeraTagJsonDecoders.DecodeSnapshot(VeraTagJsonCodec.Encode(raw));
        using var scope = scopes.CreateScope(IsolationLevel.Serializable);
        var db = scope.Database;
        var now = DateTime.UtcNow;
        var count = snapshot.Pages.Sum(page => page.Content.Count);
        var configured = snapshot.Pages.Sum(page => page.Content.Count(item => item.ConfigurationRef is not null));
        var previous = db.Fetch<long>("SELECT id FROM veratag_batches ORDER BY id DESC").FirstOrDefault();
        foreach (var table in new[] { "veratag_content_item_issues", "veratag_content_items", "veratag_pages", "veratag_content_overview", "veratag_configurations", "veratag_placements", "veratag_text_templates" })
            db.Execute("DELETE FROM " + table);
        var batch = previous;
        if (pull || batch == 0)
        {
            db.Execute("DELETE FROM veratag_batches");
            db.Execute("INSERT INTO veratag_batches (fetched_at,received_content_count,payload_hash) VALUES (@0,@1,@2)", now, count, Convert.ToHexString(SHA256.HashData(VeraTagJsonCodec.Encode(raw))).ToLowerInvariant());
            batch = db.Fetch<long>("SELECT id FROM veratag_batches ORDER BY id DESC").Single();
        }
        db.Execute("INSERT INTO veratag_content_overview (batch_id,registered_count,configured_count,unconfigured_count) VALUES (@0,@1,@2,@3)", batch, count, configured, count - configured);
        var root = raw.Properties;
        foreach (var pair in VeraTagJsonDecoders.Object(root["configurations"], "configurations"))
        {
            var value = VeraTagJsonDecoders.Object(pair.Value, pair.Key);
            db.Execute("INSERT INTO veratag_configurations (ref,name,placement_refs,slots,issues,updated_at) VALUES (@0,@1,@2,@3,@4,@5)", pair.Key, snapshot.Configurations[pair.Key].Name, Json(value["placementRefs"]), Json(value["slots"]), Json(value["issues"]), now);
        }
        foreach (var pair in VeraTagJsonDecoders.Object(root["placements"], "placements"))
        {
            var value = VeraTagJsonDecoders.Object(pair.Value, pair.Key);
            var p = snapshot.Placements[pair.Key];
            db.Execute("INSERT INTO veratag_placements (ref,name,schema_name,schema_version,render_script_file_name,render_script_version,raw_params,slot_bindings,issues,updated_at) VALUES (@0,@1,@2,@3,@4,@5,@6,@7,@8,@9)", pair.Key, p.Name, p.SchemaName, p.SchemaVersion, p.Renderer.FileName, p.Renderer.RequiredVersion, Json(value["rawParams"]), Json(value["slotBindings"]), Json(value["issues"]), now);
        }
        foreach (var pair in VeraTagJsonDecoders.Object(root["textTemplates"], "textTemplates"))
        {
            var value = VeraTagJsonDecoders.Object(pair.Value, pair.Key);
            db.Execute("INSERT INTO veratag_text_templates (ref,name,texts,issues,updated_at) VALUES (@0,@1,@2,@3,@4)", pair.Key, snapshot.TextTemplates[pair.Key].Name, Json(value["texts"]), Json(value["issues"]), now);
        }
        foreach (var page in snapshot.Pages)
        {
            db.Execute("INSERT INTO veratag_pages (batch_id,page_url) VALUES (@0,@1)", batch, page.PageUrl);
            var pageId = db.Fetch<long>("SELECT id FROM veratag_pages WHERE batch_id=@0 ORDER BY id DESC", batch).First();
            foreach (var item in page.Content)
            {
                db.Execute("INSERT INTO veratag_content_items (page_id,content_id,content_type,content_html_tag,content_display,is_disclosed,disclosure_type,configuration_ref) VALUES (@0,@1,@2,@3,@4,@5,@6,@7)", pageId, item.ContentId, item.ContentType, item.ContentHtmlTag, Json(item.ContentDisplay), DbValue(item.ShouldBeDisclosed), DbValue(item.DisclosureType), DbValue(item.ConfigurationRef));
                var id = db.Fetch<long>("SELECT id FROM veratag_content_items WHERE page_id=@0 ORDER BY id DESC", pageId).First();
                foreach (var issue in ContentIssueReconciler.Resolve(snapshot, item))
                    db.Execute("INSERT INTO veratag_content_item_issues (content_item_id,reason,impact,message,detected_at) VALUES (@0,@1,@2,@3,@4)", id, issue.Reason, issue.Impact, issue.Message, DbValue(issue.DetectedAt?.UtcDateTime));
            }
        }
        settings.Write("snapshot", raw);
        if (pull)
        {
            settings.Write("last-pull-at", new J.StringValue(now.ToString("O")));
            settings.Write("batch-id", new J.NumberValue(batch.ToString(System.Globalization.CultureInfo.InvariantCulture)));
        }
        if (!scope.Complete()) throw new VeraTagError(VeraTagErrorCode.PersistenceError, 500, "Snapshot transaction failed.", "persistence", "snapshot");
        return batch;
    }

    public void RecordReceipt(string instruction, string? reference, bool ok, string? message)
    {
        using var scope = scopes.CreateScope();
        scope.Database.Execute("INSERT INTO veratag_push_received_log (received_at,instruction,ref_value,applied_successfully,error_message) VALUES (@0,@1,@2,@3,@4)", DateTime.UtcNow, instruction, DbValue(reference), ok, DbValue(message));
        scope.Complete();
    }

    public IReadOnlyList<PushHistoryRow> History()
    {
        using var scope = scopes.CreateScope();
        var rows = scope.Database.Fetch<PushHistoryRow>("SELECT id AS Id,received_at AS ReceivedAt,instruction AS Instruction,ref_value AS Ref,applied_successfully AS AppliedSuccessfully,error_message AS ErrorMessage FROM veratag_push_received_log ORDER BY id DESC");
        scope.Complete();
        return rows;
    }

    public void Reset()
    {
        using var scope = scopes.CreateScope(IsolationLevel.Serializable);
        foreach (var table in new[] { "veratag_content_item_issues", "veratag_content_items", "veratag_pages", "veratag_content_overview", "veratag_batches", "veratag_configurations", "veratag_placements", "veratag_text_templates", "veratag_render_scripts", "veratag_render_script_fetch_statuses", "veratag_push_received_log", "veratag_settings" })
            scope.Database.Execute("DELETE FROM " + table);
        if (!scope.Complete()) throw new VeraTagError(VeraTagErrorCode.PersistenceError, 500, "Reset transaction failed.", "persistence", "reset");
    }

    private static string Json(J value) => Encoding.UTF8.GetString(VeraTagJsonCodec.Encode(value));

    // Absent values are stored as SQL NULL.
    private static object DbValue(object? value) => value ?? DBNull.Value;
}
