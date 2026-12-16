using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using YARG.Career.Model;

namespace YARG.Career.Story
{
    /// <summary>A story beat that was written, applied to its career and saved, ready to be shown.</summary>
    public sealed class ToldBeat
    {
        public const string NothingToSay = "The band has nothing to say right now.";

        /// <summary>The live save it was applied to.</summary>
        public CareerSave Save;
        public StoryBeatKind Kind;
        public int TierIndex;
        /// <summary>SongReaction only.</summary>
        public AttemptRecord Attempt;
        /// <summary>Never null or blank.</summary>
        public string Text;
    }

    /// <summary>
    /// Writes story beats in the background, one at a time and in order, so the menus never wait for the story.
    /// The writer reads a copy of the save; each result is applied to the live save and saved inside
    /// <see cref="Pump"/>, which the caller runs on the main thread.
    /// </summary>
    public sealed class StoryQueue
    {
        private sealed class Job
        {
            public CareerSave Save;
            public StoryBeatKind Kind;
            public int TierIndex;
            public AttemptRecord Attempt;
            public StoryRequest Request;
            public Task<StoryBeatResult> Task;
        }

        private readonly CareerService _service;
        private readonly LinkedList<Job> _pending = new LinkedList<Job>();
        private readonly List<ToldBeat> _ready = new List<ToldBeat>();
        private Job _running;

        public StoryQueue(CareerService service)
        {
            _service = service;
        }

        /// <summary>While true no new beat starts; one already being written may finish.</summary>
        public bool Paused { get; set; }

        /// <summary>
        /// Returns the object the menus currently hold for a career (the slots page reloads careers from disk), so a
        /// beat is applied to the live save and never saves a stale one over newer progress. Null: the queued object.
        /// </summary>
        public Func<CareerSave, CareerSave> ResolveLive { get; set; }

        /// <summary>Raised inside Pump after a beat is applied and saved.</summary>
        public event Action<ToldBeat> Applied;

        /// <summary>Raised when a write fails (the beat is dropped) or a save fails (the beat is still shown).</summary>
        public event Action<Exception> Failed;

        /// <summary>The same career, whatever object holds it: slot plus creation time.</summary>
        public static bool SameCareer(CareerSave a, CareerSave b)
        {
            return a != null && b != null && a.Slot == b.Slot && a.CreatedAt == b.CreatedAt;
        }

        private static bool SameBeat(Job job, CareerSave save, StoryBeatKind kind, int tierIndex, AttemptRecord attempt)
        {
            return job.Kind == kind && job.TierIndex == tierIndex && SameCareer(job.Save, save) &&
                (kind != StoryBeatKind.SongReaction || ReferenceEquals(job.Attempt, attempt));
        }

        /// <summary>Queues a beat. False when the same beat is already queued or being written.</summary>
        public bool Enqueue(CareerSave save, StoryBeatKind kind, int tierIndex, AttemptRecord attempt = null)
        {
            if (save == null)
            {
                throw new ArgumentNullException(nameof(save));
            }
            if (_running != null && SameBeat(_running, save, kind, tierIndex, attempt))
            {
                return false;
            }
            foreach (var job in _pending)
            {
                if (SameBeat(job, save, kind, tierIndex, attempt))
                {
                    return false;
                }
            }
            _pending.AddLast(new Job { Save = save, Kind = kind, TierIndex = tierIndex, Attempt = attempt });
            return true;
        }

        /// <summary>Main thread only. Applies a finished write, then starts the next beat unless paused.</summary>
        public void Pump()
        {
            if (_running != null)
            {
                if (!_running.Task.IsCompleted)
                {
                    return;
                }
                var done = _running;
                _running = null;
                Finish(done);
            }

            if (Paused || _pending.Count == 0)
            {
                return;
            }

            var next = _pending.First.Value;
            _pending.RemoveFirst();
            try
            {
                next.Request = _service.PrepareStory(Live(next.Save), next.Kind, next.TierIndex, next.Attempt);
                next.Task = _service.WriteAsync(next.Request, CancellationToken.None);
                _running = next;
            }
            catch (Exception e)
            {
                Failed?.Invoke(e);
            }
        }

        private CareerSave Live(CareerSave queued)
        {
            var live = ResolveLive?.Invoke(queued);
            return SameCareer(live, queued) ? live : queued;
        }

        private void Finish(Job job)
        {
            if (job.Task.IsFaulted || job.Task.IsCanceled)
            {
                Exception error = job.Task.Exception?.GetBaseException() ?? new OperationCanceledException();
                Failed?.Invoke(error);
                return;
            }

            var result = job.Task.Result ?? new StoryBeatResult();
            var live = Live(job.Save);
            try
            {
                if (!_service.ApplyStory(live, job.Request, result))
                {
                    return; // the career was deleted or replaced meanwhile
                }
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                // Applied in memory but not saved (the file could not be read or written): still show it.
                Failed?.Invoke(e);
            }

            var beat = new ToldBeat
            {
                Save = live,
                Kind = job.Kind,
                TierIndex = job.TierIndex,
                Attempt = job.Attempt,
                Text = string.IsNullOrWhiteSpace(result.Text) ? ToldBeat.NothingToSay : result.Text,
            };
            _ready.Add(beat);
            Applied?.Invoke(beat);
        }

        /// <summary>Removes and returns the oldest ready beat of this career that <paramref name="canShow"/> accepts.</summary>
        public bool TryTake(CareerSave save, Func<ToldBeat, bool> canShow, out ToldBeat beat)
        {
            for (int i = 0; i < _ready.Count; i++)
            {
                var candidate = _ready[i];
                if (SameCareer(candidate.Save, save) && canShow(candidate))
                {
                    _ready.RemoveAt(i);
                    beat = candidate;
                    return true;
                }
            }
            beat = null;
            return false;
        }

        /// <summary>Drops every ready and queued beat of a deleted slot (one being written is dropped on apply).</summary>
        public void Forget(int slot)
        {
            _ready.RemoveAll(b => b.Save.Slot == slot);
            for (var node = _pending.First; node != null;)
            {
                var next = node.Next;
                if (node.Value.Save.Slot == slot)
                {
                    _pending.Remove(node);
                }
                node = next;
            }
        }

        /// <summary>Drops ready beats of other careers; they stay in their save's story history.</summary>
        public void DropReadyExcept(CareerSave save)
        {
            _ready.RemoveAll(b => !SameCareer(b.Save, save));
        }
    }
}
