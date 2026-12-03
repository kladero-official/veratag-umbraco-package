namespace Kladero.VeraTag.Umbraco.Contracts;

public sealed record PushReceipt(
    long Id, DateTimeOffset ReceivedAt, PushInstruction Instruction, string? Ref,
    bool AppliedSuccessfully, string? ErrorMessage);
