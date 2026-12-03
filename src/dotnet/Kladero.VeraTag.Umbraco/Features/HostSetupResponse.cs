namespace Kladero.VeraTag.Umbraco.Features;

public sealed record HostSetupResponse(string Title, IReadOnlyList<HostSetupEntry> Checks, string ActionLabel, bool ActionRequired);
