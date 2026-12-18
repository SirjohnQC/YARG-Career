using System;
using System.Threading;
using YARG.Career.Model;
using YARG.Core.Audio;
using YARG.Core.Logging;
using YARG.Core.Song;
using YARG.Settings;
using YARG.Song;

namespace YARG.Career.Menus
{
    /// <summary>
    /// Plays the highlighted setlist song's preview, the way the music library does: after a short rest on the
    /// row, faded in, at YARG's preview volume (0 turns it off). One preview at a time.
    /// </summary>
    internal sealed class SetlistPreview
    {
        private const double DelaySeconds = 0.6;
        private const double FadeSeconds = 1.25;

        private CancellationTokenSource _canceller;
        private PreviewContext _context;
        private string _hash;

        /// <summary>Starts the song's preview, unless it's already the one playing. Null stops the preview.</summary>
        public void Play(TierSong song)
        {
            // A missing pack spot has nothing to preview.
            if (song == null || !song.IsInstalled)
            {
                Stop(fade: true);
                return;
            }
            if (song.SongHash == _hash && _canceller != null)
            {
                return;
            }
            Stop(fade: true);

            float volume = SettingsManager.Settings.PreviewVolume.Value;
            var entry = Find(song.SongHash);
            if (volume <= 0f || entry == null)
            {
                return;
            }
            _hash = song.SongHash;
            _canceller = new CancellationTokenSource();
            Start(entry, volume, _canceller);
        }

        /// <summary>Stops the preview: fading out when moving between rows, cut at once when leaving the menu.</summary>
        public void Stop(bool fade)
        {
            var canceller = _canceller;
            var context = _context;
            _canceller = null;
            _context = null;
            _hash = null;

            canceller?.Cancel();
            if (!fade)
            {
                context?.Dispose();
            }
            // Cancelled with fade, the context fades out and disposes itself.
            canceller?.Dispose();
        }

        private async void Start(SongEntry entry, float volume, CancellationTokenSource canceller)
        {
            try
            {
                float speed = GlobalVariables.State.SongSpeed > 0f ? GlobalVariables.State.SongSpeed : 1f;
                var context = await PreviewContext.Create(entry, volume, speed, DelaySeconds, FadeSeconds,
                    canceller.Token);
                if (context == null)
                {
                    return;
                }
                if (_canceller == canceller)
                {
                    _context = context;
                }
                else
                {
                    context.Dispose();
                }
            }
            catch (ObjectDisposedException)
            {
                // Stopped while it was loading.
            }
            catch (Exception e)
            {
                YargLogger.LogException(e, "Career: song preview failed");
            }
        }

        private static SongEntry Find(string hash)
        {
            if (string.IsNullOrEmpty(hash))
            {
                return null;
            }
            foreach (var e in SongContainer.Songs)
            {
                if (e.Hash.ToString() == hash)
                {
                    return e;
                }
            }
            return null;
        }
    }
}
