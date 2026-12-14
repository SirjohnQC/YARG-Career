using NUnit.Framework;
using YARG.Career.Story;

namespace YARG.Career.UnitTests.Story
{
    public class CareerSettingsTests
    {
        [Test]
        public void Settings_LoadOrCreate_WritesDefaultsWhenMissing()
        {
            string dir = Path.Combine(Path.GetTempPath(), "career-settings-" + Guid.NewGuid().ToString("N"));
            string path = Path.Combine(dir, "settings.json");
            try
            {
                var s = CareerSettings.LoadOrCreate(path);
                Assert.That(s.OllamaUrl, Is.EqualTo("http://localhost:11434"));
                Assert.That(s.Model, Is.EqualTo("llama3.1:8b"));
                Assert.That(s.TimeoutSeconds, Is.EqualTo(25));
                Assert.That(File.Exists(path), Is.True);
            }
            finally
            {
                if (Directory.Exists(dir)) Directory.Delete(dir, true);
            }
        }

        [Test]
        public void Settings_LoadOrCreate_UnreadableFile_ReturnsDefaults_DoesNotOverwrite()
        {
            string dir = Path.Combine(Path.GetTempPath(), "career-settings-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            string path = Path.Combine(dir, "settings.json");
            try
            {
                File.WriteAllText(path, "{ not json");
                var s = CareerSettings.LoadOrCreate(path);
                Assert.That(s.Model, Is.EqualTo("llama3.1:8b"));
                Assert.That(File.ReadAllText(path), Is.EqualTo("{ not json"));
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }
    }
}
