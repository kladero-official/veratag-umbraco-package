namespace Kladero.VeraTag.Umbraco.Storage;

public sealed class PushHistoryRow
{
    public long Id { get; set; }
    public DateTime ReceivedAt { get; set; }
    public string Instruction { get; set; } = string.Empty;
    public string? Ref { get; set; }
    public bool AppliedSuccessfully { get; set; }
    public string? ErrorMessage { get; set; }
}
