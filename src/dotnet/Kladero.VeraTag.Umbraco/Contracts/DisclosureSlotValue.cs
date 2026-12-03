namespace Kladero.VeraTag.Umbraco.Contracts;

public abstract record DisclosureSlotValue
{
    private DisclosureSlotValue() { }
    public sealed record TemplateRef(string Ref) : DisclosureSlotValue;
    public sealed record CustomText(string Text) : DisclosureSlotValue;
}
