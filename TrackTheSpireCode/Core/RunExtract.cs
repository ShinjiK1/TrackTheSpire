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
            // if (card.Rarity == CardRarity.Common || card.Rarity == CardRarity.Uncommon ||
            //     card.Rarity == CardRarity.Rare)
            // {
                _cards.Add(card.Id.ToString(), (new Stats{Offered = 0, Picked = 0, Wins = 0, Losses = 0}, card.Rarity));
            // }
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

    // Given a card return its winrate
    public static double CardWinRate(CardModel card)
    {
        // if (card.Rarity == CardRarity.Ancient)
        // {
        //     if (card.Id.ToString() == "CARD.MAUL")
        //     {
        //         if (_ancientChoices.ContainsKey("CLAWS.title"))
        //         {
        //             return 1.0 * _ancientChoices["CLAWS.title"].Wins / (_ancientChoices["CLAWS.title"].Wins + _ancientChoices["CLAWS.title"].Losses);
        //         }
        //     }
        // }
        
        return (1.0 * _cards[card.Id.ToString()].Stats.Wins)/(_cards[card.Id.ToString()].Stats.Wins + _cards[card.Id.ToString()].Stats.Losses);
    }

    // Given a card return its pickrate and winrate formatted for a hover tip, one stat per line
    public static string GetFormattedCardStats(CardModel card)
    {
        // Cards with no data show N/A: CardPopulate skips starters, curses, etc. and the rates are NaN with no samples
        Stats stats = _cards.TryGetValue(card.Id.ToString(), out var cardData) ? cardData.Stats : new Stats();
        int pickedRuns = stats.Wins + stats.Losses;
        string pickRate = stats.Offered > 0 ? $"{CardPickRate(card) * 100:F0}%" : "N/A";
        string winRate = pickedRuns > 0 ? $"{CardWinRate(card) * 100:F0}%" : "N/A";

        return $"Pick rate: [blue]{pickRate}[/blue] ({stats.Picked}/{stats.Offered})\n" +
               $"Win rate: [blue]{winRate}[/blue] ({stats.Wins}/{pickedRuns})";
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

        if (eventName == "EVENT.COLOSSAL_FLOWER" && !choice.Contains("INITIAL"))
        {
            return ColossalFlowerPickRate(eventName, choice);
        }
        
        
        int i = _events[eventName].Options.IndexOf(choice);
        return (1.0 * _events[eventName].Counts[i])/_events[eventName].Counts[^1];
    }

    private static double ColossalFlowerPickRate(string eventName, String choice)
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
        
        int e = _events[eventName].Options.IndexOf(choice);
        return (1.0 * _events[eventName].Counts[e]) / total;
    }

    public static double EventWinRate(string eventName, String choice)
    {
        int i = _events[eventName].Options.IndexOf(choice);
        return (1.0 * _events[eventName].Wins[i])/_events[eventName].Counts[^1];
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
                    
                    string dictionaryKey = _characterSpecificAncients.Any(choiceId.Contains) && character != null
                        ? $"{choiceId}_{character}"
                        : choiceId;
                    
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
        return (1.0 * _ancientChoices[ancientChoice].Picked)/_ancientChoices[ancientChoice].Offered;
    }

    // Given a card return its winrate
    public static double AncientWinRate(String ancientChoice)
    {
        
        return (1.0 * _ancientChoices[ancientChoice].Wins)/(_ancientChoices[ancientChoice].Wins + _ancientChoices[ancientChoice].Losses);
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