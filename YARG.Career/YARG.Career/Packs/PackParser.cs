using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace YARG.Career.Packs
{
    /// <summary>Parses the plain-text career pack format. Reports the first error only.</summary>
    public static class PackParser
    {
        public const int SongsPerVenue = 4;
        public const int MinVenues = 3;
        public const int MaxVenues = 8;

        private static readonly Regex KeyLine =
            new Regex(@"^(pack|by|about|venue|mood|encore)\s*:", RegexOptions.IgnoreCase);

        private static readonly Regex AnyKeyLike = new Regex(@"^([^\s:]+)\s*:");

        public static PackParseResult Parse(string fileName, string text)
        {
            text ??= "";
            if (text.Length > 0 && text[0] == '\uFEFF')
            {
                text = text.Substring(1);
            }

            var lines = text.Split('\n');
            int count = lines.Length;
            if (count > 1 && lines[count - 1].Trim().Length == 0)
            {
                count--; // the empty piece after a trailing newline is not a line
            }
            if (text.Length == 0)
            {
                count = 0;
            }

            PackParseResult Fail(int line, string reason) =>
                new PackParseResult { Error = $"{fileName} line {line}: {reason}" };

            var pack = new CareerPack { FileName = fileName };
            bool hasPack = false, hasBy = false, hasAbout = false;
            PackVenue? venue = null;
            int venueLine = 0;
            var venueKeys = new HashSet<string>(); // every spelling of the open venue's lines, normalized

            // Returns an error reason when a line names a song already listed in the open venue.
            string? Duplicate(PackSong song)
            {
                foreach (var sp in song.Spellings)
                {
                    if (venueKeys.Contains(SongMatch.Key(sp.Artist, sp.Title)))
                    {
                        return $"venue \"{venue!.Name}\" lists \"{sp.Artist} - {sp.Title}\" twice";
                    }
                }
                foreach (var sp in song.Spellings)
                {
                    venueKeys.Add(SongMatch.Key(sp.Artist, sp.Title));
                }
                return null;
            }

            // Returns an error reason when the open venue is incomplete.
            string? CloseVenue()
            {
                if (venue == null)
                {
                    return null;
                }
                if (venue.Songs.Count != SongsPerVenue)
                {
                    return $"venue \"{venue.Name}\" needs {SongsPerVenue} songs, has {venue.Songs.Count}";
                }
                if (venue.Encore == null)
                {
                    return $"venue \"{venue.Name}\" needs an encore:";
                }
                return null;
            }

            for (int i = 0; i < count; i++)
            {
                int lineNo = i + 1;
                var line = lines[i].Trim();
                if (line.Length == 0 || line[0] == '#')
                {
                    continue;
                }

                var key = KeyLine.Match(line);
                if (!key.Success)
                {
                    var unknown = AnyKeyLike.Match(line);
                    if (unknown.Success)
                    {
                        return Fail(lineNo, $"unknown key \"{unknown.Groups[1].Value}\"");
                    }
                }

                if (!key.Success)
                {
                    if (venue == null)
                    {
                        return Fail(lineNo, "song before any venue:");
                    }
                    var song = ParseSong(line);
                    if (song == null)
                    {
                        return Fail(lineNo, "expected \"Artist - Title\"");
                    }
                    var dup = Duplicate(song);
                    if (dup != null)
                    {
                        return Fail(lineNo, dup);
                    }
                    venue.Songs.Add(song);
                    continue;
                }

                var name = key.Groups[1].Value.ToLowerInvariant();
                var value = line.Substring(key.Length).Trim();

                switch (name)
                {
                    case "pack":
                        if (hasPack)
                        {
                            return Fail(lineNo, "pack: appears twice");
                        }
                        hasPack = true;
                        pack.Name = value;
                        break;
                    case "by":
                        if (hasBy)
                        {
                            return Fail(lineNo, "by: appears twice");
                        }
                        hasBy = true;
                        pack.By = value;
                        break;
                    case "about":
                        if (hasAbout)
                        {
                            return Fail(lineNo, "about: appears twice");
                        }
                        hasAbout = true;
                        pack.About = value;
                        break;
                    case "venue":
                    {
                        var err = CloseVenue();
                        if (err != null)
                        {
                            return Fail(venueLine, err);
                        }
                        if (!hasPack)
                        {
                            return Fail(lineNo, "pack: is required before the first venue:");
                        }
                        if (value.Length == 0)
                        {
                            return Fail(lineNo, "venue: needs a name");
                        }
                        venue = new PackVenue { Name = value };
                        venueLine = lineNo;
                        venueKeys.Clear();
                        pack.Venues.Add(venue);
                        break;
                    }
                    case "mood":
                        if (venue == null)
                        {
                            return Fail(lineNo, "mood: before any venue:");
                        }
                        venue.Mood = value.Length == 0 ? null : value;
                        break;
                    case "encore":
                    {
                        if (venue == null)
                        {
                            return Fail(lineNo, "encore: before any venue:");
                        }
                        if (venue.Encore != null)
                        {
                            return Fail(lineNo, $"venue \"{venue.Name}\" has a second encore:");
                        }
                        var song = ParseSong(value);
                        if (song == null)
                        {
                            return Fail(lineNo, "expected \"Artist - Title\"");
                        }
                        var dup = Duplicate(song);
                        if (dup != null)
                        {
                            return Fail(lineNo, dup);
                        }
                        venue.Encore = song;
                        break;
                    }
                }
            }

            var closeErr = CloseVenue();
            if (closeErr != null)
            {
                return Fail(venueLine, closeErr);
            }
            if (!hasPack)
            {
                return Fail(1, "pack: is required before the first venue:");
            }
            if (pack.Venues.Count < MinVenues || pack.Venues.Count > MaxVenues)
            {
                return Fail(count + 1,
                    $"a pack needs {MinVenues} to {MaxVenues} venues, has {pack.Venues.Count}");
            }

            return new PackParseResult { Pack = pack };
        }

        private static PackSong? ParseSong(string text)
        {
            var song = new PackSong();
            foreach (var part in text.Split('|'))
            {
                var p = part.Trim();
                int dash = p.IndexOf(" - ", StringComparison.Ordinal);
                if (dash < 0)
                {
                    return null;
                }
                var artist = p.Substring(0, dash).Trim();
                var title = p.Substring(dash + 3).Trim();
                if (artist.Length == 0 || title.Length == 0)
                {
                    return null;
                }
                song.Spellings.Add(new PackSpelling { Artist = artist, Title = title });
            }
            return song;
        }
    }
}
