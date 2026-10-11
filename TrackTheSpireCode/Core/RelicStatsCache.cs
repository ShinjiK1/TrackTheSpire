using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Godot;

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

        private static void Initialize()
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
            var data = GetOrCreate(id);

            if (data.runValues.Count == 0)
            {
                data.runValues = new List<int>(values);
            }
            else
            {
                for (int i = 0; i < values.Count; i++)
                {
                    if (i < data.runValues.Count)
                    {
                        data.runValues[i] += values[i];
                    }
                    else
                    {
                        data.runValues.Add(values[i]);
                    }
                }
            }
        }

        public static void UpdateCombatStats(string id, List<int> values) {
            var data = GetOrCreate(id);

            if (data.combatValues.Count == 0)
            {
                data.combatValues = new List<int>(values);
            }
            else
            {
                for (int i = 0; i < values.Count; i++)
                {
                    if (i < data.combatValues.Count)
                    {
                        data.combatValues[i] += values[i];
                    }
                    else
                    {
                        data.combatValues.Add(values[i]);
                    }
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
