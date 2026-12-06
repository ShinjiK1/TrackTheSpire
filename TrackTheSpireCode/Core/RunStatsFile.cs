using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace TrackTheSpire.TrackTheSpireCode.Core
{
    // On-disk format of a run's tracked stats. One file per run, named and keyed by the game's StartTime so it can be
    // joined with the game's own history/{StartTime}.run file (which already has the deck, path, encounters and result).
    public class RunStatsFile
    {
        // 1: rooms stored 0-based indexes into MapPointHistory. 2: rooms are numbered the way the game numbers them.
        public const int CurrentSchemaVersion = 2;

        [JsonPropertyName("schema_version")]
        public int SchemaVersion { get; set; } = CurrentSchemaVersion;

        [JsonPropertyName("mod_version")]
        public string ModVersion { get; set; } = "";

        [JsonPropertyName("start_time")]
        public long StartTime { get; set; }

        [JsonPropertyName("player_id")]
        public ulong PlayerId { get; set; }

        [JsonPropertyName("rooms")]
        public List<RoomStatsRecord> Rooms { get; set; } = new();
    }

    // Stats gained while in one room, numbered the way the game numbers them. Act and Room count from 1. Floor is the game's
    // floor number, which counts from 1 across the whole run, so act 2's first floor comes right after act 1's last
    // (RunState.TotalFloor, floor_added_to_deck in .run files, the run history screen).
    // Floor and Room are 0 for stats gained before the run's first map point.
    public class RoomStatsRecord
    {
        [JsonPropertyName("act")]
        public int Act { get; set; }

        [JsonPropertyName("floor")]
        public int Floor { get; set; }

        [JsonPropertyName("room")]
        public int Room { get; set; }

        [JsonPropertyName("room_type")]
        public string RoomType { get; set; } = "";

        [JsonPropertyName("model_id")]
        public string? ModelId { get; set; }

        // Relic id -> values gained in this room
        [JsonPropertyName("relics")]
        public Dictionary<string, RelicRoomStats> Relics { get; set; } = new();
    }

    // Same layout as RelicStatData's runValues/combatValues, but only what was gained in one room
    public class RelicRoomStats
    {
        [JsonPropertyName("run")]
        public List<int> Run { get; set; } = new();

        [JsonPropertyName("combat")]
        public List<int> Combat { get; set; } = new();
    }
}
