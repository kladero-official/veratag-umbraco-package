using Kladero.VeraTag.Umbraco.Contracts;
namespace Kladero.VeraTag.Umbraco.Features;

public sealed record RenderScriptStatusResponse(bool Ok, string Message, IReadOnlyList<RendererFetchStatus> Statuses);
