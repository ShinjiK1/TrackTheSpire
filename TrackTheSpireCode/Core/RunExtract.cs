﻿using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Extensions;
using TrackTheSpire.TrackTheSpireCode.Core;
using System.Text.Json;
using Godot;


namespace TrackTheSpire.TrackTheSpireCode;


// testing many different functions to see what implementations might work for stat tracking, current file is very disorganized which I'll fix later

public class Stats
{
    public int Offered { get; set; } = 0;
    public int Picked { get; set; } = 0;
    public int Wins { get; set; } = 0;
    public int Losses { get; set; } = 0;
}

public static class RunExtract
{
    // The game's run history folder inside a profile's saves folder, holding one {StartTime}.run file per finished run
    private const string RunHistoryDirName = "history";

    private static Dictionary<String, (Stats Stats, CardRarity Rarity)> _cards = new Dictionary<String, (Stats Stats, CardRarity Rarity)>();
    private static Dictionary<String, Stats> _relics = new Dictionary<String, Stats>();
    private static Dictionary<String, (List<String> Options, List<int> Counts, List<int> Wins)> _events = new Dictionary<String, (List<String> Options, List<int> Counts, List<int> Wins)>();
    private static Dictionary<String, Stats> _ancientChoices = new Dictionary<String, Stats>();
    
    // Clears every stat, so they can be rebuilt from a different save profile's runs
    public static void Reset()
    {
        _cards.Clear();
        _relics.Clear();
        _events.Clear();
        _ancientChoices.Clear();
    }

    // Parses every finished run in the current save profile's run history, then writes the test output files into that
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
                CardStats(runFile);
                RelicStats(runFile);
                EventStats(runFile);
                AncientStats(runFile);
            }
        }
        AncientCardStats();

        //FILE RELATED FUNCTIONS FOR TESTING OUTPUTS
        Directory.CreateDirectory(RunStatsLog.StatsDir);
        CardStatsFile();
        RelicStatsFile();
        
        PrintAncientDictionary();
        
        InitialEventPickRates();
        PrintEventDictionary();
        CardStatsTester();
    }

private static string StatsFilePath(string fileName) => Path.Combine(RunStatsLog.StatsDir, fileName);

// Fills up card dictionary with every non-starter/curse cards
public static void CardPopulate()
{
    
    foreach (CardModel card in ModelDb.AllCards)
    {
        _cards.Add(card.Id.ToString(), (new Stats{Offered = 0, Picked = 0, Wins = 0, Losses = 0}, card.Rarity));
    }
    
}
    
// Parses through individual run file and updates card dictionary if a card is offered/picked and if the run was won after a card was picked
private static void CardStats(string path)
{
    using JsonDocument document = JsonDocument.Parse(File.ReadAllText(path));

    JsonElement root = document.RootElement;

    if (!IsSinglePlayerRun(root) || !IsStandard(root) || IsCustom(root))
    {
        return;
    }

    bool won = root.GetProperty("win").GetBoolean();

    JsonElement history = root.GetProperty("map_point_history");

    // Process card offers and picks
    foreach (JsonElement act in history.EnumerateArray())
    {
        foreach (JsonElement mapPoint in act.EnumerateArray())
        {
            if (mapPoint.GetProperty("map_point_type").GetString() == "shop")
            {
                continue;
            }

            JsonElement playerStats = mapPoint.GetProperty("player_stats");

            foreach (JsonElement player in playerStats.EnumerateArray())
            {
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
                            
                            cardData.Stats.Offered++;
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

                        if (cardId != null && _cards.TryGetValue(cardId, out var cardData))
                        {
                            // Only increment Offered if it wasn't already counted
                            if (offeredCards.Add(cardId))
                            {
                                cardData.Stats.Offered++;
                            }

                            cardData.Stats.Picked++;
                        }
                    }
                }
            }
        }
    }

    // Process final deck for wins and losses
    JsonElement players = root.GetProperty("players");

    HashSet<string> cardsInDeck = new HashSet<string>();

    foreach (JsonElement player in players.EnumerateArray())
    {
        if (!player.TryGetProperty("deck", out JsonElement deck))
        {
            continue;
        }

        foreach (JsonElement card in deck.EnumerateArray())
        {
            string? cardId = card.GetProperty("id").GetString();

            if (cardId == null)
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
                if (won)
                {
                    cardData.Stats.Wins++;
                }
                else
                {
                    cardData.Stats.Losses++;
                }
            }
        }
    }
}

