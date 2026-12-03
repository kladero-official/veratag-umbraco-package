using Umbraco.Cms.Infrastructure.Migrations;

namespace Kladero.VeraTag.Umbraco.Storage;

public sealed class VeraTagMigration(IMigrationContext context) : AsyncMigrationBase(context)
{
    protected override Task MigrateAsync()
    {
        Create.Table("veratag_batches")
            .WithColumn("id").AsInt64().PrimaryKey().Identity()
            .WithColumn("fetched_at").AsDateTime().NotNullable()
            .WithColumn("received_content_count").AsInt32().NotNullable()
            .WithColumn("payload_hash").AsString(64).NotNullable().Do();

        Create.Table("veratag_content_overview")
            .WithColumn("id").AsInt64().PrimaryKey().Identity()
            .WithColumn("batch_id").AsInt64().NotNullable().ForeignKey("FK_veratag_content_overview_batch_id", "veratag_batches", "id")
            .WithColumn("registered_count").AsInt32().NotNullable()
            .WithColumn("configured_count").AsInt32().NotNullable()
            .WithColumn("unconfigured_count").AsInt32().NotNullable().Do();

        Create.Table("veratag_pages")
            .WithColumn("id").AsInt64().PrimaryKey().Identity()
            .WithColumn("batch_id").AsInt64().NotNullable().ForeignKey("FK_veratag_pages_batch_id", "veratag_batches", "id")
            .WithColumn("page_url").AsString(767).NotNullable().Do();

        Create.Table("veratag_content_items")
            .WithColumn("id").AsInt64().PrimaryKey().Identity()
            .WithColumn("page_id").AsInt64().NotNullable().ForeignKey("FK_veratag_content_items_page_id", "veratag_pages", "id")
            .WithColumn("content_id").AsString(191).NotNullable()
            .WithColumn("content_type").AsString(191).NotNullable()
            .WithColumn("content_html_tag").AsString(191).NotNullable()
            .WithColumn("content_display").AsString(int.MaxValue).NotNullable()
            .WithColumn("is_disclosed").AsBoolean().Nullable()
            .WithColumn("disclosure_type").AsString(191).Nullable()
            .WithColumn("configuration_ref").AsString(191).Nullable().Do();

        Create.Table("veratag_content_item_issues")
            .WithColumn("id").AsInt64().PrimaryKey().Identity()
            .WithColumn("content_item_id").AsInt64().NotNullable().ForeignKey("FK_veratag_content_item_issues_content_item_id", "veratag_content_items", "id")
            .WithColumn("reason").AsString(191).NotNullable()
            .WithColumn("impact").AsString(191).NotNullable()
            .WithColumn("message").AsString(int.MaxValue).NotNullable()
            .WithColumn("detected_at").AsDateTime().Nullable().Do();

        Create.Table("veratag_configurations")
            .WithColumn("ref").AsString(191).PrimaryKey()
            .WithColumn("name").AsString(767).NotNullable()
            .WithColumn("placement_refs").AsString(int.MaxValue).NotNullable()
            .WithColumn("slots").AsString(int.MaxValue).NotNullable()
            .WithColumn("issues").AsString(int.MaxValue).NotNullable()
            .WithColumn("updated_at").AsDateTime().NotNullable().Do();

        Create.Table("veratag_placements")
            .WithColumn("ref").AsString(191).PrimaryKey()
            .WithColumn("name").AsString(767).NotNullable()
            .WithColumn("schema_name").AsString(191).NotNullable()
            .WithColumn("schema_version").AsString(191).NotNullable()
            .WithColumn("render_script_file_name").AsString(191).NotNullable()
            .WithColumn("render_script_version").AsString(191).NotNullable()
            .WithColumn("raw_params").AsString(int.MaxValue).NotNullable()
            .WithColumn("slot_bindings").AsString(int.MaxValue).NotNullable()
            .WithColumn("issues").AsString(int.MaxValue).NotNullable()
            .WithColumn("updated_at").AsDateTime().NotNullable().Do();

        Create.Table("veratag_text_templates")
            .WithColumn("ref").AsString(191).PrimaryKey()
            .WithColumn("name").AsString(767).NotNullable()
            .WithColumn("texts").AsString(int.MaxValue).NotNullable()
            .WithColumn("issues").AsString(int.MaxValue).NotNullable()
            .WithColumn("updated_at").AsDateTime().NotNullable().Do();

        Create.Table("veratag_render_scripts")
            .WithColumn("file_name").AsString(191).PrimaryKey()
            .WithColumn("script_version").AsString(191).NotNullable()
            .WithColumn("script_content_hash").AsString(64).NotNullable()
            .WithColumn("downloaded_at").AsDateTime().NotNullable().Do();

        Create.Table("veratag_render_script_fetch_statuses")
            .WithColumn("file_name").AsString(191).PrimaryKey()
            .WithColumn("required_version").AsString(191).NotNullable()
            .WithColumn("ok").AsBoolean().NotNullable()
            .WithColumn("http_response_code").AsInt32().Nullable()
            .WithColumn("http_status_text").AsString(767).Nullable()
            .WithColumn("status_source").AsString(191).NotNullable()
            .WithColumn("message").AsString(int.MaxValue).NotNullable()
            .WithColumn("last_fetch_at").AsDateTime().NotNullable()
            .WithColumn("http_call_made").AsBoolean().NotNullable().Do();

        Create.Table("veratag_push_received_log")
            .WithColumn("id").AsInt64().PrimaryKey().Identity()
            .WithColumn("received_at").AsDateTime().NotNullable()
            .WithColumn("instruction").AsString(191).NotNullable()
            .WithColumn("ref_value").AsString(191).Nullable()
            .WithColumn("applied_successfully").AsBoolean().NotNullable()
            .WithColumn("error_message").AsString(int.MaxValue).Nullable().Do();

        Create.Table("veratag_settings")
            .WithColumn("setting_key").AsString(191).PrimaryKey()
            .WithColumn("encrypted_value_or_validated_json").AsString(int.MaxValue).NotNullable()
            .WithColumn("updated_at").AsDateTime().NotNullable().Do();

        Create.Index("UX_veratag_content_overview").OnTable("veratag_content_overview").OnColumn("batch_id").Ascending().WithOptions().Unique().Do();
        Create.Index("UX_veratag_pages").OnTable("veratag_pages").OnColumn("page_url").Ascending().WithOptions().Unique().Do();
        Create.Index("UX_veratag_content_items").OnTable("veratag_content_items").OnColumn("page_id").Ascending().OnColumn("content_id").Ascending().WithOptions().Unique().Do();
        return Task.CompletedTask;
    }
}
