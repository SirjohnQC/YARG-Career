using System;

namespace YARG.Career.Model
{
    public class AttemptRecord
    {
        public int TierIndex;
        public string SongHash;
        public string Title;
        public bool IsEncore;
        public bool Passed;
        public int Stars;
        /// <summary>The fractional star rating YARG shows (e.g. 3.6); fame is read from it.</summary>
        public float ExactStars;
        public float Accuracy;
        public int MaxCombo;
        public float PercentReached;
        public DateTime At;
    }
}
