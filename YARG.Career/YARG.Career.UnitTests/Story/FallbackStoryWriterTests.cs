using NUnit.Framework;
using YARG.Career.Model;
using YARG.Career.Story;

namespace YARG.Career.UnitTests.Story
{
    public class FallbackStoryWriterTests
    {
        private class Fake : IStoryWriter
        {
            public Func<CancellationToken, Task<StoryBeatResult>> Impl = null!;
            public Task<StoryBeatResult> WriteAsync(StoryRequest r, CancellationToken ct) => Impl(ct);
        }

        private static StoryRequest Req() => new StoryRequest
        {
            Kind = StoryBeatKind.TierIntro,
            Save = new CareerSave { BandName = "The Testers" },
        };

        [Test]
        public async Task Fallback_PrimaryThrows_ReturnsTemplate_FromFallbackTrue()
        {
            var primary = new Fake { Impl = _ => throw new StoryWriterException("boom") };
            var w = new FallbackStoryWriter(primary, new TemplateStoryWriter(), TimeSpan.FromSeconds(5));
            var r = await w.WriteAsync(Req(), CancellationToken.None);
            Assert.That(r.FromFallback, Is.True);
            Assert.That(r.Text, Is.Not.Empty);
        }

        [Test]
        public async Task Fallback_PrimaryWithinTimeout_ReturnsPrimary()
        {
            var expected = new StoryBeatResult { Text = "primary" };
            var primary = new Fake { Impl = _ => Task.FromResult(expected) };
            var w = new FallbackStoryWriter(primary, new TemplateStoryWriter(), TimeSpan.FromSeconds(5));
            var r = await w.WriteAsync(Req(), CancellationToken.None);
            Assert.That(r, Is.SameAs(expected));
            Assert.That(r.FromFallback, Is.False);
        }

        [Test]
        public async Task Fallback_PrimarySlowerThanTimeout_ReturnsTemplate_AndLateResultNotReturned()
        {
            var late = new StoryBeatResult { Text = "late primary" };
            var primary = new Fake
            {
                Impl = async _ =>
                {
                    await Task.Delay(500); // deliberately ignores cancellation
                    return late;
                },
            };
            var w = new FallbackStoryWriter(primary, new TemplateStoryWriter(), TimeSpan.FromMilliseconds(100));
            var r = await w.WriteAsync(Req(), CancellationToken.None);
            Assert.That(r.FromFallback, Is.True);
            Assert.That(r, Is.Not.SameAs(late));
            await Task.Delay(600);
            Assert.That(r.FromFallback, Is.True);
            Assert.That(r.Text, Is.Not.EqualTo("late primary"));
        }

        [Test]
        public void Fallback_CallerCancelled_Propagates()
        {
            var primary = new Fake { Impl = async ct => { await Task.Delay(5000, ct); return new StoryBeatResult { Text = "x" }; } };
            var w = new FallbackStoryWriter(primary, new TemplateStoryWriter(), TimeSpan.FromSeconds(10));
            using var cts = new CancellationTokenSource(50);
            Assert.CatchAsync<OperationCanceledException>(() => w.WriteAsync(Req(), cts.Token));
        }
    }
}
