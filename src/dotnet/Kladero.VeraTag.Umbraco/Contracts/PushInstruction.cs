namespace Kladero.VeraTag.Umbraco.Contracts;

public enum PushInstruction
{
    WebContentUpsert, WebContentDelete,
    WebConfigurationUpsert, WebConfigurationDelete,
    WebPlacementUpsert, WebPlacementDelete,
    WebTextTemplateUpsert, WebTextTemplateDelete,
    ChannelUpsert, ChannelDelete
}
