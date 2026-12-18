using System.Text;
using NUnit.Framework;
using YARG.Career.Packs;

namespace YARG.Career.UnitTests.Packs
{
    public class PackParserTests
    {
        private static string Songs(string prefix = "s")
        {
            var sb = new StringBuilder();
            for (int i = 1; i <= 4; i++)
            {
                sb.Append($"{prefix}A{i} - {prefix}T{i}\n");
            }
            return sb.ToString();
        }

        private static string Venue(string name = "V", string extra = "")
        {
            return $"venue: {name}\n{extra}{Songs()}encore: E - Z\n";
        }

        private static string ThreeVenues(string header = "pack: P\n")
        {
            return header + Venue("V1") + Venue("V2") + Venue("V3");
        }

        [Test]
        public void Parse_ReadsHeaderVenuesSongsAndEncore()
        {
            var text =
                "pack: Test\nby: Me\nabout: x\n" +
                "venue: Garage\nmood: dark\n" +
                "Foo - Bar\nBowling for Soup - Girl All the Bad Guys Want\nA - B\nC - D\nencore: E - F\n" +
                Venue("V2") + Venue("V3");

            var r = PackParser.Parse("t.txt", text);

            Assert.That(r.Ok, Is.True, r.Error);
            Assert.That(r.Pack.Name, Is.EqualTo("Test"));
            Assert.That(r.Pack.By, Is.EqualTo("Me"));
            Assert.That(r.Pack.About, Is.EqualTo("x"));
            Assert.That(r.Pack.FileName, Is.EqualTo("t.txt"));
            Assert.That(r.Pack.Venues.Count, Is.EqualTo(3));
            Assert.That(r.Pack.Venues[0].Name, Is.EqualTo("Garage"));
            Assert.That(r.Pack.Venues[0].Mood, Is.EqualTo("dark"));
            Assert.That(r.Pack.Venues[1].Mood, Is.Null);
            Assert.That(r.Pack.Venues[0].Songs[1].Spellings[0].Artist, Is.EqualTo("Bowling for Soup"));
            Assert.That(r.Pack.Venues[0].Songs[1].Spellings[0].Title, Is.EqualTo("Girl All the Bad Guys Want"));
            Assert.That(r.Pack.Venues[0].Encore, Is.Not.Null);
            Assert.That(r.Pack.Venues[0].Encore.Spellings[0].Title, Is.EqualTo("F"));
        }

        [Test]
        public void Parse_SplitsOnFirstDashOnly()
        {
            var text = "pack: P\nvenue: V\nA - B - C\nx - y\nx - z\nx - w\nencore: e - f\n" + Venue("V2") + Venue("V3");
            var r = PackParser.Parse("t.txt", text);
            Assert.That(r.Ok, Is.True, r.Error);
            var sp = r.Pack.Venues[0].Songs[0].Spellings[0];
            Assert.That(sp.Artist, Is.EqualTo("A"));
            Assert.That(sp.Title, Is.EqualTo("B - C"));
        }

        [Test]
        public void Parse_PipeGivesAlternateSpellings()
        {
            var text = "pack: P\nvenue: V\n" +
                "Taking Back Sunday - MakeDamnSure | Taking Back Sunday - Make Damn Sure\n" +
                "x - y\nx - z\nx - w\nencore: e - f\n" + Venue("V2") + Venue("V3");
            var r = PackParser.Parse("t.txt", text);
            Assert.That(r.Ok, Is.True, r.Error);
            var spellings = r.Pack.Venues[0].Songs[0].Spellings;
            Assert.That(spellings.Count, Is.EqualTo(2));
            Assert.That(spellings[0].Title, Is.EqualTo("MakeDamnSure"));
            Assert.That(spellings[1].Title, Is.EqualTo("Make Damn Sure"));
            Assert.That(spellings[1].Artist, Is.EqualTo("Taking Back Sunday"));
        }

        [Test]
        public void Parse_ToleratesBomCrlfAndCase()
        {
            var text = "\uFEFFPACK: X\r\nVenue: V\r\n" + Songs().Replace("\n", "\r\n") + "\tEncore:  a - b \r\n" +
                Venue("V2") + Venue("V3");
            var r = PackParser.Parse("t.txt", text);
            Assert.That(r.Ok, Is.True, r.Error);
            Assert.That(r.Pack.Name, Is.EqualTo("X"));
            Assert.That(r.Pack.Venues[0].Encore.Spellings[0].Title, Is.EqualTo("b"));
        }

        [Test]
        public void Parse_IgnoresCommentsAndBlankLines()
        {
            var text = "# a pack\n\npack: P\n   \n# note\n" + Venue("V1") + "\n# mid\n" + Venue("V2") + Venue("V3");
            var r = PackParser.Parse("t.txt", text);
            Assert.That(r.Ok, Is.True, r.Error);
            Assert.That(r.Pack.Venues.Count, Is.EqualTo(3));
        }

