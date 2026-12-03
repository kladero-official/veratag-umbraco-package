namespace Kladero.VeraTag.Umbraco.Features;

public sealed record ContentPageResponse<T>(IReadOnlyList<T> Content, int TotalPages, int TotalElements, int PageNumber, int PageSize, bool First, bool Last, int NumberOfElements, bool Empty);
