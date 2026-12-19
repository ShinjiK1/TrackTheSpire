using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Platform;
using MegaCrit.Sts2.Core.Runs;
using TrackTheSpire.TrackTheSpireCode.Core;
using System.Text.Json;


namespace TrackTheSpire.TrackTheSpireCode;


// testing many different functions to see what implementations might work for stat tracking, current file is very disorganized which I'll fix later

public class Stats
{
    public int Offered { get; set; } = 0;
    public int Picked { get; set; } = 0;
    public int Wins { get; set; } = 0;
    public int Losses { get; set; } = 0;

    public void Add(Stats other)
    {
        Offered += other.Offered;
        Picked += other.Picked;
        Wins += other.Wins;
        Losses += other.Losses;
    }
}

public class EncounterDamageStats
{
    // Damage and encounter counts, separated by character and run category.
    public CategorizedStats Categories { get; set; } = new CategorizedStats();

    // Death counts, separated by character and run category.
    public CategorizedStats Deaths { get; set; } = new CategorizedStats();
}

public static class RunExtract
{
    // The game's run history folder inside a profile's saves folder, holding one {StartTime}.run file per finished run
    private const string RunHistoryDirName = "history";

    private static readonly JsonWriterOptions JsonOptions = new() { Indented = true };

    // Every stat is counted separately for each character and kind of run (see CategorizedStats), so the hover tips can show
    // any category
    private static Dictionary<String, (CategorizedStats Stats, CardRarity Rarity)> _cards = new Dictionary<String, (CategorizedStats Stats, CardRarity Rarity)>();
    private static Dictionary<String, CategorizedStats> _relics = new Dictionary<String, CategorizedStats>();
    // Event id -> the stats of each of its options that's been picked, by the option's title key
    private static Dictionary<String, Dictionary<String, CategorizedStats>> _events = new Dictionary<String, Dictionary<String, CategorizedStats>>();
    private static Dictionary<String, CategorizedStats> _ancientChoices = new Dictionary<String, CategorizedStats>();
    // Encounter ID -> damage statistics for each character and run category
    private static Dictionary<String, EncounterDamageStats> _encounters = new Dictionary<String, EncounterDamageStats>();
    // Character id -> the local player's runs on it (Picked), and their wins and losses
    private static Dictionary<String, CategorizedStats> _characters = new Dictionary<String, CategorizedStats>();
    // Starter card id -> the character whose starting deck it's in (see StarterCardStats)
    private static Dictionary<String, String> _starterCards = new Dictionary<String, String>();
    // Start times of the runs counted so far, so a run is never counted twice
    private static HashSet<long> _countedRuns = new HashSet<long>();
    // This machine's player id on each platform, looked up once (see LocalPlayer)
    private static Dictionary<PlatformType, ulong?> _localPlayerIds = new Dictionary<PlatformType, ulong?>();

    // What the stats need from one run file. Only the local player's choices, deck and relics are counted: the player
    // playing on this machine, which in multiplayer is one of several players in the file. Character is that player's
    // character id, e.g. "CHARACTER.IRONCLAD".
    private readonly record struct RunInfo(JsonElement Root, RunKind Kind, string Character, bool Won, ulong LocalPlayerId, JsonElement LocalPlayer);

    // Clears every stat, so they can be rebuilt from a different save profile's runs
    public static void Reset()
    {
        _cards.Clear();
        _relics.Clear();
        _events.Clear();
        _ancientChoices.Clear();
        _characters.Clear();
        _encounters.Clear();
        _starterCards.Clear();
        _localPlayerIds.Clear();
        _countedRuns.Clear();
    }

    // Parses every finished run in the current save profile's run history, then writes the stats as JSON files into that
    // profile's TrackTheSpire folder (next to the relic stats history folder).
    // Must run after the game picks a save profile and after Reset + the Populate methods (see InitializationPatch).
    public static void Extract()
    {
        string historyPath = Path.Combine(RunStatsLog.ProfileSavesDir, RunHistoryDirName);

        if (Directory.Exists(historyPath))
        {
            string[] runFiles = Directory.GetFiles(historyPath, "*.run"); // store this profile's run files

            foreach (string runFile in runFiles)
            {
                try
                {
                    using JsonDocument document = JsonDocument.Parse(File.ReadAllText(runFile));
                    CountRun(document.RootElement);
                }
                catch (Exception e)
                {
                    // One unreadable run shouldn't lose the stats from every other run
                    MainFile.Logger.Warn($"Skipped run file {Path.GetFileName(runFile)} in the pick rate stats: {e.Message}");
                }
            }
        }
        UpdateStats();
    }

    // Adds a run that just ended to the stats, like the relic stats are saved when a run ends, so the hover tips and stats
    // files include it without restarting the game. Called with the run history the game is saving, as the same JSON it
    // writes to the run's .run file (see RunHistorySavedPatch).
    public static void AddFinishedRun(string runJson)
    {
        using JsonDocument document = JsonDocument.Parse(runJson);
        if (CountRun(document.RootElement))
        {
            UpdateStats();
        }
    }

    // Adds one finished run's counts to every stat, unless that run (by its start time, which names its .run file) was
    // already counted. Returns whether it was counted.
    private static bool CountRun(JsonElement root)
    {
        if (!_countedRuns.Add(root.GetProperty("start_time").GetInt64()))
        {
            return false;
        }

        RunInfo run = ReadRunInfo(root);
        CharacterStats(run);
        CardStats(run);
        RelicStats(run);
        EventStats(run);
        AncientStats(run);
        MainFile.Logger.Warn("Starting EncounterStats");

        EncounterStats(run);

        MainFile.Logger.Warn("Finished EncounterStats");
        return true;
    }

