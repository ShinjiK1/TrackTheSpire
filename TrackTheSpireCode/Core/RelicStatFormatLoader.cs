using System.Collections.Generic;
using System.Text.Json;
using FileAccess = Godot.FileAccess;

namespace TrackTheSpire.TrackTheSpireCode.Core
{
    // Each format numbers its placeholders from {0} against its own values, so either can be shown on its own
    public class RelicStatFormatEntry
    {
        public string runFormat { get; set; } = ""; // {0}, {1}, ... are the run values
        public string combatFormat { get; set; } = ""; // {0}, {1}, ... are the combat values; empty if no combat stats
        public int numRunParams { get; set; } = 0;
        public int numCombatParams { get; set; } = 0;
    }

    public static class RelicStatFormatLoader
    {
        private static readonly JsonSerializerOptions JsonOptions = new();

        private static Dictionary<string, RelicStatFormatEntry> _formats = new();

        public static void Load(string resPath)
        {
            _formats.Clear();

            using var file = FileAccess.Open(resPath, FileAccess.ModeFlags.Read);
            MainFile.Logger.Info("Reading File");
            if (file == null)
            {
                MainFile.Logger.Warn($"Could not open relic stat format file: {resPath} ({FileAccess.GetOpenError()})");
                return;
            }

            try
            {
                _formats = JsonSerializer.Deserialize<Dictionary<string, RelicStatFormatEntry>>(file.GetAsText(), JsonOptions) ?? new();
                MainFile.Logger.Info("Success");
            }
            catch (JsonException e)
            {
                MainFile.Logger.Warn($"Failed to parse relic stat format file {resPath}: {e.Message}");
                _formats = new();
            }
        }

        public static string GetRunFormat(string relicId)
        {
            return _formats.TryGetValue(relicId, out var entry) ? entry.runFormat : null;
        }

        public static string GetCombatFormat(string relicId)
        {
            return _formats.TryGetValue(relicId, out var entry) ? entry.combatFormat : null;
        }

        public static int GetNumRunParams(string relicId)
        {
            return _formats.TryGetValue(relicId, out var entry) ? entry.numRunParams : 0;
        }

        public static int GetNumCombatParams(string relicId)
        {
            return _formats.TryGetValue(relicId, out var entry) ? entry.numCombatParams : 0;
        }
    }
}
