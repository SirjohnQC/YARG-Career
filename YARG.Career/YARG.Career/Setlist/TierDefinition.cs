using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace YARG.Career.Setlist
{
    public class TierDefinition
    {
        public string Name;
        public string Theme;
        public string VenueFile;

        /// <summary>Parses the shipped tier definition JSON array. Invalid JSON throws <see cref="FormatException"/>.</summary>
        public static List<TierDefinition> ParseList(string json)
        {
            try
            {
                var list = JsonConvert.DeserializeObject<List<TierDefinition>>(json);
                if (list == null)
                {
                    throw new FormatException("Tier definitions JSON was empty.");
                }
                return list;
            }
            catch (JsonException e)
            {
                throw new FormatException("Invalid tier definitions JSON: " + e.Message, e);
            }
        }
    }
}