private static void AncientCardStats()
{
    
    // Neow Cards
    if (_cards.TryGetValue("CARD.NEOWS_FURY", out var neowsFuryData) && _ancientChoices.TryGetValue("NEOWS_TORMENT.title", out var neowsTormentData))
    {
        neowsFuryData.Stats.Offered = neowsTormentData.Offered;
        neowsFuryData.Stats.Picked = neowsTormentData.Picked;
    }
    if (_cards.TryGetValue("CARD.ABUNDANCE", out var abundanceData) && _ancientChoices.TryGetValue("DOWSING_ROD.title", out var dowsingData))
    {
        abundanceData.Stats.Offered = dowsingData.Offered;
        abundanceData.Stats.Picked = dowsingData.Picked;
    }
    
    // Archaic Tooth Cards
    if (_cards.TryGetValue("CARD.DIVINE_SHOT", out var divineShotData) && _ancientChoices.TryGetValue("ARCHAIC_TOOTH.title_CHARACTER.FOOL", out var toothFoolData))
    {
        divineShotData.Stats.Offered =  toothFoolData.Offered;
        divineShotData.Stats.Picked = toothFoolData.Picked;
    }
    if (_cards.TryGetValue("CARD.QUADCAST", out var quadcastData) && _ancientChoices.TryGetValue("ARCHAIC_TOOTH.title_CHARACTER.DEFECT", out var toothDefectData))
    {
        quadcastData.Stats.Offered = toothDefectData.Offered;
        quadcastData.Stats.Picked = toothDefectData.Picked;
    }
    if (_cards.TryGetValue("CARD.SUPPRESS", out var suppressData) && _ancientChoices.TryGetValue("ARCHAIC_TOOTH.title_CHARACTER.SILENT", out var toothSilentData))
    {
        suppressData.Stats.Offered = toothSilentData.Offered;
        suppressData.Stats.Picked = toothSilentData.Picked;
    }
    if (_cards.TryGetValue("CARD.BREAK", out var breakData) && _ancientChoices.TryGetValue("ARCHAIC_TOOTH.title_CHARACTER.IRONCLAD", out var toothIroncladData))
    {
        breakData.Stats.Offered = toothIroncladData.Offered;
        breakData.Stats.Picked = toothIroncladData.Picked;
    }
    if (_cards.TryGetValue("CARD.METEOR_SHOWER", out var meteorShowerData) && _ancientChoices.TryGetValue("ARCHAIC_TOOTH.title_CHARACTER.REGENT", out var toothRegentData))
    {
        meteorShowerData.Stats.Offered = toothRegentData.Offered;
        meteorShowerData.Stats.Picked = toothRegentData.Picked;
    }
    if (_cards.TryGetValue("CARD.PROTECTOR", out var protectorData) && _ancientChoices.TryGetValue("ARCHAIC_TOOTH.title_CHARACTER.NECROBINDER", out var toothNecrobinderData))
    {
        protectorData.Stats.Offered = toothNecrobinderData.Offered;
        protectorData.Stats.Picked = toothNecrobinderData.Picked;
    }
    
    // Dharv Cards
    if (_cards.TryGetValue("CARD.LOST_LUTE", out var lostLuteData) && _ancientChoices.TryGetValue("DUSTY_TOME.title_CHARACTER.FOOL", out var dustyTomeFoolData))
    {
        lostLuteData.Stats.Offered = dustyTomeFoolData.Offered;
        lostLuteData.Stats.Picked = dustyTomeFoolData.Picked;
    }
    if (_cards.TryGetValue("CARD.BIASED_COGNITION", out var biasCodData) && _ancientChoices.TryGetValue("DUSTY_TOME.title_CHARACTER.DEFECT", out var dustyTomeDefectData))
    {
        biasCodData.Stats.Offered = dustyTomeDefectData.Offered;
        biasCodData.Stats.Picked = dustyTomeDefectData.Picked;
    }
    if (_cards.TryGetValue("CARD.FORBIDDEN_GRIMOIRE", out var forbiddenGrimoireData) && _ancientChoices.TryGetValue("DUSTY_TOME.title_CHARACTER.NECROBINDER", out var dustyTomeNecroData))
    {
        forbiddenGrimoireData.Stats.Offered = dustyTomeNecroData.Offered;
        forbiddenGrimoireData.Stats.Picked = dustyTomeNecroData.Picked;
    }
    if (_cards.TryGetValue("CARD.THE_SEALED_THRONE", out var sealedThroneData) && _ancientChoices.TryGetValue("DUSTY_TOME.title_CHARACTER.REGENT", out var dustyTomeRegentData))
    {
        sealedThroneData.Stats.Offered = dustyTomeRegentData.Offered;
        sealedThroneData.Stats.Picked = dustyTomeRegentData.Picked;
    }
    if (_cards.TryGetValue("CARD.WRAITH_FORM", out var wraithFormData) && _ancientChoices.TryGetValue("DUSTY_TOME.title_CHARACTER.SILENT", out var dustyTomeSilentData))
    {
        wraithFormData.Stats.Offered = dustyTomeSilentData.Offered;
        wraithFormData.Stats.Picked = dustyTomeSilentData.Picked;
    }

    if (_cards.TryGetValue("CARD.CORRUPTION", out var corruptionData) && _ancientChoices.TryGetValue("DUSTY_TOME.title_CHARACTER.IRONCLAD", out var dustyTomeIroncladData))
    {
        corruptionData.Stats.Offered = dustyTomeIroncladData.Offered;
        corruptionData.Stats.Picked = dustyTomeIroncladData.Picked;
    }

    // Tezcatara Card
    if (_cards.TryGetValue("CARD.BRIGHTEST_FLAME", out var brighestFlameData) && _ancientChoices.TryGetValue("STORYBOOK.title", out var storyBookData))
    {
        brighestFlameData.Stats.Offered = storyBookData.Offered;
        brighestFlameData.Stats.Picked = storyBookData.Picked;
    }
    
    // Pael Card
    if (_cards.TryGetValue("CARD.RELAX", out var relaxData) && _ancientChoices.TryGetValue("PAELS_HORN.title", out var paelsHornData))
    {
        relaxData.Stats.Offered = paelsHornData.Offered;
        relaxData.Stats.Picked = paelsHornData.Picked;
    }

    // Vakuu Cards
    if (_cards.TryGetValue("CARD.WISH", out var wishData) && _ancientChoices.TryGetValue("SERE_TALON.title", out var searTalonData))
    {
        wishData.Stats.Offered = searTalonData.Offered;
        wishData.Stats.Picked = searTalonData.Picked;
    }
    if (_cards.TryGetValue("CARD.APPARITION", out var apparitionData) && _ancientChoices.TryGetValue("DISTINGUISHED_CAPE.title", out var distinguishedCapeData))
    {
        apparitionData.Stats.Offered = distinguishedCapeData.Offered;
        apparitionData.Stats.Picked = distinguishedCapeData.Picked;
    }
    
    // Nonupeipe Card
    if (_cards.TryGetValue("CARD.APOTHEOSIS", out var apotheosisData) && _ancientChoices.TryGetValue("JEWELRY_BOX.title", out var jewelryBoxData))
    {
        apotheosisData.Stats.Offered = jewelryBoxData.Offered;
        apotheosisData.Stats.Picked = jewelryBoxData.Picked;
    }
    
    // Tanx Cards
    if (_cards.TryGetValue("CARD.MAUL", out var maulData) && _ancientChoices.TryGetValue("CLAWS.title", out var clawsData))
    {
        maulData.Stats.Offered = clawsData.Offered;
        maulData.Stats.Picked = clawsData.Picked;
    }
    if (_cards.TryGetValue("CARD.WHISTLE", out var whistleData) && _ancientChoices.TryGetValue("TANXS_WHISTLE.title", out var tanxsWhistleData))
    {
        whistleData.Stats.Offered = tanxsWhistleData.Offered;
        whistleData.Stats.Picked = tanxsWhistleData.Picked;
    }
    
    
    
}
    
