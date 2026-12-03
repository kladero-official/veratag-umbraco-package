using Umbraco.Cms.Infrastructure.Migrations;

namespace Kladero.VeraTag.Umbraco.Storage;

/// <summary>
/// Umbraco shows a section only to user groups that have been granted it, so grant it to the Administrators group.
/// Everything behind the section is restricted to that group anyway.
/// </summary>
public sealed class VeraTagSectionAccessMigration(IMigrationContext context) : AsyncMigrationBase(context)
{
    protected override Task MigrateAsync()
    {
        Database.Execute(
            "INSERT INTO umbracoUserGroup2App (userGroupId, app) SELECT id, @0 FROM umbracoUserGroup WHERE userGroupAlias = @1"
            + " AND NOT EXISTS (SELECT 1 FROM umbracoUserGroup2App WHERE userGroupId = umbracoUserGroup.id AND app = @0)",
            "Kladero.VeraTag.Section",
            "admin");
        return Task.CompletedTask;
    }
}
