namespace YARG.Career.Progression
{
    /// <summary>
    /// Venue photos can come in several versions (venue_1_a, venue_1_b, ...). Each band gets one version per
    /// venue, chosen from its save seed: random across bands, fixed for the life of one band.
    /// </summary>
    public static class VenueVariants
    {
        /// <summary>The version index (0 to count-1) this band sees for this venue, or -1 when there are none.</summary>
        public static int Pick(int seed, int venueIndex, int count)
        {
            if (count <= 0)
            {
                return -1;
            }
            // Mix seed and venue so one band's venues are not all on the same letter.
            uint x = unchecked((uint) seed * 0x9E3779B1u ^ (uint) (venueIndex + 1) * 0x85EBCA77u);
            x ^= x >> 16;
            x = unchecked(x * 0x7FEB352Du);
            x ^= x >> 15;
            x = unchecked(x * 0x846CA68Bu);
            x ^= x >> 16;
            return (int) (x % (uint) count);
        }

        /// <summary>Reads a version file name like "venue_3_b" (1-based venue, one letter).</summary>
        public static bool TryParse(string name, out int venue, out char letter)
        {
            venue = 0;
            letter = '\0';
            const string prefix = "venue_";
            if (string.IsNullOrEmpty(name) || !name.StartsWith(prefix))
            {
                return false;
            }
            int sep = name.IndexOf('_', prefix.Length);
            if (sep < 0 || sep != name.Length - 2)
            {
                return false;
            }
            if (!int.TryParse(name.Substring(prefix.Length, sep - prefix.Length), out venue) || venue < 1)
            {
                venue = 0;
                return false;
            }
            char c = char.ToLowerInvariant(name[name.Length - 1]);
            if (c < 'a' || c > 'z')
            {
                venue = 0;
                return false;
            }
            letter = c;
            return true;
        }
    }
}
