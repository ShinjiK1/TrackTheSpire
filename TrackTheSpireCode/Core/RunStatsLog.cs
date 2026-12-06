using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Godot;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Runs.History;
using MegaCrit.Sts2.Core.Saves;

namespace TrackTheSpire.TrackTheSpireCode.Core
{
    // Per-room log of the current run's relic stats, persisted next to the game's own run save:
    // - saves/TrackTheSpire/current_run.stats.json is rewritten at each of the game's save checkpoints, so reloading
    //   rewinds our stats exactly as far as the game rewinds the run (e.g. quitting mid-combat replays that combat).
    // - saves/TrackTheSpire/history/{StartTime}.stats.json is written when the run ends, like the game's .run files.
    public static class RunStatsLog
    {
        private const string CurrentRunFileName = "current_run.stats.json";
        private const string CurrentMultiplayerRunFileName = "current_run_mp.stats.json";
        private const string HistoryDirName = "history";

        private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

        private static RunStatsFile? _run;
        private static bool _isMultiplayer;
        private static RunState? _state;
        // Lets stats go to the right record when an event combat finishes and the game goes back to the event room
        private static readonly Dictionary<AbstractRoom, RoomStatsRecord> _roomRecords = new(ReferenceEqualityComparer.Instance);
        private static RoomStatsRecord? _lastRecord;

        public static void StartRun(RunState? state, NetGameType netType, ulong playerId, long startTime, bool shouldSave)
        {
            EndSession();
            _state = state;
            RelicStatsCache.Reset();

            // Replays and tests set up runs too; only track runs the game itself saves
            if (!shouldSave || netType is not (NetGameType.Singleplayer or NetGameType.Host or NetGameType.Client))
            {
                return;
            }

            _isMultiplayer = netType.IsMultiplayer();
            var saved = TryRead(CurrentRunPath(_isMultiplayer));
            if (saved != null && saved.StartTime == startTime)
            {
                _run = saved;
                MigrateFromIndexes();
                TrimToHistory();
                _lastRecord = _run.Rooms.LastOrDefault();
                RelicStatsCache.Restore(_run);
                MainFile.Logger.Info($"Loaded stats for run {startTime} ({_run.Rooms.Count} rooms)");
            }
            else
            {
                _run = new RunStatsFile { StartTime = startTime, PlayerId = playerId, ModVersion = GetModVersion() };
            }
        }

        // Called when leaving a run without it ending (save & quit), so the in-memory log isn't reused afterwards
        public static void EndSession()
        {
            _run = null;
            _state = null;
            _roomRecords.Clear();
            _lastRecord = null;
        }

        public static void OnRoomPushed(RunState state, AbstractRoom room)
        {
            _state = state;
            if (_run == null || room is MapRoom)
            {
                return;
            }

            // Find the room by its indexes in the game's history, then record it numbered like the game (see RoomStatsRecord)
            int actIndex = state.CurrentActIndex;
            int floorIndex = -1;
            int roomIndex = -1;
            var history = state.MapPointHistory;
            if (actIndex < history.Count && history[actIndex].Count > 0)
            {
                floorIndex = history[actIndex].Count - 1;
                var rooms = history[actIndex][floorIndex].Rooms;
                roomIndex = rooms.Count - 1;
                // Reloading a finished event combat pushes its parent event after the combat's entry already exists,
                // so match the room instead of assuming it's the last entry
                for (int i = rooms.Count - 1; i >= 0; i--)
                {
                    if (rooms[i].RoomType == room.RoomType && rooms[i].ModelId == room.ModelId)
                    {
                        roomIndex = i;
                        break;
                    }
                }
            }

            int act = actIndex + 1;
            int floor = floorIndex == -1 ? 0 : FloorNumber(history, actIndex, floorIndex);
            int roomNumber = roomIndex + 1;

            // Reloading from a checkpoint taken inside this room (e.g. on the combat rewards screen) enters it again
            var record = _run.Rooms.FindLast(r => r.Act == act && r.Floor == floor && r.Room == roomNumber);
            if (record == null)
            {
                record = new RoomStatsRecord
                {
                    Act = act,
                    Floor = floor,
                    Room = roomNumber,
                    RoomType = room.RoomType.ToString(),
                    ModelId = room.ModelId?.ToString()
                };
                _run.Rooms.Add(record);
            }

            _roomRecords[room] = record;
            _lastRecord = record;
        }

