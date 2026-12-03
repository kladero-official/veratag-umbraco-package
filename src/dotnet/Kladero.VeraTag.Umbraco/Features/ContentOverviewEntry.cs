using System.Text.Json;
using System.Text.Json.Serialization;
using Kladero.VeraTag.Umbraco.Contracts;
namespace Kladero.VeraTag.Umbraco.Features;

public sealed record ContentOverviewEntry(string Id, string PageUrl, string ContentType, string ContentHtmlTag, JsonElement ContentDisplay, string? DisclosureType, string? ConfigurationRef, string? ConfigurationName, bool? IsDisclosed, IReadOnlyList<IssueRecord> Issues, [property: JsonIgnore] int AddedOrder);
