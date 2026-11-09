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
    private static int _wins = 0;
    private static int _totalRuns = 0;
    
    // temp file to store deaths
    private static string _deaths = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
        "sts2_mod_deaths.txt"); 
    
    private static Dictionary<String, Stats> _cards = new Dictionary<String, Stats>();
    private static Dictionary<String, Stats> _relics = new Dictionary<String, Stats>();
    private static Dictionary<String, (List<String> Options, List<int> Counts)> _events = new Dictionary<String, (List<String> Options, List<int> Counts)>();
    
    private static string path3 = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.Desktop), // test file
        "sts2_mod_test_events2.txt");
 
    
    // method to test extracting data from run files
    public static void Extract()
    {
        File.WriteAllText(path3, ""); // TEST LINE REMOVE LATER
        string userDataPath = Path.Combine(OS.GetUserDataDir(), "steam"); // provides path to game's user-data dir
        string[] steamIdFolders = Directory.GetDirectories(userDataPath);

        foreach (string steamIdFolder in steamIdFolders)
        {
            string modPath = Path.Combine(steamIdFolder, "modded"); // dir for modded profile
            
            string[] runFiles = Directory.GetFiles(modPath, "*.run",  
                SearchOption.AllDirectories); // store all run files
            
            string path = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.Desktop), // test file
                "sts2_mod_test.txt");
            
            File.WriteAllText(path, "");
            File.WriteAllText(_deaths, "");
            
            foreach (string runFile in runFiles) // store path of each runfile into test file
            {
                File.AppendAllText(path,runFile + "\n"); 
                CardPickRates(runFile);
                RelicPickRates(runFile);
                EventStats(runFile);
            }
            
            // additional data to store in test file, manually compare to see if it matches
            File.AppendAllText(path, "" + _wins + "\n");
            File.AppendAllText(path, "" + _totalRuns + "\n");
            File.AppendAllText(path, "" + userDataPath + "\n");
            CardStats();
            RelicStats();
            InitialEventPickRates();
            PrintEventDictionary();
            
            CardStatsTester();
        }
    }

    public static void CardPopulate()
    {
        string path = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.Desktop), // test file
            "sts2_mod_test_cards.txt");
        File.WriteAllText(path, "");
        
        foreach (CardModel card in ModelDb.AllCards)
        {
            if (card.Rarity == CardRarity.Common || card.Rarity == CardRarity.Uncommon ||
                card.Rarity == CardRarity.Rare)
            {
                _cards.Add(card.Id.ToString(), new Stats{Offered = 0, Picked = 0});
            }
        }

        foreach (KeyValuePair<String, Stats> kvp in _cards)
        {
            File.AppendAllText(path, kvp.Key + " | " + kvp.Value.Offered + " | " + kvp.Value.Picked + "\n");
        }
    }

    private static void CardPickRates(string path)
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
    
    private static void CardStats()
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
    
    public static double CardPickRate(CardModel card)
    {
        return (1.0 * _cards[card.Id.ToString()].Picked)/_cards[card.Id.ToString()].Offered;
    }

    public static double CardWinRate(CardModel card)
    {
        return (1.0 * _cards[card.Id.ToString()].Wins)/(_cards[card.Id.ToString()].Wins + _cards[card.Id.ToString()].Losses);
    }
    
    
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
    

    public static void RelicPopulate()
    {
        string path = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.Desktop), // test file
            "sts2_mod_test_relics.txt");
        File.WriteAllText(path, "");

        foreach (RelicModel relic in ModelDb.AllRelics)
        {
            _relics.Add(relic.Id.ToString(), new Stats{Offered = 0, Picked = 0});
        }
        
        foreach (KeyValuePair<String, Stats> kvp in _relics)
        {
            File.AppendAllText(path, kvp.Key + " | " + kvp.Value.Offered + " | " + kvp.Value.Picked + "\n");
        }
    }

    private static void RelicPickRates(string path)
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

    private static void RelicStats()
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
    

    public static void EventPopulate()
    {
        string path = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.Desktop), // test file
            "sts2_mod_test_events.txt");
        File.WriteAllText(path, "");
        
        foreach (EventModel eve in ModelDb.AllEvents)
        {
                _events.Add(eve.Id.ToString(), ([], []));
        }

        foreach (KeyValuePair<String, (List<String>, List<int>)> kvp in _events)
        {
            File.AppendAllText(path, kvp.Key + " | " + kvp.Value + "\n");
        }
    }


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
       
                    File.AppendAllText(path3, eventChoice + "\n");
                }
                
            }
        }
    }
    
    

    private static void InitialEventPickRates()
    {

        foreach (KeyValuePair<String, (List<String>, List<int>)> kvp in _events)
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

    private static void PrintEventDictionary()
    {
        string path = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.Desktop), // test file
            "sts2_mod_test_events3.txt");
        File.WriteAllText(path, "");
        
        foreach (KeyValuePair<String, (List<String> Options, List<int> Counts)> kvp in _events)
        {
            for (int i = 0; i < kvp.Value.Options.Count; i += 1)
            {
                File.AppendAllText(path, kvp.Value.Options[i] + " " + kvp.Value.Counts[i] + " " + kvp.Value.Counts[^1] + "\n");
            }
        }
    }
    

}
