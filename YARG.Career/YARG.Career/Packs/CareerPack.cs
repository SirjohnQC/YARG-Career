using System.Collections.Generic;

namespace YARG.Career.Packs
{
    /// <summary>One accepted spelling of a song's artist and title. Stored in saves, so keep it plain.</summary>
    public class PackSpelling
    {
        public string Artist = "";
        public string Title = "";
    }

    /// <summary>A song a pack names. <c>Spellings[0]</c> is the display spelling.</summary>
    public class PackSong
    {
        public List<PackSpelling> Spellings = new List<PackSpelling>();
    }

    public class PackVenue
    {
        public string Name = "";

        /// <summary>Null when the venue has no <c>mood:</c> line.</summary>
        public string? Mood;

        public List<PackSong> Songs = new List<PackSong>();
        public PackSong? Encore;
    }

    public class CareerPack
    {
        public string Name = "";
        public string By = "";
        public string About = "";
        public string FileName = "";
        public List<PackVenue> Venues = new List<PackVenue>();
    }

    public class PackParseResult
    {
        public CareerPack? Pack;
        public string Error = "";
        public bool Ok => Pack != null;
    }
}