        public static void RecordRunStats(string relicId, List<int> values)
        {
            if (_run == null)
            {
                return;
            }
            RelicStatsCache.AddValues(GetOrCreateRelicStats(relicId).Run, values);
        }

        public static void RecordCombatStats(string relicId, List<int> values)
        {
            if (_run == null)
            {
                return;
            }
            RelicStatsCache.AddValues(GetOrCreateRelicStats(relicId).Combat, values);
        }

        public static void SaveCheckpoint()
        {
            if (_run == null)
            {
                return;
            }

            try
            {
                Write(CurrentRunPath(_isMultiplayer), _run);
            }
            catch (Exception e)
            {
                MainFile.Logger.Warn($"Failed to save run stats: {e.Message}");
            }
        }

        public static void FinishRun(long startTime)
        {
            try
            {
                RunStatsFile? finished = null;
                string? currentPath = null;
                if (_run != null && _run.StartTime == startTime)
                {
                    finished = _run;
                    currentPath = CurrentRunPath(_isMultiplayer);
                }
                else
                {
                    // Abandoned from the main menu, so the run was never loaded and its stats are only on disk
                    foreach (string path in new[] { CurrentRunPath(false), CurrentRunPath(true) })
                    {
                        var saved = TryRead(path);
                        if (saved != null && saved.StartTime == startTime)
                        {
                            finished = saved;
                            currentPath = path;
                            break;
                        }
                    }
                }

                if (finished == null || currentPath == null)
                {
                    MainFile.Logger.Warn($"No tracked stats found for ended run {startTime}");
                    return;
                }

                Write(HistoryPath(startTime), finished);
                File.Delete(currentPath);
                MainFile.Logger.Info($"Saved stats history for run {startTime}");
            }
            catch (Exception e)
            {
                MainFile.Logger.Warn($"Failed to save run stats history: {e.Message}");
            }
            finally
            {
                // Don't let a later save recreate the current run file for a run that's over
                if (_run?.StartTime == startTime)
                {
                    EndSession();
                }
            }
        }

        private static RelicRoomStats GetOrCreateRelicStats(string relicId)
        {
            var record = CurrentRecord();
            if (!record.Relics.TryGetValue(relicId, out var stats))
            {
                stats = new RelicRoomStats();
                record.Relics[relicId] = stats;
            }
            return stats;
        }

        private static RoomStatsRecord CurrentRecord()
        {
            var room = _state?.CurrentRoom;
            if (room != null && _roomRecords.TryGetValue(room, out var record))
            {
                return record;
            }

            // Between rooms or on the map, stats belong to the room that was just left
            if (_lastRecord == null)
            {
                _lastRecord = new RoomStatsRecord
                {
                    Act = (_state?.CurrentActIndex ?? 0) + 1,
                    Floor = 0,
                    Room = 0,
                    RoomType = RoomType.Unassigned.ToString()
                };
                _run!.Rooms.Add(_lastRecord);
            }
            return _lastRecord;
        }

        // If our file was written but the game's save wasn't (e.g. a crash in between), drop rooms the game doesn't know about
        private static void TrimToHistory()
        {
            if (_run == null || _state == null)
            {
                return;
            }

            var history = _state.MapPointHistory;
            int removed = _run.Rooms.RemoveAll(r => r.Floor > 0 && !IsInHistory(history, r));
            if (removed > 0)
            {
                MainFile.Logger.Warn($"Dropped {removed} room(s) of stats that were ahead of the game's save");
            }
        }

