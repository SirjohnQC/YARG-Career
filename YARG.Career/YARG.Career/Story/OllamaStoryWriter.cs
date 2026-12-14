using System;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace YARG.Career.Story
{
    public class OllamaStoryWriter : IStoryWriter
    {
        private const int Attempts = 2;

        private readonly HttpClient _http;
        private readonly CareerSettings _settings;

        public OllamaStoryWriter(HttpClient http, CareerSettings settings)
        {
            _http = http;
            _settings = settings;
        }

        public async Task<StoryBeatResult> WriteAsync(StoryRequest r, CancellationToken ct)
        {
            var (system, user) = StoryPromptBuilder.Build(r);
            string body = new JObject
            {
                ["model"] = _settings.Model,
                ["messages"] = new JArray
                {
                    new JObject { ["role"] = "system", ["content"] = system },
                    new JObject { ["role"] = "user", ["content"] = user },
                },
                ["stream"] = false,
                ["format"] = StorySchema.For(r.Kind),
            }.ToString(Formatting.None);

            string url = _settings.OllamaUrl.TrimEnd('/') + "/api/chat";
            string lastError = "no attempt made";

            for (int attempt = 0; attempt < Attempts; attempt++)
            {
                ct.ThrowIfCancellationRequested();
                try
                {
                    using var content = new StringContent(body, Encoding.UTF8, "application/json");
                    using var response = await _http.PostAsync(url, content, ct).ConfigureAwait(false);
                    if (!response.IsSuccessStatusCode)
                    {
                        lastError = "HTTP " + (int) response.StatusCode;
                        continue;
                    }

                    string raw = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                    string text = ExtractContent(raw);
                    if (StoryResponseParser.TryParse(text, r.Kind, out var result))
                    {
                        return result;
                    }
                    lastError = "invalid story response";
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception e) when (e is HttpRequestException || e is OperationCanceledException || e is JsonException)
                {
                    // HttpClient's own timeout surfaces as OperationCanceledException without our token.
                    lastError = e.Message;
                }
            }

            throw new StoryWriterException("Ollama failed after retry: " + lastError);
        }

        private static string ExtractContent(string raw)
        {
            try
            {
                var obj = JToken.Parse(raw) as JObject;
                var c = obj?["message"]?["content"];
                return c != null && c.Type == JTokenType.String ? (string) c : null;
            }
            catch (JsonException)
            {
                return null;
            }
        }
    }
}