    // Recomputes the stats that are copied from others (they overwrite, so this can run after every added run), then
    // rewrites the stats files
    private static void UpdateStats()
    {
        AncientCardStats();
        StarterCardStats();

        Directory.CreateDirectory(RunStatsLog.StatsDir);
        WriteStatsFiles();
    }

private static string StatsFilePath(string fileName) => Path.Combine(RunStatsLog.StatsDir, fileName);

// The kind of run a .run file is, and its local player. Categorized from the same fields as the current run (RunKind.Of).
private static RunInfo ReadRunInfo(JsonElement root)
{
    JsonElement players = root.GetProperty("players");

    GameMode gameMode = Enum.TryParse(root.GetProperty("game_mode").GetString(), ignoreCase: true, out GameMode mode) ? mode : GameMode.None;
    // Older run files leave is_custom_game out
    bool isCustomGame = root.TryGetProperty("is_custom_game", out JsonElement custom) && custom.GetBoolean();
    int ascension = root.GetProperty("ascension").GetInt32();
    RunKind kind = new RunKind(players.GetArrayLength() > 1, RunKind.ModeOf(gameMode, isCustomGame, ascension));

    JsonElement localPlayer = LocalPlayer(root, players);
    string character = localPlayer.GetProperty("character").GetString() ?? throw new InvalidDataException("The local player has no character");
    return new RunInfo(root, kind, character, root.GetProperty("win").GetBoolean(), localPlayer.GetProperty("id").GetUInt64(), localPlayer);
}

// The player on this machine: the only player in singleplayer. In multiplayer it's found the way the run history screen
// finds it (NRunHistory), which also falls back to the first player if this machine's player isn't in the run.
private static JsonElement LocalPlayer(JsonElement root, JsonElement players)
{
    if (players.GetArrayLength() > 1 &&
        Enum.TryParse(root.GetProperty("platform_type").GetString(), ignoreCase: true, out PlatformType platform) &&
        LocalPlayerId(platform) is ulong localId)
    {
        foreach (JsonElement player in players.EnumerateArray())
        {
            if (player.GetProperty("id").GetUInt64() == localId)
            {
                return player;
            }
        }
    }

    return players[0];
}

private static ulong? LocalPlayerId(PlatformType platform)
{
    if (!_localPlayerIds.TryGetValue(platform, out ulong? id))
    {
        try
        {
            id = PlatformUtil.GetLocalPlayerId(platform);
        }
        catch (Exception e)
        {
            MainFile.Logger.Warn($"Couldn't get this machine's {platform} player id, so multiplayer runs use their first player's stats: {e.Message}");
            id = null;
        }
        _localPlayerIds[platform] = id;
    }
    return id;
}

// The local player's entry in a map point's player_stats, which has one entry per player
private static bool TryGetLocalPlayerStats(JsonElement mapPoint, RunInfo run, out JsonElement playerStats)
{
    if (mapPoint.TryGetProperty("player_stats", out JsonElement allPlayerStats))
    {
        foreach (JsonElement stats in allPlayerStats.EnumerateArray())
        {
            if (stats.TryGetProperty("player_id", out JsonElement playerId) && playerId.GetUInt64() == run.LocalPlayerId)
            {
                playerStats = stats;
                return true;
            }
        }
    }

    playerStats = default;
    return false;
}

// Fills up card dictionary with every non-starter/curse cards
public static void CardPopulate()
{

    foreach (CardModel card in ModelDb.AllCards)
    {
        _cards.Add(card.Id.ToString(), (new CategorizedStats(), card.Rarity));
    }

}

// Fills the encounter dictionary with every encounter in the game
public static void EncounterPopulate()
{
    foreach (var model in ModelDb.All)
    {
        if (model is not EncounterModel encounter)
        {
            continue;
        }

        string encounterId = encounter.Id.ToString();

        _encounters.TryAdd(encounterId, new EncounterDamageStats());
    }
}

// Parses through individual run file and updates card dictionary if a card is offered/picked and if the run was won after a card was picked.
// Cards gained as copies of deck cards (Reflections' Shatter, the Clone enchantment's rest site option, Bing Bong) or as a
// stolen card given back (Thieving Hopper) aren't picks, so they're left out (see GetIgnoredGain).
private static void CardStats(RunInfo run)
{
    JsonElement history = run.Root.GetProperty("map_point_history");
    bool hasBingBong = HasRelic(run.LocalPlayer, "RELIC.BING_BONG");

    // The ignored copies by the floor they were added on, so they can be left out of the final deck too (see
    // IsIgnoredDuplicate), and every other card gained, which may be the original a copy was made from
    HashSet<(string Card, int Floor)> duplicatesGained = new HashSet<(string Card, int Floor)>();
    HashSet<(string Card, int Floor)> othersGained = new HashSet<(string Card, int Floor)>();

    // The game's floor number: map points counted across the whole run, like floor_added_to_deck
    int floor = 0;

    // Process card offers and picks
    foreach (JsonElement act in history.EnumerateArray())
    {
        foreach (JsonElement mapPoint in act.EnumerateArray())
        {
            floor++;

            if (mapPoint.GetProperty("map_point_type").GetString() == "shop")
            {
                continue;
            }

            if (!TryGetLocalPlayerStats(mapPoint, run, out JsonElement player))
            {
                continue;
            }

            bool shatter = HasEventChoice(player, "REFLECTIONS.pages.INITIAL.options.SHATTER");
            bool cloneRestSite = HasRestSiteChoice(player, "CLONE");
            bool thievingHopper = HasEncounter(mapPoint, "ENCOUNTER.THIEVING_HOPPER");

            // Track cards already counted as offered at this map point
            HashSet<string> offeredCards = new HashSet<string>();

            // Count cards offered through card choices
            if (player.TryGetProperty("card_choices", out JsonElement cardChoices))
            {
                foreach (JsonElement choice in cardChoices.EnumerateArray())
                {
                    string? cardId = choice
                        .GetProperty("card")
                        .GetProperty("id")
                        .GetString();

                    if (cardId != null && _cards.TryGetValue(cardId, out var cardData))
                    {

                        cardData.Stats[run.Character, run.Kind].Offered++;
                        offeredCards.Add(cardId);
                    }
                }
            }

            // Count cards gained
            if (player.TryGetProperty("cards_gained", out JsonElement cardsGained))
            {
                foreach (JsonElement card in cardsGained.EnumerateArray())
                {
                    string? cardId = card.GetProperty("id").GetString();

                    if (cardId == null)
                    {
                        continue;
                    }

                    IgnoredGain ignored = GetIgnoredGain(card, floor, shatter, cloneRestSite, thievingHopper, hasBingBong);
                    if (ignored == IgnoredGain.Duplicate)
                    {
                        duplicatesGained.Add((cardId, floor));
                        continue;
                    }

                    othersGained.Add((cardId, floor));
                    if (ignored == IgnoredGain.ReturnedStolenCard)
                    {
                        continue;
                    }

                    if (_cards.TryGetValue(cardId, out var cardData))
                    {
                        // Only increment Offered if it wasn't already counted
                        if (offeredCards.Add(cardId))
                        {
                            cardData.Stats[run.Character, run.Kind].Offered++;
                        }

                        cardData.Stats[run.Character, run.Kind].Picked++;
                    }
                }
            }
        }
    }

    // Process final deck for wins and losses
    if (!run.LocalPlayer.TryGetProperty("deck", out JsonElement deck))
    {
        return;
    }

    HashSet<string> cardsInDeck = new HashSet<string>();

    foreach (JsonElement card in deck.EnumerateArray())
    {
        string? cardId = card.GetProperty("id").GetString();

        if (cardId == null)
        {
            continue;
        }

        if (IsIgnoredDuplicate(card, cardId, duplicatesGained, othersGained))
        {
            continue;
        }

        // Only count each card ID once per run
        if (!cardsInDeck.Add(cardId))
        {
            continue;
        }

        if (_cards.TryGetValue(cardId, out var cardData))
        {
            if (run.Won)
            {
                cardData.Stats[run.Character, run.Kind].Wins++;
            }
            else
            {
                cardData.Stats[run.Character, run.Kind].Losses++;
            }
        }
    }
}

// Why a gained card isn't counted as a pick
private enum IgnoredGain
{
    None,
    // A copy of a card already in the deck
    Duplicate,
    // A card Thieving Hopper stole, given back after the fight. It's the original card, so it still counts in the final deck.
    ReturnedStolenCard
}

// Copies and stolen cards are the only gains that already have a floor_added_to_deck: the game records a gained card
// before setting its floor (CardPileCmd.Add), and a copy keeps the floor of the card it was copied from (RunState.CloneCard)
private static IgnoredGain GetIgnoredGain(JsonElement card, int floor, bool shatter, bool cloneRestSite, bool thievingHopper, bool hasBingBong)
{
    if (!card.TryGetProperty("floor_added_to_deck", out JsonElement addedOn))
    {
        return IgnoredGain.None;
    }

    if (thievingHopper)
    {
        return IgnoredGain.ReturnedStolenCard;
    }

    if (shatter || cloneRestSite)
    {
        return IgnoredGain.Duplicate;
    }

    // Bing Bong copies each card as it's added, after the card gets this floor. Other copies of earlier cards
    // (e.g. Dolly's Mirror) are still counted.
    if (hasBingBong && addedOn.GetInt32() == floor)
    {
        return IgnoredGain.Duplicate;
    }

    return IgnoredGain.None;
}

// Whether a card in the final deck is one of the ignored copies: one was added on its floor and no other card with its id
// was. A copy can't be told apart from its original, so if both were added on the same floor (Bing Bong) it counts.
private static bool IsIgnoredDuplicate(JsonElement card, string cardId, HashSet<(string Card, int Floor)> duplicatesGained, HashSet<(string Card, int Floor)> othersGained)
{
    if (!card.TryGetProperty("floor_added_to_deck", out JsonElement addedOn))
    {
        return false;
    }

    int floor = addedOn.GetInt32();
    return duplicatesGained.Contains((cardId, floor)) && !othersGained.Contains((cardId, floor));
}

private static bool HasRelic(JsonElement player, string relicId)
{
    return player.TryGetProperty("relics", out JsonElement relics) &&
           relics.EnumerateArray().Any(relic => relic.GetProperty("id").GetString() == relicId);
}

// Whether the player picked an event option, by the start of its title key
private static bool HasEventChoice(JsonElement player, string optionKey)
{
    return player.TryGetProperty("event_choices", out JsonElement eventChoices) &&
           eventChoices.EnumerateArray().Any(choice =>
               choice.TryGetProperty("title", out JsonElement title) &&
               title.TryGetProperty("key", out JsonElement key) &&
               key.GetString()?.StartsWith(optionKey) == true);
}

private static bool HasRestSiteChoice(JsonElement player, string optionId)
{
    return player.TryGetProperty("rest_site_choices", out JsonElement choices) &&
           choices.ValueKind == JsonValueKind.Array &&
           choices.EnumerateArray().Any(choice => choice.GetString() == optionId);
}

// Whether a map point's fight was an encounter, by the start of its id
private static bool HasEncounter(JsonElement mapPoint, string encounterId)
{
    return mapPoint.TryGetProperty("rooms", out JsonElement rooms) &&
           rooms.EnumerateArray().Any(room =>
               room.TryGetProperty("model_id", out JsonElement modelId) &&
               modelId.GetString()?.StartsWith(encounterId) == true);
}

// Fills up character dictionary with every character, and the starter card dictionary with their starting decks
public static void CharacterPopulate()
{
    foreach (CharacterModel character in ModelDb.AllCharacters)
    {
        string characterId = character.Id.ToString();
        _characters.Add(characterId, new CategorizedStats());

        foreach (CardModel card in character.StartingDeck)
        {
            _starterCards.TryAdd(card.Id.ToString(), characterId);
        }
    }
}

// Counts the run on the local player's character, and whether it was won
private static void CharacterStats(RunInfo run)
{
    if (!_characters.TryGetValue(run.Character, out CategorizedStats? characterStats))
    {
        characterStats = new CategorizedStats();
        _characters.Add(run.Character, characterStats);
    }

    Stats stats = characterStats[run.Character, run.Kind];
    // Characters aren't offered to pick from, so every run on one counts as both (a 100% pick rate for its starter cards)
    stats.Offered++;
    stats.Picked++;

    if (run.Won)
    {
        stats.Wins++;
    }
    else
    {
        stats.Losses++;
    }
}

// Starter cards aren't picked, every run on their character starts with them, so their stats are the character's: picked
// in every run on it (a 100% pick rate), with the character's win rate. They have no stats for other characters.
private static void StarterCardStats()
{
    foreach (var (cardId, characterId) in _starterCards)
    {
        if (!_cards.TryGetValue(cardId, out var cardData) || !_characters.TryGetValue(characterId, out CategorizedStats? characterStats))
        {
            continue;
        }

        cardData.Stats.CopyFrom(characterStats);
    }
}

// Given a character id (e.g. "CHARACTER.IRONCLAD") return its winrate in a category, formatted for a hover tip
public static string GetFormattedCharacterStats(string characterId, StatCategory category)
{
    // These are already only this character's runs, so filtering by character would change nothing but the tip's first line
    category = category with { Character = null };
    Stats stats = _characters.TryGetValue(characterId, out CategorizedStats? characterStats) ? characterStats.Sum(category) : new Stats();
    return FormatCategory(category) + FormatRate("Win rate", stats.Wins, stats.Wins + stats.Losses);
}

// Cards that only come from an ancient's choice, so they're offered and picked whenever that choice is
private static readonly (string Card, string AncientChoice)[] _ancientCards =
{
    // Neow Cards
    ("CARD.NEOWS_FURY", "NEOWS_TORMENT.title"),
    ("CARD.ABUNDANCE", "DOWSING_ROD.title"),

    // Archaic Tooth Cards
    ("CARD.DIVINE_SHOT", "ARCHAIC_TOOTH.title_CHARACTER.FOOL"),
    ("CARD.QUADCAST", "ARCHAIC_TOOTH.title_CHARACTER.DEFECT"),
    ("CARD.SUPPRESS", "ARCHAIC_TOOTH.title_CHARACTER.SILENT"),
    ("CARD.BREAK", "ARCHAIC_TOOTH.title_CHARACTER.IRONCLAD"),
    ("CARD.METEOR_SHOWER", "ARCHAIC_TOOTH.title_CHARACTER.REGENT"),
    ("CARD.PROTECTOR", "ARCHAIC_TOOTH.title_CHARACTER.NECROBINDER"),

    // Dharv Cards
    ("CARD.LOST_LUTE", "DUSTY_TOME.title_CHARACTER.FOOL"),
    ("CARD.BIASED_COGNITION", "DUSTY_TOME.title_CHARACTER.DEFECT"),
    ("CARD.FORBIDDEN_GRIMOIRE", "DUSTY_TOME.title_CHARACTER.NECROBINDER"),
    ("CARD.THE_SEALED_THRONE", "DUSTY_TOME.title_CHARACTER.REGENT"),
    ("CARD.WRAITH_FORM", "DUSTY_TOME.title_CHARACTER.SILENT"),
    ("CARD.CORRUPTION", "DUSTY_TOME.title_CHARACTER.IRONCLAD"),

    // Tezcatara Card
    ("CARD.BRIGHTEST_FLAME", "STORYBOOK.title"),

    // Pael Card
    ("CARD.RELAX", "PAELS_HORN.title"),

    // Vakuu Cards
    ("CARD.WISH", "SERE_TALON.title"),
    ("CARD.APPARITION", "DISTINGUISHED_CAPE.title"),

    // Nonupeipe Card
    ("CARD.APOTHEOSIS", "JEWELRY_BOX.title"),

    // Tanx Cards
    ("CARD.MAUL", "CLAWS.title"),
    ("CARD.WHISTLE", "TANXS_WHISTLE.title"),
};

private static void AncientCardStats()
{
    foreach (var (card, ancientChoice) in _ancientCards)
    {
        if (!_cards.TryGetValue(card, out var cardData) || !_ancientChoices.TryGetValue(ancientChoice, out CategorizedStats? choiceStats))
        {
            continue;
        }

        foreach (string character in cardData.Stats.Characters.Union(choiceStats.Characters).ToList())
        {
            foreach (RunKind kind in RunKind.AllKinds)
            {
                // Summed rather than read directly, since that would add the character to the choice's own stats
                Stats choice = choiceStats.Sum(new StatCategory(kind.Multiplayer, kind.Mode, character));
                cardData.Stats[character, kind].Offered = choice.Offered;
                cardData.Stats[character, kind].Picked = choice.Picked;
            }
        }
    }
}

// Given a card return its pickrate and winrate in a category, formatted for a hover tip
public static string GetFormattedCardStats(CardModel card, StatCategory category)
{
    // Cards with no data show N/A, since the rates have no samples
    Stats stats = _cards.TryGetValue(card.Id.ToString(), out var cardData) ? cardData.Stats.Sum(category) : new Stats();
    return FormatCategory(category) + FormatPickAndWinRates(stats.Picked, stats.Offered, stats.Wins, stats.Wins + stats.Losses);
}

// The category a hover tip's stats are from, as its first line, e.g. "[A0-A8 singleplayer]"
private static string FormatCategory(StatCategory category)
{
    return $"[{category.Label}]".EscapeBbcodeTags() + "\n";
}

// Formats a pick rate and a win rate for a hover tip, one stat per line
private static string FormatPickAndWinRates(int picked, int offered, int wins, int pickedRuns)
{
    return FormatRate("Pick rate", picked, offered) + "\n" + FormatRate("Win rate", wins, pickedRuns);
}

// Formats one rate for a hover tip as "Label: X% (count/total)", with N/A instead of a percentage when there are no samples
private static string FormatRate(string label, int count, int total)
{
    string rate = total > 0 ? $"{100.0 * count / total:F0}%" : "N/A";
    return $"{label}: [blue]{rate}[/blue] ({count}/{total})";
}

// Fills up card dictionary with every relic
public static void RelicPopulate()
{
    foreach (RelicModel relic in ModelDb.AllRelics)
    {
        _relics.Add(relic.Id.ToString(), new CategorizedStats());
    }

}

// Parses through individual run file and updates relic dictionary with the relics the local player ended the run with
private static void RelicStats(RunInfo run)
{
    if (!run.LocalPlayer.TryGetProperty("relics", out JsonElement relics))
    {
        return;
    }

    foreach (JsonElement relic in relics.EnumerateArray())
    {
        string? relicId = relic.GetProperty("id").GetString();

        if (relicId == null)
        {
            continue;
        }

        if (!_relics.TryGetValue(relicId, out CategorizedStats? relicStats))
        {
            relicStats = new CategorizedStats();
            _relics.Add(relicId, relicStats);
        }

        Stats stats = relicStats[run.Character, run.Kind];
        stats.Picked++;

        if (run.Won)
        {
            stats.Wins++;
        }
        else
        {
            stats.Losses++;
        }
    }
}

// Given a relic return its winrate in a category, formatted for a hover tip
public static string GetFormattedRelicStats(RelicModel relic, StatCategory category)
{
    Stats stats = _relics.TryGetValue(relic.Id.ToString(), out CategorizedStats? relicStats) ? relicStats.Sum(category) : new Stats();
    return FormatCategory(category) + FormatRate("Win rate", stats.Wins, stats.Wins + stats.Losses);
}

// Fills up event dictionary with every event
public static void EventPopulate()
{

    foreach (EventModel eve in ModelDb.AllEvents)
    {
            _events.Add(eve.Id.ToString(), new Dictionary<String, CategorizedStats>());
    }
}

