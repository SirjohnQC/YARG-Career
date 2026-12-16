using System;
using UnityEngine;
using YARG.Career.Model;
using YARG.Career.Progression;
using YARG.Career.Story;
using YARG.Core.Logging;

namespace YARG.Career
{
    /// <summary>
    /// Owns the story queue: menus hand it beats and move on; it writes them in the background, one at a time, and
    /// the career notifier shows them when they are ready. Pumped every frame by a hidden object that survives scene
    /// loads, so a beat queued on the score screen keeps going.
    /// </summary>
    public static class CareerStory
    {
        private static StoryQueue _queue;
        private static CareerSave _openCareer;

        public static StoryQueue Queue
        {
            get
            {
                if (_queue == null)
                {
                    CareerRuntime.EnsureInitialized();
                    _queue = new StoryQueue(CareerRuntime.Service);
                    // The slots page reloads careers from disk: beats go to the object the menus hold now.
                    _queue.ResolveLive = save => StoryQueue.SameCareer(save, _openCareer) ? _openCareer : save;
                    _queue.Applied += OnApplied;
                    _queue.Failed += e => YargLogger.LogException(e, "Career: story beat failed");

                    var go = new GameObject("Career Story Pump");
                    go.hideFlags = HideFlags.HideInHierarchy;
                    UnityEngine.Object.DontDestroyOnLoad(go);
                    go.AddComponent<Pump>();
                }
                return _queue;
            }
        }

        /// <summary>The career the player last opened. Ready notes of any other career are dropped.</summary>
        public static CareerSave OpenCareer
        {
            get => _openCareer;
            set
            {
                if (value != null && !StoryQueue.SameCareer(value, _openCareer) && _queue != null)
                {
                    _queue.DropReadyExcept(value);
                }
                _openCareer = value;
            }
        }

        /// <summary>
        /// No new story request starts while a gig is running (Ollama would compete with gameplay). Clearing it never
        /// builds the career runtime, so a quickplay score screen stays free of career code.
        /// </summary>
        public static bool GigRunning
        {
            set
            {
                if (value || _queue != null)
                {
                    Queue.Paused = value;
                }
            }
        }

        /// <summary>A career was deleted: its notes never show, and it is no longer the open career.</summary>
        public static void ForgetSlot(int slot)
        {
            _queue?.Forget(slot);
            if (_openCareer != null && _openCareer.Slot == slot)
            {
                _openCareer = null;
            }
        }

        /// <summary>Queues a beat. Never throws.</summary>
        public static void Tell(CareerSave save, StoryBeatKind kind, int tierIndex, AttemptRecord attempt = null)
        {
            if (save == null)
            {
                return;
            }
            try
            {
                Queue.Enqueue(save, kind, tierIndex, attempt);
            }
            catch (Exception e)
            {
                YargLogger.LogException(e, "Career: could not queue a story beat");
            }
        }

        private static void OnApplied(ToldBeat beat)
        {
            int venue = CareerFlow.FollowUpIntro(beat.Save, beat.Kind, beat.TierIndex);
            if (venue >= 0)
            {
                Tell(beat.Save, StoryBeatKind.TierIntro, venue);
            }
        }

        private sealed class Pump : MonoBehaviour
        {
            private void Update()
            {
                try
                {
                    _queue?.Pump();
                }
                catch (Exception e)
                {
                    YargLogger.LogException(e, "Career: story queue failed");
                }
            }
        }
    }
}