        // Whether the game's history has the room a record is for
        private static bool IsInHistory(IReadOnlyList<IReadOnlyList<MapPointHistoryEntry>> history, RoomStatsRecord record)
        {
            int actIndex = record.Act - 1;
            if (actIndex < 0 || actIndex >= history.Count)
            {
                return false;
            }

            int floorIndex = record.Floor - FloorNumber(history, actIndex, 0);
            return floorIndex >= 0 && floorIndex < history[actIndex].Count &&
                   record.Room >= 1 && record.Room <= history[actIndex][floorIndex].Rooms.Count;
        }

        // The game's floor number for a map point: counted from 1 across the whole run, so act 2's first floor comes right
        // after act 1's last (RunState.TotalFloor, floor_added_to_deck in .run files, the run history screen)
        private static int FloorNumber(IReadOnlyList<IReadOnlyList<MapPointHistoryEntry>> history, int actIndex, int floorIndex)
        {
            return history.Take(actIndex).Sum(act => act.Count) + floorIndex + 1;
        }

        // Schema 1 files stored 0-based indexes into MapPointHistory, with -1 for the floor and room before the first map
        // point. A run saved in progress by an older version of the mod is renumbered when it's loaded, so its rooms still
        // match the game's on reload. Needs the loaded run's history, so it runs once StartRun has the run state.
        // Finished runs' history files are left as they were: only their relic totals are read (RunHistoryStats).
        private static void MigrateFromIndexes()
        {
            if (_run == null || _state == null || _run.SchemaVersion >= 2)
            {
                return;
            }

            var history = _state.MapPointHistory;
            foreach (var record in _run.Rooms)
            {
                // The floor number needs the old act index, so renumber the act last
                record.Floor = record.Floor < 0 ? 0 : FloorNumber(history, record.Act, record.Floor);
                record.Room += 1;
                record.Act += 1;
            }
            _run.SchemaVersion = RunStatsFile.CurrentSchemaVersion;
            MainFile.Logger.Info($"Renumbered {_run.Rooms.Count} room(s) of stats from schema 1 for run {_run.StartTime}");
        }

        // The current save profile's saves folder, which holds the game's history/ folder of .run files.
        // Only valid after the game has picked a save profile (SaveManager.InitProfileId)
        public static string ProfileSavesDir =>
            ProjectSettings.GlobalizePath(UserDataPathProvider.GetProfileScopedPath(SaveManager.Instance.CurrentProfileId, UserDataPathProvider.SavesDir));

        // The current save profile's TrackTheSpire folder
        public static string StatsDir => Path.Combine(ProfileSavesDir, MainFile.ModId);

        private static string CurrentRunPath(bool isMultiplayer) =>
            Path.Combine(StatsDir, isMultiplayer ? CurrentMultiplayerRunFileName : CurrentRunFileName);

        private static string HistoryPath(long startTime) => Path.Combine(StatsDir, HistoryDirName, $"{startTime}.stats.json");

        // A finished run's stats, or null if none were saved for it (e.g. it was played without the mod)
        public static RunStatsFile? ReadHistory(long startTime) => TryRead(HistoryPath(startTime));

        private static void Write(string path, RunStatsFile run)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            // Write to a temp file and swap it in, so a crash mid-write can't leave a half-written file
            string tempPath = path + ".tmp";
            File.WriteAllText(tempPath, JsonSerializer.Serialize(run, JsonOptions));
            File.Move(tempPath, path, overwrite: true);
        }

        private static RunStatsFile? TryRead(string path)
        {
            try
            {
                return File.Exists(path) ? JsonSerializer.Deserialize<RunStatsFile>(File.ReadAllText(path), JsonOptions) : null;
            }
            catch (Exception e)
            {
                MainFile.Logger.Warn($"Failed to read run stats file {path}: {e.Message}");
                return null;
            }
        }

        private static string GetModVersion()
        {
            return ModManager.GetLoadedMods().FirstOrDefault(m => m.manifest?.id == MainFile.ModId)?.manifest?.version ?? "";
        }
    }
}
