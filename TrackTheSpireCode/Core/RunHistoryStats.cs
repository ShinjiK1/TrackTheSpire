using System.Collections.Generic;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;

namespace TrackTheSpire.TrackTheSpireCode.Core
{
    // Relic stats for the run the run history screen is showing, read from that run's history/{StartTime}.stats.json.
    // Only run stats are shown here: combat stats are just whatever the last combat of the run was.
    public static class RunHistoryStats
    {
        // Relic id -> run values summed over every room of the shown run. Null if that run has no stats file.
        private static Dictionary<string, List<int>>? _runValues;
        private static ulong _statsPlayerId;
        // The run history screen makes a new Player each time a player is selected, and it owns every relic shown
        private static Player? _player;

        public static void ShowRun(long startTime)
        {
            _player = null;
            _runValues = null;

            var run = RunStatsLog.ReadHistory(startTime);
            if (run == null)
            {
                return;
            }

            _statsPlayerId = run.PlayerId;
            _runValues = new();
            foreach (var room in run.Rooms)
            {
                foreach (var (id, stats) in room.Relics)
                {
                    if (!_runValues.TryGetValue(id, out var values))
                    {
                        values = new List<int>();
                        _runValues[id] = values;
                    }
                    RelicStatsCache.AddValues(values, stats.Run);
                }
            }
        }

        public static void ShowPlayer(Player player)
        {
            _player = player;
        }

        // Whether this relic is one the run history screen is showing (canonical relics have no owner to check)
        public static bool IsShownRelic(RelicModel relic)
        {
            return _player != null && relic.IsMutable && relic.Owner == _player;
        }

        public static string GetFormattedDescription(string relicId)
        {
            if (_runValues == null)
            {
                return "No stats were recorded for this run";
            }
            // Each machine only records its own player's stats
            if (_player == null || _player.NetId != _statsPlayerId)
            {
                return "Stats are only recorded for your own relics";
            }

            string format = RelicStatFormatLoader.GetRunFormat(relicId) ?? "";
            if (format == "")
            {
                return "Stats currently unimplemented";
            }

            // Relics that never triggered have no values in the file, so start from zeros
            var values = new List<int>(new int[RelicStatFormatLoader.GetNumRunParams(relicId)]);
            if (_runValues.TryGetValue(relicId, out var recorded))
            {
                RelicStatsCache.AddValues(values, recorded);
            }
            return RelicStatsCache.FormatValues(format, values);
        }
    }
}