// Test file that lists every card name and their associated stats
private static void CardStatsFile()
{
    string path = StatsFilePath("sts2_mod_test_cards_picked.txt"); // test file
    File.WriteAllText(path, "");
    
    foreach (KeyValuePair<String, (Stats Stats, CardRarity Rarity)> kvp in _cards)
    {
        File.AppendAllText(path, kvp.Key + " | Rarity: " + kvp.Value.Rarity + " | " + kvp.Value.Stats.Offered + " | " + kvp.Value.Stats.Picked + " | " + kvp.Value.Stats.Wins + " | " + kvp.Value.Stats.Losses + "\n");
    }
}
    
// Given a card return its pickrate
public static double CardPickRate(CardModel card)
{
    return (1.0 * _cards[card.Id.ToString()].Stats.Picked)/_cards[card.Id.ToString()].Stats.Offered;
}

// currently the issue is the card formatting function uses the stats of the card themselves 

// Given a card return its winrate
public static double CardWinRate(CardModel card)
{
    return (1.0 * _cards[card.Id.ToString()].Stats.Wins)/(_cards[card.Id.ToString()].Stats.Wins + _cards[card.Id.ToString()].Stats.Losses);
}

// Given a card return its pickrate and winrate formatted for a hover tip, one stat per line
public static string GetFormattedCardStats(CardModel card)
{
    // Cards with no data show N/A, since the rates have no samples
    Stats stats = _cards.TryGetValue(card.Id.ToString(), out var cardData) ? cardData.Stats : new Stats();
    return FormatPickAndWinRates(stats.Picked, stats.Offered, stats.Wins, stats.Wins + stats.Losses);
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

// Test file that lists every card and their associated pick and winrates
public static void CardStatsTester()
{
    string path = StatsFilePath("sts2_mod_test_cards_stats.txt"); // test file
    File.WriteAllText(path, "");
    foreach (CardModel card in ModelDb.AllCards)
    {
        string cardName = (card.Id.ToString());

        if (_cards.ContainsKey(cardName))
        { 
            File.AppendAllText(path, cardName + " | Pickrate: " + CardPickRate(card) + " | Winrate: " + CardWinRate(card) + "\n");
        }
        
    }
}
    
// Fills up card dictionary with every relic
public static void RelicPopulate()
{
    foreach (RelicModel relic in ModelDb.AllRelics)
    {
        _relics.Add(relic.Id.ToString(), new Stats{Offered = 0, Picked = 0});
    }
    
}

// Parses through individual run file and updates relic dictionary if a relic is offered
// remaining relic stat implementation not complete yet

private static void RelicStats(string path)
{
    using JsonDocument document = JsonDocument.Parse(File.ReadAllText(path));

    JsonElement root = document.RootElement;
    
    if (!IsSinglePlayerRun(root) || !IsStandard(root) || IsCustom(root))
    {
        return;
    }

    bool won = root.GetProperty("win").GetBoolean();
    
    JsonElement players = root.GetProperty("players");

    foreach (JsonElement player in players.EnumerateArray())
    {
        if (!player.TryGetProperty("relics", out JsonElement relics))
        {
            continue;
        }

        foreach (JsonElement relic in relics.EnumerateArray())
        {
            string? relicId = relic.GetProperty("id").GetString();

            if (relicId == null)
            {
                continue;
            }
            
            if (!_relics.ContainsKey(relicId))
            {
                _relics.Add(relicId, new Stats());
            }
            
            _relics[relicId].Picked++;

            if (won)
            {
                _relics[relicId].Wins++;
            }
            else
            {
                _relics[relicId].Losses++;
            }
        }
    }
}
    
public static double RelicWinRate(RelicModel relic)
{
    return (1.0 * _relics[relic.Id.ToString()].Wins)/(_relics[relic.Id.ToString()].Wins + _relics[relic.Id.ToString()].Losses);
}

// Given a relic return its winrate formatted for a hover tip
public static string GetFormattedRelicStats(RelicModel relic)
{
    Stats stats = _relics.TryGetValue(relic.Id.ToString(), out Stats? relicStats) ? relicStats : new Stats();
    return FormatRate("Win rate", stats.Wins, stats.Wins + stats.Losses);
}


// Test file that lists every relic 
private static void RelicStatsFile()
{
    string path = StatsFilePath("sts2_mod_test_relics_picked.txt"); // test file
    File.WriteAllText(path, "");
    
    foreach (RelicModel relic in ModelDb.AllRelics)
    {
        string relicName = (relic.Id.ToString());

        if (_relics.ContainsKey(relicName))
        { 
            Stats relicStats = _relics[relicName];
            File.AppendAllText(path, relicName + " | Wins: " + relicStats.Wins + " | Losses: " + relicStats.Losses + " | Winrate: " + RelicWinRate(relic) + "\n");
        }
        
    }
}
    
// Fills up event dictionary with every event
public static void EventPopulate()
{
    
    foreach (EventModel eve in ModelDb.AllEvents)
    {
            _events.Add(eve.Id.ToString(), ([], [], []));
    }
}

    // Parse through individual run file and tracks event choices
    // if the event choice is not in the dictionary it's added
    // if it is, it's stats are updated
    private static void EventStats(string path)
    {
        using JsonDocument document = JsonDocument.Parse(File.ReadAllText(path));

        JsonElement root = document.RootElement;
        
        if (!IsSinglePlayerRun(root) || !IsStandard(root) || IsCustom(root))
        {
            return;
        }

        
        bool won = root.GetProperty("win").GetBoolean();
        
        JsonElement history = root.GetProperty("map_point_history");
        
        
        foreach (JsonElement act in history.EnumerateArray())
        {
            foreach (JsonElement mapPoint in act.EnumerateArray())
            {
                if (!mapPoint.TryGetProperty("player_stats", out JsonElement playerStats))
                {
                    continue;
                }
                
                foreach (JsonElement player in playerStats.EnumerateArray())
                {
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
                        
                        if (_events.ContainsKey(eventChoice))
                        {
                            int optionIndex = _events[eventChoice].Options.IndexOf(option);
                            
                            if (optionIndex == -1)
                            {
                                _events[eventChoice].Options.Add(option);
                                _events[eventChoice].Counts.Add(1);
                                _events[eventChoice].Wins.Add(0);

                                optionIndex = _events[eventChoice].Options.Count - 1;
                            }
                            else
                            {
                                _events[eventChoice].Counts[optionIndex]++;
                            }
                            
                            if (won)
                            {
                                _events[eventChoice].Wins[optionIndex]++;
                            }
                        }
                    }
                }
            }
        }
    }

    
    
