namespace YARG.Career.Model
{
    public class TierSong
    {
        public string SongHash;
        public string Title;
        public string Artist;
        public string Year;
        public double DifficultyScore;
        public bool Passed;
        public int BestStars;
        public float BestAccuracy;

        /// <summary>Best fractional stars (e.g. 3.87); 0 on saves made before fame, which fall back to BestStars.</summary>
        public float BestExactStars;

        /// <summary>True once this setlist spot has used its one reroll.</summary>
        public bool Rerolled;
    }
}
