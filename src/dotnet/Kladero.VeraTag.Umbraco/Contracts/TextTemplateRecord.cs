namespace Kladero.VeraTag.Umbraco.Contracts;

public sealed record TextTemplateRecord(string Ref, string Name, IReadOnlyDictionary<string, string> Texts, IReadOnlyList<IssueRecord> Issues);
