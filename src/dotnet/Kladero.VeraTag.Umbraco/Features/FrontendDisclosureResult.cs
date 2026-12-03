using Kladero.VeraTag.Umbraco.Contracts;

namespace Kladero.VeraTag.Umbraco.Features;

public sealed record FrontendDisclosureResult(VeraTagJsonValue.ObjectValue? Payload, IReadOnlyList<RendererRequirement> RequiredRenderers);
