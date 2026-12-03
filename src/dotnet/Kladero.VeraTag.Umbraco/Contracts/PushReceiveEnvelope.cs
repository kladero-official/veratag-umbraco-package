namespace Kladero.VeraTag.Umbraco.Contracts;

public sealed record PushReceiveEnvelope(string InstructionName, PushInstruction? Instruction, VeraTagJsonValue.ObjectValue Data, string? Reference);
