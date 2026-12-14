namespace YARG.Career.Scoring
{
    /// <summary>One chord or single gem. Bit 0 = open, bits 1-5 = green..orange.</summary>
    public struct NoteEvent
    {
        public double Time;
        public int FretMask;
    }
}
