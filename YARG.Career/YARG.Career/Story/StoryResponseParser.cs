using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using YARG.Career.Model;

namespace YARG.Career.Story
{
    public static class StoryResponseParser
    {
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
            text = Truncate(text, kind == StoryBeatKind.SongReaction ? StoryLimits.SongReactionText : StoryLimits.DefaultText);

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
                    string name = StoryLimits.Clean(Str(co["name"]), StoryLimits.CastName);
                    if (name == null)
                    {
                        continue;
                    }
                    if (result.NewCast.Count >= StoryLimits.MaxCast)
                    {
                        break;
                    }
                    result.NewCast.Add(new CastMember
                    {
                        Name = name,
                        Role = StoryLimits.Clean(Str(co["role"]), StoryLimits.CastRole) ?? "",
                        Description = StoryLimits.Clean(Str(co["description"]), StoryLimits.CastDescription) ?? "",
                    });
                }
            }

            if (kind == StoryBeatKind.TierOutro)
            {
                string summary = Str(obj["summary"]);
                result.NewSummary = string.IsNullOrWhiteSpace(summary) ? null : Truncate(summary.Trim(), StoryLimits.Summary);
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
                string key = StoryLimits.Clean(p.Name, StoryLimits.MemberField);
                v = StoryLimits.Clean(v, StoryLimits.MemberField);
                if (key == null || v == null)
                {
                    continue;
                }
                if (members.Count >= StoryLimits.MaxMembers)
                {
                    break;
                }
                members[key] = v;
            }
            return new BandSheet { Origin = StoryLimits.Clean(Str(bo["origin"]), StoryLimits.BandOrigin) ?? "", Members = members };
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
