namespace Kladero.VeraTag.Umbraco.Contracts;

public sealed record HostSetupCheck(string Id, string Label, HostSetupCheckState State, string Detail);
