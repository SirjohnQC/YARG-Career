using System;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using YARG.Career.Model;

namespace YARG.Career.Persistence
{
    public enum SlotState
    {
        Empty,
        Ok,
        Damaged,
    }

    public class CareerStore
    {
        public const int SlotCount = 3;
        private const int MaxSupportedVersion = 1;

        private readonly string _directory;

        public CareerStore(string directory)
        {
            _directory = directory;
        }

        private string PathFor(int slot)
        {
            if (slot < 1 || slot > SlotCount)
            {
                throw new ArgumentOutOfRangeException(nameof(slot), slot, "Slot must be 1..3");
            }
            return Path.Combine(_directory, $"career_slot{slot}.json");
        }

        private enum Check { Missing, Ok, Corrupt, FutureVersion }

        private static Check Inspect(string path, out CareerSave save)
        {
            save = null;
            if (!File.Exists(path))
            {
                return Check.Missing;
            }

            try
            {
                var obj = JObject.Parse(File.ReadAllText(path));
                var version = obj["Version"];
                int v = version != null && version.Type == JTokenType.Integer ? version.Value<int>() : 1;
                if (v > MaxSupportedVersion)
                {
                    return Check.FutureVersion;
                }

                save = obj.ToObject<CareerSave>(JsonSerializer.Create(JsonFile.Settings));
                return save != null ? Check.Ok : Check.Corrupt;
            }
            catch (Exception e) when (e is JsonException || e is IOException || e is FormatException || e is OverflowException)
            {
                save = null;
                return Check.Corrupt;
            }
        }

        public SlotState GetSlotState(int slot)
        {
            switch (Inspect(PathFor(slot), out _))
            {
                case Check.Missing: return SlotState.Empty;
                case Check.Ok: return SlotState.Ok;
                default: return SlotState.Damaged;
            }
        }

        /// <returns>The save, or null if the slot is empty or damaged. Corrupt files are renamed to .corrupt.</returns>
        public CareerSave Load(int slot)
        {
            string path = PathFor(slot);
            switch (Inspect(path, out var save))
            {
                case Check.Ok:
                    return save;
                case Check.Corrupt:
                    try
                    {
                        File.Delete(path + ".corrupt");
                        File.Move(path, path + ".corrupt");
                    }
                    catch (IOException)
                    {
                    }
                    return null;
                default:
                    return null;
            }
        }

        public void Save(CareerSave save)
        {
            JsonFile.WriteAtomic(PathFor(save.Slot), save);
        }

        public void Delete(int slot)
        {
            string path = PathFor(slot);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }
}