// Tracks the event choices for the initial options
// * event stat implementation not complete, need to handle further decisions *
private static void InitialEventPickRates()
{

    foreach (KeyValuePair<String, (List<String>, List<int>, List<int>)> kvp in _events)
    {
        string eventName = kvp.Key;
        var options = kvp.Value.Item1;
        var counts = kvp.Value.Item2;
        
        
        _events[eventName].Counts.Add(0);

        for (int i = 0; i < options.Count; i++)
        {
            if (options[i].Contains("INITIAL"))
            { 
                _events[eventName].Counts[^1] += _events[eventName].Counts[i];
            }
        }

    }
}
    
// Given an event return the option pickrates
public static double EventPickRate(string eventName, String choice)
{
    int i = _events[eventName].Options.IndexOf(choice);
    return (1.0 * _events[eventName].Counts[i])/EventPickTotal(eventName, choice);
}

// Given an event option return how many times it could have been picked: the number of times the event was encountered,
// or for Colossal Flower's deeper pages the number of picks made on that page
private static int EventPickTotal(string eventName, String choice)
{
    if (eventName == "EVENT.COLOSSAL_FLOWER" && !choice.Contains("INITIAL"))
    {
        return ColossalFlowerPickTotal(eventName, choice);
    }

    return _events[eventName].Counts[^1];
}

