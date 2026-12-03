using Umbraco.Cms.Core.Packaging;

namespace Kladero.VeraTag.Umbraco.Storage;

public sealed class VeraTagMigrationPlan : PackageMigrationPlan
{
    public VeraTagMigrationPlan() : base("Kladero.VeraTag.Umbraco", "vera[tag]", "Kladero.VeraTag.Umbraco.Schema") { }

    protected override void DefinePlan() =>
        To<VeraTagMigration>("veratag-schema-1").To<VeraTagSectionAccessMigration>("veratag-section-access-1");
}
