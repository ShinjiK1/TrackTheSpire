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
        public string format = ""; //The format string for the relic stat tooltip description
        // runParams = length of runValues, combatParams = length of combatValues
        public RelicStatData(string id) {
            triggersThisRun = 0;
            triggersThisCombat = 0;
            MainFile.Logger.Info("Format for " + id + ": " + RelicStatFormatLoader.GetFormat(id));
            format = RelicStatFormatLoader.GetFormat(id) ?? "";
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

        public static string GetFormattedDescription(string id)
        {
            var data = GetOrCreate(id);
            if (data == null || string.IsNullOrEmpty(data.format))
            {
                return "Stats currently unimplemented";
            }

            var args = data.runValues.ConvertAll(v => (object)v);
            args.AddRange(data.combatValues.ConvertAll(v => (object)v));
            return string.Format(data.format, args.ToArray());
        }
    }
}