private static int ColossalFlowerPickTotal(string eventName, String choice)
{
    int total = 0;

    for (int i = 0; i < _events[eventName].Options.Count; i++)
    {
        if (_events[eventName].Options[i].Contains("pages.REACH_DEEPER_1") && choice.Contains("pages.REACH_DEEPER_1"))
        {
            total += _events[eventName].Counts[i];
        }
        if (_events[eventName].Options[i].Contains("pages.REACH_DEEPER_2") && choice.Contains("pages.REACH_DEEPER_2"))
        {
            total += _events[eventName].Counts[i];
        }
    }

    return total;
}

// Given an event option return the share of runs that were won out of the times it was picked
public static double EventWinRate(string eventName, String choice)
{
    int i = _events[eventName].Options.IndexOf(choice);
    return (1.0 * _events[eventName].Wins[i])/_events[eventName].Counts[i];
}

// Given an event option's title key as the run history saves it (e.g. "SUNKEN_STATUE.pages.INITIAL.options.GRAB_SWORD.title"),
// return its pickrate and winrate formatted for a hover tip
public static string GetFormattedEventStats(string option)
{
    int picked = 0;
    int total = 0;
    int wins = 0;

    // The same event EventStats files the option under
    int period = option.IndexOf('.');
    string eventName = period == -1 ? "" : "EVENT." + option.Substring(0, period);

    // Counts only ends with the event's total encounters once InitialEventPickRates has run
    if (_events.TryGetValue(eventName, out var eventData) && eventData.Counts.Count > eventData.Options.Count)
    {
        total = EventPickTotal(eventName, option);

        // Options that were never picked aren't in the list yet
        int i = eventData.Options.IndexOf(option);
        if (i != -1)
        {
            picked = eventData.Counts[i];
            wins = eventData.Wins[i];
        }
    }

    return FormatPickAndWinRates(picked, total, wins, picked);
}


