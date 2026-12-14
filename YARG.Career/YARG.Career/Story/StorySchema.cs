using Newtonsoft.Json.Linq;
using YARG.Career.Model;

namespace YARG.Career.Story
{
    /// <summary>Per-beat JSON schemas for Ollama structured outputs (the request's "format" field).</summary>
    public static class StorySchema
    {
        public static JObject For(StoryBeatKind kind)
        {
            var properties = new JObject
            {
                ["text"] = Str(),
                ["newCast"] = CastArray(kind == StoryBeatKind.CareerIntro ? 2 : 0),
            };
            var required = new JArray("text");

            switch (kind)
            {
                case StoryBeatKind.CareerIntro:
                    required.Add("newCast");
                    properties["band"] = new JObject
                    {
                        ["type"] = "object",
                        ["properties"] = new JObject
                        {
                            ["origin"] = Str(),
                            ["members"] = new JObject { ["type"] = "object", ["additionalProperties"] = Str() },
                        },
                        ["required"] = new JArray("origin", "members"),
                    };
                    required.Add("band");
                    break;
                case StoryBeatKind.TierOutro:
                    properties["summary"] = Str();
                    required.Add("summary");
                    break;
            }

            return new JObject
            {
                ["type"] = "object",
                ["properties"] = properties,
                ["required"] = required,
            };
        }

        private static JObject Str() => new JObject { ["type"] = "string" };

        private static JObject CastArray(int minItems)
        {
            var arr = new JObject
            {
                ["type"] = "array",
                ["items"] = new JObject
                {
                    ["type"] = "object",
                    ["properties"] = new JObject { ["name"] = Str(), ["role"] = Str(), ["description"] = Str() },
                    ["required"] = new JArray("name", "role", "description"),
                },
            };
            if (minItems > 0)
            {
                arr["minItems"] = minItems;
            }
            return arr;
        }
    }
}