        private static readonly string Songs3 = "a - b\nc - d\ne - f\n";

        private static string NVenues(int n)
        {
            var sb = new StringBuilder("pack: P\n");
            for (int i = 0; i < n; i++)
            {
                sb.Append(Venue("V" + i));
            }
            return sb.ToString();
        }

        private static readonly object[] ErrorCases =
        {
            new object[] { "pack: P\nfoo - bar\n", "t.txt line 2: song before any venue:" },
            new object[] { "venue: V\n" + Songs() + "encore: e - f\n", "t.txt line 1: pack: is required before the first venue:" },
            new object[] { "# c\nvenue: V\n", "t.txt line 2: pack: is required before the first venue:" },
            new object[] { "", "t.txt line 1: pack: is required before the first venue:" },
            new object[] { "pack: P\npack: Q\n", "t.txt line 2: pack: appears twice" },
            new object[] { "pack: P\nvenue: V\nno dash here\n", "t.txt line 3: expected \"Artist - Title\"" },
            new object[] { "pack: P\nvenue: V\n - Title\n", "t.txt line 3: expected \"Artist - Title\"" },
            new object[] { "pack: P\nvenue: V\nArtist - \n", "t.txt line 3: expected \"Artist - Title\"" },
            new object[] { "pack: P\nvenue: V\nencore: x -  \n", "t.txt line 3: expected \"Artist - Title\"" },
            new object[] { "pack: P\nvenue: V\na - b | c\n", "t.txt line 3: expected \"Artist - Title\"" },
            new object[] { "pack: P\nstage: x\n", "t.txt line 2: unknown key \"stage\"" },
            new object[] { "pack: P\nvenue: V\n" + Songs3 + "encore: g - h\n" + Venue("V2") + Venue("V3"),
                "t.txt line 2: venue \"V\" needs 4 songs, has 3" },
            new object[] { Venue("V0").Insert(0, "pack: P\n") + "venue: W\n" + Songs3 + "encore: g - h\n" + Venue("V3"),
                "t.txt line 8: venue \"W\" needs 4 songs, has 3" },
            new object[] { "pack: P\nvenue: V\n" + Songs() + "encore: e - f\nencore: g - h\n",
                "t.txt line 8: venue \"V\" has a second encore:" },
            new object[] { "pack: P\nvenue: V\n" + Songs() + Venue("V2") + Venue("V3"),
                "t.txt line 2: venue \"V\" needs an encore:" },
            new object[] { NVenues(2), "t.txt line 14: a pack needs 3 to 8 venues, has 2" },
            new object[] { NVenues(9), "t.txt line 56: a pack needs 3 to 8 venues, has 9" },
        };

        [TestCaseSource(nameof(ErrorCases))]
        public void Parse_Errors(string text, string expected)
        {
            var r = PackParser.Parse("t.txt", text);
            Assert.That(r.Ok, Is.False);
            Assert.That(r.Pack, Is.Null);
            Assert.That(r.Error, Is.EqualTo(expected));
        }

        [Test]
        public void Parse_RejectsSameSongTwiceInOneVenue()
        {
            var text = "pack: P\nvenue: V\nFoo - Bar\nA - B\nfoo - bar!\nC - D\nencore: E - F\n" + Venue("V2") + Venue("V3");
            var r = PackParser.Parse("t.txt", text);
            Assert.That(r.Ok, Is.False);
            Assert.That(r.Error, Is.EqualTo("t.txt line 5: venue \"V\" lists \"foo - bar!\" twice"));
        }

        [Test]
        public void Parse_RejectsEncoreMatchingASongBySpelling()
        {
            // The encore's second spelling normalizes to the first song ("The" and "&" are ignored).
            var text = "pack: P\nvenue: V\nThe Foo & Co - Bar\nA - B\nC - D\nG - H\nencore: X - Y | Foo and Co - Bar\n" +
                Venue("V2") + Venue("V3");
            var r = PackParser.Parse("t.txt", text);
            Assert.That(r.Ok, Is.False);
            Assert.That(r.Error, Is.EqualTo("t.txt line 7: venue \"V\" lists \"Foo and Co - Bar\" twice"));
        }

        [Test]
        public void Parse_AllowsSameSongInDifferentVenues()
        {
            var r = PackParser.Parse("t.txt", ThreeVenues());
            Assert.That(r.Ok, Is.True, r.Error);
        }

        [Test]
        public void Parse_AllowsOneLineToSpellASongTwoWays()
        {
            var text = "pack: P\nvenue: V\nThe Foo - Bar | Foo - Bar\nA - B\nC - D\nG - H\nencore: E - F\n" +
                Venue("V2") + Venue("V3");
            var r = PackParser.Parse("t.txt", text);
            Assert.That(r.Ok, Is.True, r.Error);
        }
    }
}
