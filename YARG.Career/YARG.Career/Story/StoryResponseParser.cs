using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using YARG.Career.Model;

namespace YARG.Career.Story
{
    public static class StoryResponseParser
    {
        private const int SongReactionLimit = 400;
        private const int DefaultLimit = 1200;

        public static bool TryParse(string json, StoryBeatKind kind, out StoryBeatResult r)
        {
            r = null;
            if (string.IsNullOrWhiteSpace(json))
            {
                return false;
            }

            JObject obj;
            try
            {
                obj = JToken.Parse(json) as JObject;
            }
            catch (JsonException)
            {
                return false;
            }
            if (obj == null)
            {
                return false;
            }

            if (!(obj["text"] is JValue tv) || tv.Type != JTokenType.String)
            {
                return false;
            }
            string text = ((string) tv.Value ?? "").Trim();
            if (text.Length == 0)
            {
                return false;
            }
            text = Truncate(text, kind == StoryBeatKind.SongReaction ? SongReactionLimit : DefaultLimit);

            var result = new StoryBeatResult { Text = text };

            var castTok = obj["newCast"];
            if (castTok != null && castTok.Type != JTokenType.Null)
            {
                if (!(castTok is JArray arr))
                {
                    return false;
                }
                foreach (var item in arr)
                {
                    if (!(item is JObject co))
                    {
                        continue;
                    }
                    string name = Str(co["name"]);
                    if (string.IsNullOrWhiteSpace(name))
                    {
                        continue;
                    }
                    result.NewCast.Add(new CastMember
                    {
                        Name = name.Trim(),
                        Role = Str(co["role"]) ?? "",
                        Description = Str(co["description"]) ?? "",
                    });
                }
            }

            if (kind == StoryBeatKind.TierOutro)
            {
                result.NewSummary = Str(obj["summary"]);
            }

            if (kind == StoryBeatKind.CareerIntro)
            {
                result.Band = ParseBand(obj["band"]);
            }

            r = result;
            return true;
        }

        private static string Str(JToken t)
        {
            return t != null && t.Type == JTokenType.String ? (string) ((JValue) t).Value : null;
        }

        private static BandSheet ParseBand(JToken t)
        {
            if (!(t is JObject bo) || !(bo["members"] is JObject mo))
            {
                return null;
            }
            var members = new Dictionary<string, string>();
            foreach (var p in mo.Properties())
            {
                string v = Str(p.Value);
                if (v == null)
                {
                    return null;
                }
                members[p.Name] = v;
            }
            return new BandSheet { Origin = Str(bo["origin"]) ?? "", Members = members };
        }

        private static string Truncate(string text, int limit)
        {
            if (text.Length <= limit)
            {
                return text;
            }
            int cut = text.LastIndexOfAny(new[] { '.', '!', '?' }, limit - 1);
            if (cut >= 0 && cut + 1 >= limit / 2)
            {
                return text.Substring(0, cut + 1).Trim();
            }
            return text.Substring(0, limit).Trim();
        }
    }
}