    // Parse through individual run file and tracks event choices
    // if the event choice is not in the dictionary it's added
    // if it is, it's stats are updated
    private static void EventStats(RunInfo run)
    {
        JsonElement history = run.Root.GetProperty("map_point_history");


        foreach (JsonElement act in history.EnumerateArray())
        {
            foreach (JsonElement mapPoint in act.EnumerateArray())
            {
                if (!TryGetLocalPlayerStats(mapPoint, run, out JsonElement player))
                {
                    continue;
                }

                if (!player.TryGetProperty("event_choices", out JsonElement eventChoices))
                {
                    continue;
                }

                foreach (JsonElement choice in eventChoices.EnumerateArray())
                {
                    if (!choice.TryGetProperty("title", out JsonElement title))
                    {
                        continue;
                    }

                    if (!title.TryGetProperty("table", out JsonElement table) ||
                        table.GetString() != "events")
                    {
                        continue;
                    }

                    if (!title.TryGetProperty("key", out JsonElement keyElement))
                    {
                        continue;
                    }

                    string? option = keyElement.GetString();

                    if (string.IsNullOrEmpty(option))
                    {
                        continue;
                    }

                    int period = option.IndexOf('.');

                    if (period == -1)
                    {
                        continue;
                    }

                    string eventChoice = "EVENT." + option.Substring(0, period);

                    if (_events.TryGetValue(eventChoice, out var options))
                    {
                        if (!options.TryGetValue(option, out CategorizedStats? optionStats))
                        {
                            optionStats = new CategorizedStats();
                            options.Add(option, optionStats);
                        }

                        Stats stats = optionStats[run.Character, run.Kind];
                        stats.Picked++;

                        if (run.Won)
                        {
                            stats.Wins++;
                        }
                        else
                        {
                            stats.Losses++;
                        }
                    }
                }
            }
        }
    }

// Given an event option return how many times it could have been picked in a category: the number of times the event
// was encountered (the picks of its initial options), or for Colossal Flower's deeper pages the number of picks made on
// that page
private static int EventPickTotal(string eventName, Dictionary<String, CategorizedStats> options, String choice, StatCategory category)
{
    bool deeperFlowerPage = eventName == "EVENT.COLOSSAL_FLOWER" && !choice.Contains("INITIAL");
    int total = 0;

    foreach (var (option, optionStats) in options)
    {
        if (deeperFlowerPage ? IsSameColossalFlowerPage(option, choice) : option.Contains("INITIAL"))
        {
            total += optionStats.Sum(category).Picked;
        }
    }

    return total;
}

private static bool IsSameColossalFlowerPage(String option, String choice)
{
    return (option.Contains("pages.REACH_DEEPER_1") && choice.Contains("pages.REACH_DEEPER_1")) ||
           (option.Contains("pages.REACH_DEEPER_2") && choice.Contains("pages.REACH_DEEPER_2"));
}

// Given an event option's title key as the run history saves it (e.g. "SUNKEN_STATUE.pages.INITIAL.options.GRAB_SWORD.title"),
// return its pickrate and winrate in a category, formatted for a hover tip
public static string GetFormattedEventStats(string option, StatCategory category)
{
    Stats stats = new Stats();
    int total = 0;

    // The same event EventStats files the option under
    int period = option.IndexOf('.');
    string eventName = period == -1 ? "" : "EVENT." + option.Substring(0, period);

    if (_events.TryGetValue(eventName, out var options))
    {
        total = EventPickTotal(eventName, options, option, category);

        // Options that were never picked aren't in the dictionary yet
        if (options.TryGetValue(option, out CategorizedStats? optionStats))
        {
            stats = optionStats.Sum(category);
        }
    }

    return FormatCategory(category) + FormatPickAndWinRates(stats.Picked, total, stats.Wins, stats.Wins + stats.Losses);
}

private static HashSet<string> _characterSpecificAncients = new HashSet<string>
{
    "ARCHAIC_TOOTH",
    "DUSTY_TOME",
    "TOUCH_OF_OROBAS"
};

// The ancient dictionary key for an option's title key: options whose reward depends on the character are tracked per
// character (e.g. "ARCHAIC_TOOTH.title_CHARACTER.IRONCLAD"), even when the tips don't filter by character
private static string AncientChoiceKey(string choiceId, string? character)
{
    return _characterSpecificAncients.Any(choiceId.Contains) && character != null
        ? $"{choiceId}_{character}"
        : choiceId;
}

private static void AncientStats(RunInfo run)
{
    JsonElement history = run.Root.GetProperty("map_point_history");

    foreach (JsonElement act in history.EnumerateArray())
    {
        foreach (JsonElement mapPoint in act.EnumerateArray())
        {
            if (mapPoint.GetProperty("map_point_type").GetString() != "ancient")
            {
                continue;
            }

            if (!TryGetLocalPlayerStats(mapPoint, run, out JsonElement player))
            {
                continue;
            }

            if (!player.TryGetProperty("ancient_choice", out JsonElement ancientChoices))
            {
                continue;
            }

            foreach (JsonElement choice in ancientChoices.EnumerateArray())
            {
                string? choiceId = choice.GetProperty("title").GetProperty("key").GetString();

                if (choiceId == null)
                {
                    continue;
                }

                string dictionaryKey = AncientChoiceKey(choiceId, run.Character);

                if (!_ancientChoices.TryGetValue(dictionaryKey, out CategorizedStats? choiceStats))
                {
                    choiceStats = new CategorizedStats();
                    _ancientChoices.Add(dictionaryKey, choiceStats);
                }

                Stats stats = choiceStats[run.Character, run.Kind];
                stats.Offered++;

                bool wasChosen = choice.GetProperty("was_chosen").GetBoolean();

                if (wasChosen)
                {
                    stats.Picked++;

                    if (run.Won)
                    {
                        stats.Wins++;
                    }
                    else
                    {
                        stats.Losses++;
                    }
                }
            }
        }
    }
}

// Given an ancient option's title key and the character choosing it (e.g. "CHARACTER.IRONCLAD"), return its pickrate and
// winrate in a category, formatted for a hover tip
public static string GetFormattedAncientStats(string choiceId, string? character, StatCategory category)
{
    Stats stats = _ancientChoices.TryGetValue(AncientChoiceKey(choiceId, character), out CategorizedStats? choiceStats) ? choiceStats.Sum(category) : new Stats();
    return FormatCategory(category) + FormatPickAndWinRates(stats.Picked, stats.Offered, stats.Wins, stats.Wins + stats.Losses);
}

// Parses each run and tracks damage taken for every encounter type
private static void EncounterStats(RunInfo run)
{
    // Check whether the player died to an encounter.
    if (run.Root.TryGetProperty(
            "killed_by_encounter",
            out JsonElement killedByElement))
    {
        string? killedBy = killedByElement.GetString();

        if (!string.IsNullOrEmpty(killedBy) &&
            killedBy != "NONE.NONE")
        {
            // Create an entry if this encounter hasn't been recorded.
            if (!_encounters.TryGetValue(
                    killedBy,
                    out EncounterDamageStats? killedEncounter))
            {
                killedEncounter = new EncounterDamageStats();
                _encounters.Add(killedBy, killedEncounter);
            }

            // Increment the death count for this character and run category.
            Stats deathStats = killedEncounter.Deaths[run.Character, run.Kind];
            deathStats.Picked++;
        }
    }

    // Process the encounter history to calculate damage and encounter counts.
    if (!run.Root.TryGetProperty(
            "map_point_history",
            out JsonElement history))
    {
        return;
    }

    foreach (JsonElement act in history.EnumerateArray())
    {
        foreach (JsonElement mapPoint in act.EnumerateArray())
        {
            // Find the encounter associated with this map point.
            if (!TryGetEncounterId(mapPoint, out string encounterId))
            {
                continue;
            }

            // Get the local player's statistics for this map point.
            if (!TryGetLocalPlayerStats(mapPoint, run, out JsonElement player))
            {
                continue;
            }

            // Get the amount of damage taken during this encounter.
            if (!player.TryGetProperty("damage_taken", out JsonElement damageElement) ||
                !damageElement.TryGetInt32(out int damageTaken))
            {
                continue;
            }

            // Create an entry if this encounter hasn't been recorded before.
            if (!_encounters.TryGetValue(
                    encounterId,
                    out EncounterDamageStats? encounterStats))
            {
                encounterStats = new EncounterDamageStats();
                _encounters.Add(encounterId, encounterStats);
            }

            // Get statistics for this character and run category.
            Stats stats = encounterStats.Categories[run.Character, run.Kind];

            // Add damage and increment the encounter count.
            stats.Offered += damageTaken;
            stats.Picked++;
        }
    }
}

// Gets the encounter ID associated with a map point
private static bool TryGetEncounterId(JsonElement mapPoint, out string encounterId)
{
    if (mapPoint.TryGetProperty("rooms", out JsonElement rooms))
    {
        foreach (JsonElement room in rooms.EnumerateArray())
        {
            if (!room.TryGetProperty("model_id", out JsonElement modelId))
            {
                continue;
            }

            string? id = modelId.GetString();

            // Encounter IDs begin with ENCOUNTER.
            if (!string.IsNullOrEmpty(id) &&
                id.StartsWith("ENCOUNTER.", StringComparison.Ordinal))
            {
                encounterId = id;
                return true;
            }
        }
    }

    encounterId = string.Empty;
    return false;
}


public static string GetFormattedEncounterStats(
    string encounterId,
    StatCategory category)
{
    if (!_encounters.TryGetValue(
            encounterId,
            out EncounterDamageStats? encounterStats))
    {
        return FormatCategory(category) +
               "Average damage taken: N/A\n" +
               "Mortality rate: N/A";
    }

    // Get the encounter and death statistics for the selected category.
    Stats stats = encounterStats.Categories.Sum(category);
    Stats deaths = encounterStats.Deaths.Sum(category);

    int encounterCount = stats.Picked;
    int totalDamage = stats.Offered;
    int deathCount = deaths.Picked;

    // Calculate average damage.
    string averageDamage = encounterCount > 0
        ? $"{(double)totalDamage / encounterCount:F2}"
        : "N/A";

    // Calculate mortality rate.
    string mortalityRate = encounterCount > 0
        ? $"{(double)deathCount / encounterCount * 100:F2}%"
        : "N/A";

    return FormatCategory(category) +
           $"Average damage taken: [blue]{averageDamage}[/blue]\n" +
           $"Mortality rate: [blue]{mortalityRate}[/blue]";
}


// Writes every stat to card_stats.json, relic_stats.json, event_stats.json, ancient_stats.json and character_stats.json, each item's stats
// sectioned by game mode and character (see WriteItem). Rates go from 0 to 1, and are null when there are no samples.
private static void WriteStatsFiles()
{
    WriteJson("card_stats.json", writer =>
    {
        foreach (var (cardId, cardData) in _cards)
        {
            WriteItem(writer, cardId, cardData.Stats.Characters, cardData.Stats.Sum, hasPicks: true);
        }
    });

    // Relics aren't offered to pick from here, they only count the runs that ended with them
    WriteJson("relic_stats.json", writer =>
    {
        foreach (var (relicId, relicStats) in _relics)
        {
            WriteItem(writer, relicId, relicStats.Characters, relicStats.Sum, hasPicks: false);
        }
    });

    // Grouped by event, with each picked option's stats
    WriteJson("event_stats.json", writer =>
    {
        foreach (var (eventName, options) in _events)
        {
            // Every character that's been to the event, so options a character never picked still show how often they could have
            List<string> characters = options.Values.SelectMany(optionStats => optionStats.Characters).Distinct().ToList();

            writer.WriteStartObject(eventName);
            foreach (var (option, optionStats) in options)
            {
                WriteItem(writer, option, characters, category =>
                {
                    // Sum returns a new Stats, so this doesn't change the stored counts
                    Stats stats = optionStats.Sum(category);
                    stats.Offered = EventPickTotal(eventName, options, option, category);
                    return stats;
                }, hasPicks: true);
            }
            writer.WriteEndObject();
        }
    });

    WriteJson("ancient_stats.json", writer =>
    {
        foreach (var (choiceKey, choiceStats) in _ancientChoices)
        {
            WriteItem(writer, choiceKey, choiceStats.Characters, choiceStats.Sum, hasPicks: true);
        }
    });

    // Characters count every run on them. They're already one character's stats, so they aren't sectioned by character again.
    WriteJson("character_stats.json", writer =>
    {
        foreach (var (characterId, characterStats) in _characters)
        {
            writer.WriteStartObject(characterId);
            WriteGameModes(writer, null, characterStats.Sum, hasPicks: false);
            writer.WriteEndObject();
        }
    });
    
    // Encounter damage statistics
    WriteJson("encounter_stats.json", writer =>
    {
        foreach (var (encounterId, encounterStats) in _encounters)
        {
            WriteEncounterItem(
                writer,
                encounterId,
                encounterStats.Categories.Characters,
                encounterStats.Categories.Sum
            );
        }
    });
}

// Writes one item's stats in every category: from every character's runs, then from each character's in the same layout.
// Only has the given characters, the ones the item has been counted for.
private static void WriteItem(Utf8JsonWriter writer, string name, IEnumerable<string> characters, Func<StatCategory, Stats> sum, bool hasPicks)
{
    writer.WriteStartObject(name);
    WriteGameModes(writer, null, sum, hasPicks);

    writer.WriteStartObject("characters");
    foreach (string character in characters.Order(StringComparer.Ordinal))
    {
        writer.WriteStartObject(character);
        WriteGameModes(writer, character, sum, hasPicks);
        writer.WriteEndObject();
    }
    writer.WriteEndObject();

    writer.WriteEndObject();
}

// Writes one item's stats from a character's runs (null for every character's): all runs in total, then singleplayer and
// multiplayer runs, each in total and by game mode
private static void WriteGameModes(Utf8JsonWriter writer, string? character, Func<StatCategory, Stats> sum, bool hasPicks)
{
    WriteStats(writer, "total", sum(new StatCategory(null, null, character)), hasPicks);

    foreach (bool multiplayer in new[] { false, true })
    {
        writer.WriteStartObject(multiplayer ? "multiplayer" : "singleplayer");
        WriteStats(writer, "total", sum(new StatCategory(multiplayer, null, character)), hasPicks);
        foreach (RunMode mode in Enum.GetValues<RunMode>())
        {
            WriteStats(writer, RunKind.ModeKey(mode), sum(new StatCategory(multiplayer, mode, character)), hasPicks);
        }
        writer.WriteEndObject();
    }
}

private static void WriteStats(Utf8JsonWriter writer, string name, Stats stats, bool hasPicks)
{
    writer.WriteStartObject(name);
    if (hasPicks)
    {
        writer.WriteNumber("offered", stats.Offered);
        writer.WriteNumber("picked", stats.Picked);
        WriteRate(writer, "pickrate", stats.Picked, stats.Offered);
    }
    writer.WriteNumber("wins", stats.Wins);
    writer.WriteNumber("losses", stats.Losses);
    WriteRate(writer, "winrate", stats.Wins, stats.Wins + stats.Losses);
    writer.WriteEndObject();
}

private static void WriteRate(Utf8JsonWriter writer, string name, int count, int total)
{
    if (total > 0)
    {
        writer.WriteNumber(name, Math.Round((double)count / total, 4));
    }
    else
    {
        writer.WriteNull(name);
    }
}

// Written straight to the file instead of building the JSON first, since the files are several MB in total and the game
// waits for them at the end of a run
private static void WriteJson(string fileName, Action<Utf8JsonWriter> writeItems)
{
    using FileStream file = File.Create(StatsFilePath(fileName));
    using Utf8JsonWriter writer = new Utf8JsonWriter(file, JsonOptions);
    writer.WriteStartObject();
    writeItems(writer);
    writer.WriteEndObject();
}

// Writes one encounter's statistics for all characters and run categories
private static void WriteEncounterItem(
    Utf8JsonWriter writer,
    string encounterId,
    IEnumerable<string> characters,
    Func<StatCategory, Stats> sum)
{
    writer.WriteStartObject(encounterId);

    // Statistics across all characters
    WriteEncounterGameModes(writer, null, sum);

    // Statistics separated by character
    writer.WriteStartObject("characters");

    foreach (string character in characters.Order(StringComparer.Ordinal))
    {
        writer.WriteStartObject(character);

        WriteEncounterGameModes(writer, character, sum);

        writer.WriteEndObject();
    }

    writer.WriteEndObject();

    writer.WriteEndObject();
}


// Writes encounter statistics for total, singleplayer, multiplayer, and individual game modes
private static void WriteEncounterGameModes(
    Utf8JsonWriter writer,
    string? character,
    Func<StatCategory, Stats> sum)
{
    WriteEncounterStats(
        writer,
        "total",
        sum(new StatCategory(null, null, character))
    );

    foreach (bool multiplayer in new[] { false, true })
    {
        writer.WriteStartObject(multiplayer ? "multiplayer" : "singleplayer");

        WriteEncounterStats(
            writer,
            "total",
            sum(new StatCategory(multiplayer, null, character))
        );

        foreach (RunMode mode in Enum.GetValues<RunMode>())
        {
            WriteEncounterStats(
                writer,
                RunKind.ModeKey(mode),
                sum(new StatCategory(multiplayer, mode, character))
            );
        }

        writer.WriteEndObject();
    }
}


// Writes total damage, encounter count, and average damage
private static void WriteEncounterStats(
    Utf8JsonWriter writer,
    string name,
    Stats stats)
{
    writer.WriteStartObject(name);

    writer.WriteNumber("total_damage_taken", stats.Offered);
    writer.WriteNumber("encounters", stats.Picked);

    if (stats.Picked > 0)
    {
        double average = (double)stats.Offered / stats.Picked;

        writer.WriteNumber("average_damage_taken", Math.Round(average, 2));
    }
    else
    {
        writer.WriteNull("average_damage_taken");
    }

    writer.WriteEndObject();
}

}
