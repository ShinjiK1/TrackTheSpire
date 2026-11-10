using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Godot;
using MegaCrit.Sts2.Core.Rooms;

namespace TrackTheSpire.TrackTheSpireCode.Core
{
    public class RelicStatData
    {
        public int triggersThisRun;
        public int triggersThisCombat;
        public List<int> runValues { get; set; }
        public List<int> combatValues { get; set; }
        public string runFormat = ""; //The format string for the run stats part of the tooltip description, filled from runValues
        public string combatFormat = ""; //The format string for the combat stats part, filled from combatValues
        // runParams = length of runValues, combatParams = length of combatValues
        public RelicStatData(string id) {
            triggersThisRun = 0;
            triggersThisCombat = 0;
            runFormat = RelicStatFormatLoader.GetRunFormat(id) ?? "";
            combatFormat = RelicStatFormatLoader.GetCombatFormat(id) ?? "";
            MainFile.Logger.Info("Formats for " + id + ": " + runFormat + " | " + combatFormat);
            runValues = new List<int>(new int[RelicStatFormatLoader.GetNumRunParams(id)]);
            combatValues = new List<int>(new int[RelicStatFormatLoader.GetNumCombatParams(id)]);
        }
    }

    public static class RelicStatsCache
    {
        private static Dictionary<string, RelicStatData> _cache = new();

        public static void Reset()
        {
            _cache.Clear();
        }

        private static RelicStatData GetOrCreate(string id)
        {
            if (!_cache.TryGetValue(id, out var data))
            {
                data = new RelicStatData(id);
                _cache[id] = data;
            }

            return data;
        }

        public static void UpdateRunStats(string id, List<int> values)
        {
            AddValues(GetOrCreate(id).runValues, values);
            RunStatsLog.RecordRunStats(id, values);
        }

        public static void UpdateCombatStats(string id, List<int> values) {
            AddValues(GetOrCreate(id).combatValues, values);
            RunStatsLog.RecordCombatStats(id, values);
        }

        // Rebuilds the totals from a run loaded from disk
        public static void Restore(RunStatsFile run)
        {
            Reset();
            foreach (var room in run.Rooms)
            {
                foreach (var (id, stats) in room.Relics)
                {
                    AddValues(GetOrCreate(id).runValues, stats.Run);
                }
            }

            // Combat values stay visible until the next combat is set up, so bring back the most recent combat's
            var lastCombat = run.Rooms.LastOrDefault(r => Enum.TryParse<RoomType>(r.RoomType, out var type) && type.IsCombatRoom());
            if (lastCombat != null)
            {
                foreach (var (id, stats) in lastCombat.Relics)
                {
                    AddValues(GetOrCreate(id).combatValues, stats.Combat);
                }
            }
        }

        // Adds values element-wise, growing target if values is longer
        internal static void AddValues(List<int> target, List<int> values)
        {
            for (int i = 0; i < values.Count; i++)
            {
                if (i < target.Count)
                {
                    target[i] += values[i];
                }
                else
                {
                    target.Add(values[i]);
                }
            }
        }

        public static void ResetCombatValues()
        {
            foreach (var data in _cache.Values)
            {
                data.triggersThisCombat = 0;
                for (int i = 0; i < data.combatValues.Count; i++)
                {
                    data.combatValues[i] = 0;
                }
            }
        }

        public static bool RelicStatsExist(string id)
        {
            return _cache.ContainsKey(id);
        }

        public static List<int> GetRunStats(string id)
        {
            var data = GetOrCreate(id);
            return data.runValues;
        }

        public static List<int> GetCombatStats(string id)
        {
            var data = GetOrCreate(id);
            return data.combatValues;
        }

        // Just the run stats, e.g. "Gained [blue]5[/blue] [gold]block[/gold] this run". Empty if the relic has no run format.
        public static string GetFormattedRunStats(string id)
        {
            var data = GetOrCreate(id);
            return FormatValues(data.runFormat, data.runValues);
        }

        // Just the combat stats, e.g. "([blue]2[/blue] [gold]block[/gold] this combat)". Empty if the relic has no combat format.
        public static string GetFormattedCombatStats(string id)
        {
            var data = GetOrCreate(id);
            return FormatValues(data.combatFormat, data.combatValues);
        }

        // The full hovertip description: the run stats followed by the combat stats, separated by a space
        public static string GetFormattedDescription(string id)
        {
            string runStats = GetFormattedRunStats(id);
            string combatStats = GetFormattedCombatStats(id);
            if (runStats == "" && combatStats == "")
            {
                return "Stats currently unimplemented";
            }

            return string.Join(" ", new[] { runStats, combatStats }.Where(s => s != ""));
        }

        internal static string FormatValues(string format, List<int> values)
        {
            return string.IsNullOrEmpty(format) ? "" : string.Format(format, values.ConvertAll(v => (object)v).ToArray());
        }
    }
}
