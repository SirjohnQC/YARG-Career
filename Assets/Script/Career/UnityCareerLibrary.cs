using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using YARG.Career.Scoring;
using YARG.Career.Setlist;
using YARG.Core;
using YARG.Core.Logging;
using YARG.Core.Song;
using YARG.Song;

namespace YARG.Career
{
    /// <summary>Exposes YARG's scanned song library to the career setlist builder.</summary>
    public class UnityCareerLibrary : ICareerLibrary
    {
        private readonly DifficultyCache _cache;
        private readonly ScoreWeights _weights;

        // Charts that failed to load this session, by song hash, so they are not reloaded on every scan.
        private readonly ConcurrentDictionary<string, byte> _brokenCharts = new();

        public UnityCareerLibrary(DifficultyCache cache, ScoreWeights weights)
        {
            _cache = cache;
            _weights = weights;
        }

        public ISet<string> AllHashes()
        {
            var set = new HashSet<string>();
            foreach (var song in SongContainer.Songs)
            {
                set.Add(song.Hash.ToString());
            }
            return set;
        }

        public Task<IReadOnlyList<ScoredSong>> GetEligibleAsync(Instrument instrument, Difficulty difficulty,
            IProgress<float> progress, CancellationToken ct)
        {
            // Snapshot on the calling (main) thread; the scan itself runs on the thread pool.
            var songs = SongContainer.Songs;
            return UniTask.RunOnThreadPool(() => Scan(songs, instrument, difficulty, progress, ct), cancellationToken: ct).AsTask();
        }

        private IReadOnlyList<ScoredSong> Scan(SongEntry[] songs, Instrument instrument, Difficulty difficulty,
            IProgress<float> progress, CancellationToken ct)
        {
            var result = new List<ScoredSong>();
            var seen = new HashSet<string>();
            bool dirty = false;

            for (int i = 0; i < songs.Length; i++)
            {
                ct.ThrowIfCancellationRequested();
                var entry = songs[i];
                progress?.Report((i + 1f) / songs.Length);

                if (!entry.HasInstrument(instrument) || !entry[instrument][difficulty])
                {
                    continue;
                }

                string hash = entry.Hash.ToString();
                if (_brokenCharts.ContainsKey(hash) || !seen.Add(hash))
                {
                    continue;
                }

                if (!_cache.TryGet(hash, instrument, difficulty, out var features))
                {
                    features = ExtractFeatures(entry, hash, instrument, difficulty);
                    if (features == null)
                    {
                        continue;
                    }
                    _cache.Put(hash, instrument, difficulty, features);
                    dirty = true;
                }

                result.Add(new ScoredSong
                {
                    Hash = hash,
                    Title = entry.Name.ToString(),
                    Artist = entry.Artist.ToString(),
                    Year = entry.ParsedYear,
                    LengthSeconds = entry.SongLengthSeconds,
                    Score = DifficultyScorer.Score(features, entry[instrument].Intensity, _weights),
                });
            }

            if (dirty)
            {
                try
                {
                    _cache.Flush();
                }
                catch (Exception e)
                {
                    YargLogger.LogException(e, "Career: failed to save difficulty cache");
                }
            }

            return result;
        }

        private ChartFeatures ExtractFeatures(SongEntry entry, string hash, Instrument instrument, Difficulty difficulty)
        {
            try
            {
                var chart = entry.LoadChart();
                if (chart == null)
                {
                    YargLogger.LogFormatWarning("Career: chart for `{0}` could not be loaded; skipping.", entry);
                    _brokenCharts.TryAdd(hash, 0);
                    return null;
                }

                var track = chart.GetFiveFretTrack(instrument);
                if (!track.TryGetDifficulty(difficulty, out var diff))
                {
                    // Only this instrument/difficulty is missing; the song itself is fine.
                    return null;
                }

                var events = GuitarChartAdapter.ToEvents(diff);
                return ChartFeatures.Extract(events, entry.SongLengthSeconds);
            }
            catch (Exception e)
            {
                YargLogger.LogException(e, $"Career: failed to read chart for `{entry}`; skipping.");
                _brokenCharts.TryAdd(hash, 0);
                return null;
            }
        }
    }
}
