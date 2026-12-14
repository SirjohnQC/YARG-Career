using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using YARG.Career.Model;
using YARG.Career.Story;

namespace YARG.Career.UnitTests.Story
{
    public class OllamaStoryWriterTests
    {
        private class FakeHandler : HttpMessageHandler
        {
            public readonly List<string> Contents = new();
            public readonly List<Uri?> Uris = new();
            public readonly Queue<string> Replies = new();
            public HttpStatusCode Status = HttpStatusCode.OK;

            protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
            {
                Uris.Add(request.RequestUri);
                Contents.Add(await request.Content!.ReadAsStringAsync());
                string body = Replies.Count > 0 ? Replies.Dequeue() : "{}";
                return new HttpResponseMessage(Status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
            }
        }

        private static string Wrap(string content) =>
            new JObject { ["message"] = new JObject { ["role"] = "assistant", ["content"] = content } }.ToString();

        private static StoryRequest Req() => new StoryRequest
        {
            Kind = StoryBeatKind.TierIntro,
            Save = new CareerSave { BandName = "The Testers" },
            TierIndex = 0,
        };

        [Test]
        public async Task Ollama_TierOutro_FormatSchemaRequiresSummary()
        {
            var h = new FakeHandler();
            h.Replies.Enqueue(Wrap("{\"text\":\"hi\",\"summary\":\"s\"}"));
            var w = new OllamaStoryWriter(new HttpClient(h), new CareerSettings { Model = "m1" });
            var req = Req();
            req.Kind = StoryBeatKind.TierOutro;
            await w.WriteAsync(req, CancellationToken.None);

            var format = (JObject) JObject.Parse(h.Contents[0])["format"]!;
            var required = ((JArray) format["required"]!).Select(t => (string?) t).ToList();
            Assert.That(required, Does.Contain("summary"));
        }

        [Test]
        public async Task Ollama_SendsModelStreamFalseFormatJson_ToApiChat()
        {
            var h = new FakeHandler();
            h.Replies.Enqueue(Wrap("{\"text\":\"hi\"}"));
            var w = new OllamaStoryWriter(new HttpClient(h), new CareerSettings { Model = "m1" });
            await w.WriteAsync(Req(), CancellationToken.None);

            Assert.That(h.Uris[0]!.ToString(), Is.EqualTo("http://localhost:11434/api/chat"));
            var body = JObject.Parse(h.Contents[0]);
            Assert.That((string?) body["model"], Is.EqualTo("m1"));
            Assert.That((bool) body["stream"]!, Is.False);
            Assert.That(body["format"]!.Type, Is.EqualTo(JTokenType.Object));
            var msgs = (JArray) body["messages"]!;
            Assert.That((string?) msgs[0]["role"], Is.EqualTo("system"));
            Assert.That((string?) msgs[1]["role"], Is.EqualTo("user"));
        }

        [Test]
        public async Task Ollama_ParsesMessageContent()
        {
            var h = new FakeHandler();
            h.Replies.Enqueue(Wrap("{\"text\":\"Rock on.\"}"));
            var w = new OllamaStoryWriter(new HttpClient(h), new CareerSettings());
            var r = await w.WriteAsync(Req(), CancellationToken.None);
            Assert.That(r.Text, Is.EqualTo("Rock on."));
            Assert.That(r.FromFallback, Is.False);
        }

        [Test]
        public void Ollama_InvalidTwice_Throws()
        {
            var h = new FakeHandler();
            h.Replies.Enqueue(Wrap("nope"));
            h.Replies.Enqueue(Wrap("still nope"));
            var w = new OllamaStoryWriter(new HttpClient(h), new CareerSettings());
            Assert.ThrowsAsync<StoryWriterException>(() => w.WriteAsync(Req(), CancellationToken.None));
            Assert.That(h.Contents, Has.Count.EqualTo(2));
        }

        [Test]
        public async Task Ollama_InvalidThenValid_ReturnsSecond()
        {
            var h = new FakeHandler();
            h.Replies.Enqueue(Wrap("nope"));
            h.Replies.Enqueue(Wrap("{\"text\":\"second\"}"));
            var w = new OllamaStoryWriter(new HttpClient(h), new CareerSettings());
            var r = await w.WriteAsync(Req(), CancellationToken.None);
            Assert.That(r.Text, Is.EqualTo("second"));
        }

        [Test]
        public void Ollama_HttpErrorTwice_Throws()
        {
            var h = new FakeHandler { Status = HttpStatusCode.InternalServerError };
            var w = new OllamaStoryWriter(new HttpClient(h), new CareerSettings());
            Assert.ThrowsAsync<StoryWriterException>(() => w.WriteAsync(Req(), CancellationToken.None));
            Assert.That(h.Contents, Has.Count.EqualTo(2));
        }

        [Test]
        public void Ollama_Cancelled_ThrowsOperationCanceled_NoRetry()
        {
            var h = new FakeHandler();
            var w = new OllamaStoryWriter(new HttpClient(h), new CareerSettings());
            using var cts = new CancellationTokenSource();
            cts.Cancel();
            Assert.CatchAsync<OperationCanceledException>(() => w.WriteAsync(Req(), cts.Token));
            Assert.That(h.Contents.Count, Is.LessThanOrEqualTo(1));
        }
    }
}
