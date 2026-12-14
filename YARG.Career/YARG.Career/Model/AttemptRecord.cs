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
        public float Accuracy;
        public int MaxCombo;
        public float PercentReached;
        public DateTime At;
    }
}
