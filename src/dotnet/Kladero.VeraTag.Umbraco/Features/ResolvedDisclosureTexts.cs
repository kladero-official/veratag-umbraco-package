namespace Kladero.VeraTag.Umbraco.Features;

public sealed record ResolvedDisclosureTexts(string Acronym, string Label, string Message)
{
    public bool IsUsable => !string.IsNullOrWhiteSpace(Acronym) && !string.IsNullOrWhiteSpace(Label) && !string.IsNullOrWhiteSpace(Message);
}
