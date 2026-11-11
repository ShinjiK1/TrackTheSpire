using Godot;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Extensions;
using Environment = System.Environment;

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
    
    private static Dictionary<String, Stats> _cards = new Dictionary<String, Stats>();
    private static Dictionary<String, Stats> _relics = new Dictionary<String, Stats>();
    private static Dictionary<String, (List<String> Options, List<int> Counts, List<double> PickRates)> _events = new Dictionary<String, (List<String> Options, List<int> Counts, List<double> PickRates)>();
    
    
    // method to test extracting data from run files
    public static void Extract()
    {
        
        string userDataPath = Path.Combine(OS.GetUserDataDir(), "steam"); // provides path to game's user-data dir
        string[] steamIdFolders = Directory.GetDirectories(userDataPath);

        foreach (string steamIdFolder in steamIdFolders)
        {
            string modPath = Path.Combine(steamIdFolder, "modded"); // dir for modded profile
            
            string[] runFiles = Directory.GetFiles(modPath, "*.run",  
                SearchOption.AllDirectories); // store all run files
            
            foreach (string runFile in runFiles) 
            {
                CardStats(runFile);
                RelicStats(runFile);
                EventStats(runFile);
            }
            
            InitialEventPickRates();
            
            //FILE RELATED FUNCTIONS FOR TESTING OUTPUTS
            CardStatsFile();
            RelicStatsFile();
            PrintEventDictionary();
            CardStatsTester();
            
        }
    }

    // Fills up card dictionary with every non-starter/curse cards
    public static void CardPopulate()
    {
        
        foreach (CardModel card in ModelDb.AllCards)
        {
            if (card.Rarity == CardRarity.Common || card.Rarity == CardRarity.Uncommon ||
                card.Rarity == CardRarity.Rare)
            {
                _cards.Add(card.Id.ToString(), new Stats{Offered = 0, Picked = 0});
            }
        }
        
    }

    // Parses through individual run file and updates card dictionary if a card is offered/picked and if the run was won after a card was picked
    private static void CardStats(string path)
    {
        string[] lines = File.ReadAllLines(path);
        string currentCard;
        
        for (int i = 0; i < lines.Length; i += 1)
        {
            
            if (lines[i].Contains("id") && lines[i].Contains("CARD"))
            {
                int cardStart = lines[i].IndexOf("CARD");
                currentCard = lines[i].Substring(cardStart, lines[i].Length - cardStart - 1);

                if (_cards.ContainsKey(currentCard))
                { 
                    _cards[currentCard].Offered++;
                    if (lines[i + 2].Contains("true"))
                    {
                        _cards[currentCard].Picked++;

                        if (lines[^2].Contains("true"))
                        {
                            _cards[currentCard].Wins++;
                        }
                        else
                        {
                            _cards[currentCard].Losses++;
                        }
                        
                    }
                }
                

            }
        }
    }
    
    // Test file that lists every card name and their associated stats
    private static void CardStatsFile()
    {
        string path = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.Desktop), // test file
            "sts2_mod_test_cards_picked.txt");
        File.WriteAllText(path, "");
        
        foreach (KeyValuePair<String, Stats> kvp in _cards)
        {
            File.AppendAllText(path, kvp.Key + " | " + kvp.Value.Offered + " | " + kvp.Value.Picked + " | " + kvp.Value.Wins + " | " + kvp.Value.Losses + "\n");
        }
    }
    
    // Given a card return its pickrate
    public static double CardPickRate(CardModel card)
    {
        return (1.0 * _cards[card.Id.ToString()].Picked)/_cards[card.Id.ToString()].Offered;
    }

    // Given a card return its winrate
    public static double CardWinRate(CardModel card)
    {
        return (1.0 * _cards[card.Id.ToString()].Wins)/(_cards[card.Id.ToString()].Wins + _cards[card.Id.ToString()].Losses);
    }

    // Given a card return its pickrate and winrate formatted for a hover tip, one stat per line
    public static string GetFormattedCardStats(CardModel card)
    {
        // Cards with no data show N/A: CardPopulate skips starters, curses, etc. and the rates are NaN with no samples
        Stats stats = _cards.GetValueOrDefault(card.Id.ToString()) ?? new Stats();
        int pickedRuns = stats.Wins + stats.Losses;
        string pickRate = stats.Offered > 0 ? $"{CardPickRate(card) * 100:F0}%" : "N/A";
        string winRate = pickedRuns > 0 ? $"{CardWinRate(card) * 100:F0}%" : "N/A";

        return $"Pick rate: [blue]{pickRate}[/blue] ({stats.Picked}/{stats.Offered})\n" +
               $"Win rate: [blue]{winRate}[/blue] ({stats.Wins}/{pickedRuns})";
    }

    // Test file that lists every card and their associated pick and winrates
    public static void CardStatsTester()
    {
        string path = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.Desktop), // test file
            "sts2_mod_test_cards_stats.txt");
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
        
        string[] lines = File.ReadAllLines(path);
        string currentRelic;

        for (int i = 0; i < lines.Length; i += 1)
        {
            if (lines[i].Contains("id") && lines[i].Contains("RELIC"))
            {
                int relicStart = lines[i].IndexOf("RELIC");
                currentRelic = lines[i].Substring(relicStart, lines[i].Length - relicStart - 1);

                if (_relics.ContainsKey(currentRelic))
                {
                    _relics[currentRelic].Offered++;
                }
            }
        }
    }

    // Test file that lists every relic and how many times it was offered
    private static void RelicStatsFile()
    {
        string path = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.Desktop), // test file
            "sts2_mod_test_relics_picked.txt");
        File.WriteAllText(path, "");
        
        foreach (KeyValuePair<String, Stats> kvp in _relics)
        {
            File.AppendAllText(path, kvp.Key + " | " + kvp.Value.Offered + "\n");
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
        string[] lines = File.ReadAllLines(path);
        

        for (int i = 0; i < lines.Length - 1; i+=1)
        {
            string eventConfirm = lines[i + 1];
            if (lines[i].Contains("key") && eventConfirm.Contains("events"))
            {
                int period = lines[i].IndexOf(".");
                int colon = lines[i].IndexOf(":");
                string eventChoice = "EVENT." + lines[i].Substring(colon + 3, period - (colon + 3));
                if (_events.ContainsKey(eventChoice)){
                    
                    int optionIndex = _events[eventChoice].Options.IndexOf(lines[i]);

                    if (optionIndex == -1)
                    {
                        _events[eventChoice].Options.Add(lines[i]);
                        _events[eventChoice].Counts.Add(1);
                    }
                    else
                    { 
                        _events[eventChoice].Counts[optionIndex]++;
                    }
                    
                }
                
            }
        }
    }
    
    
    // Tracks the event choices for the initial options
    // * event stat implementation not complete, need to handle further decisions *
    private static void InitialEventPickRates()
    {

        foreach (KeyValuePair<String, (List<String> Options, List<int> Counts, List<double> PickRates)> kvp in _events)
        {
            string eventName = kvp.Key;
            
            
            _events[eventName].Counts.Add(0);

            for (int i = 0; i < kvp.Value.Options.Count; i++)
            {
                if (kvp.Value.Options[i].Contains("INITIAL"))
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
        return (1.0 * _events[eventName].Counts[i])/_events[eventName].Counts[^1];
    }
    
    
    
    
    // Test file that lists every event choice, the number of times it was chosen followed by the total # of times the event has been encountered (stored as sum of initial options)
    private static void PrintEventDictionary()
    {
        string path = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.Desktop), // test file
            "sts2_mod_test_events_dictionary.txt");
        File.WriteAllText(path, "");
        
        foreach (KeyValuePair<String, (List<String> Options, List<int> Counts, List<double> PickRates)> kvp in _events)
        {
            for (int i = 0; i < kvp.Value.Options.Count; i += 1)
            {
                File.AppendAllText(path, kvp.Value.Options[i] + " | " + kvp.Value.Counts[i] + " | " + kvp.Value.Counts[^1] + " | " + EventPickRate(kvp.Key, kvp.Value.Options[i]) + "\n");
            }
        }
    }
    

}