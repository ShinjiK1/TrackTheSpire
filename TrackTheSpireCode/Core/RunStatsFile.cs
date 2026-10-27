using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace TrackTheSpire.TrackTheSpireCode.Core
{
    // On-disk format of a run's tracked stats. One file per run, named and keyed by the game's StartTime so it can be
    // joined with the game's own history/{StartTime}.run file (which already has the deck, path, encounters and result).
    public class RunStatsFile
    {
        public const int CurrentSchemaVersion = 1;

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

    // Stats gained while in one room. Act/Floor/Room are indices into the game's MapPointHistory[act][floor].Rooms[room];
    // Floor and Room are -1 for stats gained before the run's first map point.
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