// Test file that lists every event choice, the number of times it was chosen followed by the total # of times the event has been encountered (stored as sum of initial options)
private static void PrintEventDictionary()
{
    string path = StatsFilePath("sts2_mod_test_events_dictionary.txt"); // test file
    File.WriteAllText(path, "");
    
    foreach (KeyValuePair<String, (List<String> Options, List<int> Counts, List<int> Wins)> kvp in _events)
    {
        for (int i = 0; i < kvp.Value.Options.Count; i += 1)
        {
            File.AppendAllText(path, kvp.Value.Options[i] + " | Pickrate: " + EventPickRate(kvp.Key, kvp.Value.Options[i]) + " | " +
                                     kvp.Value.Wins[i] + " | Winrate: " + EventWinRate(kvp.Key, kvp.Value.Options[i]) + "\n");
            
        }
        File.AppendAllText(path, "\n");
    }
}

private static HashSet<string> _characterSpecificAncients = new HashSet<string>
{
    "ARCHAIC_TOOTH",
    "DUSTY_TOME",
    "TOUCH_OF_OROBAS"
};

// The ancient dictionary key for an option's title key: options whose reward depends on the character are tracked per
// character (e.g. "ARCHAIC_TOOTH.title_CHARACTER.IRONCLAD")
private static string AncientChoiceKey(string choiceId, string? character)
{
    return _characterSpecificAncients.Any(choiceId.Contains) && character != null
        ? $"{choiceId}_{character}"
        : choiceId;
}

