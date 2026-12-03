namespace Kladero.VeraTag.Umbraco.Features;

public sealed record PushReceiveResult(bool Ok, string Instruction, string? Ref, string? Message, int Status);
