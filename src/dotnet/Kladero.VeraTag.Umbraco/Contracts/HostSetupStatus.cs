namespace Kladero.VeraTag.Umbraco.Contracts;

public sealed record HostSetupStatus(string Title, IReadOnlyList<HostSetupCheck> Checks, string ActionLabel, bool ActionRequired);