private static void AncientStats(string path)
{
    using JsonDocument document = JsonDocument.Parse(File.ReadAllText(path));

    JsonElement root = document.RootElement;

    if (!IsSinglePlayerRun(root) || !IsStandard(root) || IsCustom(root))
    {
        return;
    }

    bool won = root.GetProperty("win").GetBoolean();

    JsonElement players = root.GetProperty("players");

    string? character = players[0]
        .GetProperty("character")
        .GetString();

    JsonElement history = root.GetProperty("map_point_history");

    foreach (JsonElement act in history.EnumerateArray())
    {
        foreach (JsonElement mapPoint in act.EnumerateArray())
        {
            if (mapPoint.GetProperty("map_point_type").GetString() != "ancient")
            {
                continue;
            }

            JsonElement playerStats = mapPoint.GetProperty("player_stats");

            foreach (JsonElement player in playerStats.EnumerateArray())
            {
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
                    
                    string dictionaryKey = AncientChoiceKey(choiceId, character);

                    if (!_ancientChoices.TryGetValue(dictionaryKey, out Stats stats))
                    {
                        stats = new Stats();
                        _ancientChoices.Add(dictionaryKey, stats);
                    }

                    stats.Offered++;

                    bool wasChosen = choice.GetProperty("was_chosen").GetBoolean();

                    if (wasChosen)
                    {
                        stats.Picked++;

                        if (won)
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
}




private static void PrintAncientDictionary()
{
string path = StatsFilePath("sts2_mod_test_ancient_dictionary.txt"); // test file
File.WriteAllText(path, "");
    
foreach (KeyValuePair<String, Stats> kvp in _ancientChoices)
{
    File.AppendAllText(path, kvp.Key + " | " + kvp.Value.Offered + " | " + kvp.Value.Picked + " | " + AncientPickRate(kvp.Key) + " | " + kvp.Value.Wins + " | " + kvp.Value.Losses + " | " + AncientWinRate(kvp.Key) + "\n");
}
}

// Given a card return its pickrate
public static double AncientPickRate(String ancientChoice)
{
    if (!_ancientChoices.TryGetValue(ancientChoice, out Stats stats))
    {
        return 0.0;
    }

    if (stats.Offered == 0)
    {
        return 0.0;
    }

    return (double)stats.Picked / stats.Offered;
}

// Given a card return its winrate
public static double AncientWinRate(String ancientChoice)
{
    
    return (1.0 * _ancientChoices[ancientChoice].Wins)/(_ancientChoices[ancientChoice].Wins + _ancientChoices[ancientChoice].Losses);
}

// Given an ancient option's title key and the character choosing it (e.g. "CHARACTER.IRONCLAD"), return its pickrate and
// winrate formatted for a hover tip
public static string GetFormattedAncientStats(string choiceId, string? character)
{
    Stats stats = _ancientChoices.TryGetValue(AncientChoiceKey(choiceId, character), out Stats? choiceStats) ? choiceStats : new Stats();
    return FormatPickAndWinRates(stats.Picked, stats.Offered, stats.Wins, stats.Wins + stats.Losses);
}



private static bool IsSinglePlayerRun(JsonElement root)
{
    return root.GetProperty("players").GetArrayLength() == 1;
}

private static bool IsStandard(JsonElement root)
{
    return root.GetProperty("game_mode").GetString() == "standard";
}

private static bool IsCustom(JsonElement root)
{
    if (!root.TryGetProperty("is_custom_game", out JsonElement custom))
    {
        return false;
    }
    
    
    return root.GetProperty("is_custom_game").GetBoolean();
}

    

    
}