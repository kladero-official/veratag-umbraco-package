using Kladero.VeraTag.Umbraco.Contracts;
using Kladero.VeraTag.Umbraco.Decoding;
using J = Kladero.VeraTag.Umbraco.Contracts.VeraTagJsonValue;

namespace Kladero.VeraTag.Umbraco.Storage;

public sealed class PushInstructionStore
{
    public J.ObjectValue Apply(J.ObjectValue current, PushReceiveEnvelope envelope)
    {
        var root = WireValues.Copy(current);
        var data = envelope.Data.Properties;
        J Required(string name) => data.TryGetValue(name, out var value) ? value : throw WireValues.Invalid("Missing " + name + ".");
        string Text(string name) => WireValues.RequiredText(data, name);
        void Change(string dictionary, string referenceKey, string valueKey, bool delete)
        {
            var map = WireValues.Copy(root[dictionary]);
            var reference = Text(referenceKey);
            if (delete) map.Remove(reference); else map[reference] = Required(valueKey);
            root[dictionary] = new J.ObjectValue(map);
        }
        if (envelope.Instruction is PushInstruction.WebContentUpsert or PushInstruction.WebConfigurationUpsert)
        {
            foreach (var key in new[] { "configurations", "placements", "textTemplates" })
            {
                if (!data.TryGetValue(key, out var value)) continue;
                var map = WireValues.Copy(root[key]);
                foreach (var pair in WireValues.Object(value).Properties) map[pair.Key] = pair.Value;
                root[key] = new J.ObjectValue(map);
            }
        }
        switch (envelope.Instruction)
        {
            case PushInstruction.WebContentUpsert:
            case PushInstruction.WebContentDelete:
                var url = Text("pageUrl");
                var pages = WireValues.Array(root["pages"]).Items.ToList();
                var index = pages.FindIndex(p => WireValues.RequiredText(WireValues.Object(p).Properties, "pageUrl") == url);
                var upsert = envelope.Instruction == PushInstruction.WebContentUpsert;
                var content = upsert ? Required("content") : null;
                var id = content is not null ? VeraTagJsonDecoders.DecodeContent(content).ContentId : Text("contentId");
                if (index < 0 && !upsert) break;
                var page = index < 0 ? new J.ObjectValue(new Dictionary<string, J> { ["pageUrl"] = new J.StringValue(url), ["content"] = new J.ArrayValue([]) }) : WireValues.Object(pages[index]);
                var items = WireValues.Array(page.Properties["content"]).Items.ToList();
                var position = items.FindIndex(item => VeraTagJsonDecoders.DecodeContent(item).ContentId == id);
                if (content is not null) { if (position < 0) items.Add(content); else items[position] = content; }
                else if (position >= 0) items.RemoveAt(position);
                page = WireValues.Replace(page, "content", new J.ArrayValue(items));
                if (index < 0) pages.Add(page); else pages[index] = page;
                root["pages"] = new J.ArrayValue(pages);
                break;
            case PushInstruction.WebConfigurationUpsert: Change("configurations", "configurationRef", "configuration", false); break;
            case PushInstruction.WebConfigurationDelete: Change("configurations", "configurationRef", "configuration", true); break;
            case PushInstruction.WebPlacementUpsert: Change("placements", "placementRef", "placement", false); break;
            case PushInstruction.WebPlacementDelete: Change("placements", "placementRef", "placement", true); break;
            case PushInstruction.WebTextTemplateUpsert: Change("textTemplates", "textTemplateRef", "textTemplate", false); break;
            case PushInstruction.WebTextTemplateDelete: Change("textTemplates", "textTemplateRef", "textTemplate", true); break;
            case PushInstruction.ChannelUpsert:
                var channel = WireValues.Copy(root["channelDetails"]);
                foreach (var name in new[] { "displayName", "visitorPreferredDisclosureLanguageMode", "visitorFallbackDisclosureLanguageBcp47" })
                    if (data.TryGetValue(name, out var value)) channel[name] = value;
                root["channelDetails"] = new J.ObjectValue(channel);
                break;
            default: throw WireValues.Invalid("Unsupported push instruction: " + envelope.InstructionName + ".");
        }
        var updated = new J.ObjectValue(root);
        var before = VeraTagJsonDecoders.DecodeSnapshot(VeraTagJsonCodec.Encode(current));
        return DictionaryGarbageCollector.Collect(before, updated);
    }
}
