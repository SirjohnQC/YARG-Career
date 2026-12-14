using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security;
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

        private enum Check { Missing, Ok, Corrupt, FutureVersion, Inaccessible }

        private static bool IsAccessFailure(Exception e)
        {
            return e is IOException || e is UnauthorizedAccessException || e is NotSupportedException || e is SecurityException;
        }

        private static Check Inspect(string path, out CareerSave save)
        {
            save = null;
            if (!File.Exists(path))
            {
                return Check.Missing;
            }

            string text;
            try
            {
                text = File.ReadAllText(path);
            }
            catch (Exception e) when (IsAccessFailure(e))
            {
                // Could not read the file at all: do not treat it as corrupt.
                return Check.Inaccessible;
            }

            try
            {
                JObject obj;
                using (var reader = new JsonTextReader(new StringReader(text)) { DateParseHandling = DateParseHandling.None })
                {
                    obj = JObject.Load(reader);
                }

                var version = obj["Version"];
                int v = version != null && version.Type == JTokenType.Integer ? version.Value<int>() : 1;
                if (v > MaxSupportedVersion)
                {
                    return Check.FutureVersion;
                }

                save = obj.ToObject<CareerSave>(JsonSerializer.Create(JsonFile.Settings));
                if (save == null || !Normalize(save))
                {
                    save = null;
                    return Check.Corrupt;
                }
                return Check.Ok;
            }
            catch (Exception e) when (e is JsonException || e is FormatException || e is OverflowException || e is InvalidCastException)
            {
                save = null;
                return Check.Corrupt;
            }
        }

        /// <summary>Replaces null collections with empty ones. Returns false if the structure is unusable.</summary>
        private static bool Normalize(CareerSave save)
        {
            if (save.Tiers == null || save.Tiers.Count == 0)
            {
                return false;
            }
            foreach (var tier in save.Tiers)
            {
                if (tier == null || tier.Songs == null || tier.Encore == null || tier.Songs.Any(x => x == null))
                {
                    return false;
                }
            }

            save.Inventory = save.Inventory ?? new List<string>();
            save.Story = save.Story ?? new StoryMemory();
            var story = save.Story;
            story.Cast = story.Cast ?? new List<CastMember>();
            story.History = story.History ?? new List<AttemptRecord>();
            story.Beats = story.Beats ?? new List<StoryBeat>();
            story.Cast.RemoveAll(x => x == null);
            story.History.RemoveAll(x => x == null);
            story.Beats.RemoveAll(x => x == null);
            if (story.Band != null && story.Band.Members == null)
            {
                story.Band.Members = new Dictionary<string, string>();
            }
            return true;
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
                    // The file's own Slot is not trusted: a copied file must not overwrite another slot.
                    save.Slot = slot;
                    return save;
                case Check.Corrupt:
                    try
                    {
                        File.Delete(path + ".corrupt");
                        File.Move(path, path + ".corrupt");
                    }
                    catch (Exception e) when (IsAccessFailure(e))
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
