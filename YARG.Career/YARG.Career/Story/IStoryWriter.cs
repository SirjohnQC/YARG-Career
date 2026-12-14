using System;
using System.Threading;
using System.Threading.Tasks;

namespace YARG.Career.Story
{
    public interface IStoryWriter
    {
        /// <summary>Writes a story beat. Throws on failure.</summary>
        Task<StoryBeatResult> WriteAsync(StoryRequest r, CancellationToken ct);
    }

    public class StoryWriterException : Exception
    {
        public StoryWriterException(string message) : base(message) { }
        public StoryWriterException(string message, Exception inner) : base(message, inner) { }
    }
}
