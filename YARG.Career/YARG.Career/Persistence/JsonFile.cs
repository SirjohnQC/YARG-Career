using System;
using System.IO;
using System.Security;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace YARG.Career.Persistence
{
    /// <summary>Shared JSON settings and atomic file helpers.</summary>
    public static class JsonFile
    {
        public static readonly JsonSerializerSettings Settings = new JsonSerializerSettings
        {
            Formatting = Formatting.Indented,
            NullValueHandling = NullValueHandling.Include,
            // Replace (not Reuse) so pre-initialized lists are not appended to.
            ObjectCreationHandling = ObjectCreationHandling.Replace,
            Converters = { new StringEnumConverter() },
        };

        public static void WriteAtomic<T>(string path, T value)
        {
            string json = JsonConvert.SerializeObject(value, Settings);
            string dir = Path.GetDirectoryName(Path.GetFullPath(path));
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }

            string tmp = path + ".tmp";
            File.WriteAllText(tmp, json, new UTF8Encoding(false));
            if (File.Exists(path))
            {
                File.Replace(tmp, path, null);
            }
            else
            {
                File.Move(tmp, path);
            }
        }

        public static bool TryRead<T>(string path, out T value)
        {
            value = default;
            try
            {
                if (!File.Exists(path))
                {
                    return false;
                }

                value = JsonConvert.DeserializeObject<T>(File.ReadAllText(path), Settings);
                return value != null;
            }
            catch (Exception e) when (e is JsonException || e is IOException || e is UnauthorizedAccessException
                                      || e is NotSupportedException || e is SecurityException)
            {
                value = default;
                return false;
            }
        }
    }
}
