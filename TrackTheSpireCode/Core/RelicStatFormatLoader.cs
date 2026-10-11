using System.Collections.Generic;
using System.Text.Json;
using FileAccess = Godot.FileAccess;

namespace TrackTheSpire.TrackTheSpireCode.Core
{
    public class RelicStatFormatEntry
    {
        public string Format { get; set; } = "";
        public int NumRunParams { get; set; } = 0;
        public int NumCombatParams { get; set; } = 0;
    }

    public static class RelicStatFormatLoader
    {
        private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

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

        public static string GetFormat(string relicId)
        {
            return _formats.TryGetValue(relicId, out var entry) ? entry.Format : null;
        }

        public static int GetNumRunParams(string relicId)
        {
            return _formats.TryGetValue(relicId, out var entry) ? entry.NumRunParams : 0;
        }

        public static int GetNumCombatParams(string relicId)
        {
            return _formats.TryGetValue(relicId, out var entry) ? entry.NumCombatParams : 0;
        }
    }
}
