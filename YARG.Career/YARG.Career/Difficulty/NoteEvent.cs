namespace YARG.Career.Scoring
{
    /// <summary>One chord or single gem. Bit 0 = open, bits 1-5 = green..orange.
    /// Wildcard (8) maps to bit 8 and appears only in Beginner charts, where every note is a wildcard.</summary>
    public struct NoteEvent
    {
        public double Time;
        public int FretMask;
    }
}
