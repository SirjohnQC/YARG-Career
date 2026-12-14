using System;
using System.Threading;
using System.Threading.Tasks;

namespace YARG.Career.Story
{
    public class FallbackStoryWriter : IStoryWriter
    {
        private readonly IStoryWriter _primary;
        private readonly IStoryWriter _fallback;
        private readonly TimeSpan _timeout;

        public FallbackStoryWriter(IStoryWriter primary, IStoryWriter fallback, TimeSpan timeout)
        {
            _primary = primary;
            _fallback = fallback;
            _timeout = timeout;
        }

        public async Task<StoryBeatResult> WriteAsync(StoryRequest r, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();

            // Not disposed here: the primary may still be running after we return.
            var linked = CancellationTokenSource.CreateLinkedTokenSource(ct);
            Task<StoryBeatResult> primaryTask;
            try
            {
                primaryTask = _primary.WriteAsync(r, linked.Token);
            }
            catch (Exception e)
            {
                linked.Cancel();
                ct.ThrowIfCancellationRequested();
                _ = e;
                return await RunFallback(r, ct).ConfigureAwait(false);
            }

            // Whatever happens later, observe the primary's exception and release the CTS.
            _ = primaryTask.ContinueWith(
                t => { _ = t.Exception; linked.Dispose(); },
                CancellationToken.None,
                TaskContinuationOptions.ExecuteSynchronously,
                TaskScheduler.Default);

            using (var delayCts = CancellationTokenSource.CreateLinkedTokenSource(ct))
            {
                var delay = Task.Delay(_timeout, delayCts.Token);
                var winner = await Task.WhenAny(primaryTask, delay).ConfigureAwait(false);
                if (winner == primaryTask)
                {
                    delayCts.Cancel();
                    if (primaryTask.Status == TaskStatus.RanToCompletion && primaryTask.Result != null)
                    {
                        return primaryTask.Result;
                    }
                    ct.ThrowIfCancellationRequested();
                    return await RunFallback(r, ct).ConfigureAwait(false);
                }
            }

            // Timed out, or the caller cancelled.
            try { linked.Cancel(); } catch (ObjectDisposedException) { }
            ct.ThrowIfCancellationRequested();
            return await RunFallback(r, ct).ConfigureAwait(false);
        }

        private async Task<StoryBeatResult> RunFallback(StoryRequest r, CancellationToken ct)
        {
            var result = await _fallback.WriteAsync(r, ct).ConfigureAwait(false);
            result.FromFallback = true;
            return result;
        }
    }
}
