using Godot;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Events;
using Environment = System.Environment;

namespace TrackTheSpire.TrackTheSpireCode;


// testing many different functions to see what implementations might work for stat tracking, current file is very disorganized which I'll fix later

public class Stats
{
    public int Offered { get; set;}
    public int Picked { get; set;}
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
    private static Dictionary<String, (String[], int[])> _events = new Dictionary<String, (String[], int[])>();
    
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
            
            string path = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.Desktop), // test file
                "sts2_mod_test.txt");
            
            File.WriteAllText(path, "");
            File.WriteAllText(_deaths, "");
            
            foreach (string runFile in runFiles) // store path of each runfile into test file
            {
                File.AppendAllText(path,runFile + "\n"); 
                ReadRunTest(runFile); // parses each individual runfile
                CardPickRates(runFile);
                RelicPickRates(runFile);
            }
            
            // additional data to store in test file, manually compare to see if it matches
            File.AppendAllText(path, "" + _wins + "\n");
            File.AppendAllText(path, "" + _totalRuns + "\n");
            File.AppendAllText(path, "" + userDataPath + "\n");
            CardStats();
            RelicStats();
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
            File.AppendAllText(path, kvp.Key + " | " + kvp.Value.Offered + " | " + kvp.Value.Picked + "\n");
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

        foreach (KeyValuePair<String, (String[], int[])> kvp in _events)
        {
            File.AppendAllText(path, kvp.Key + " | " + kvp.Value + "\n");
        }
    }


    // public static void EventTest()
    // {
    //
    //     string path = Path.Combine(
    //         Environment.GetFolderPath(Environment.SpecialFolder.Desktop), // test file
    //         "sts2_events_metric.txt");
    //     File.WriteAllText(path, "");
    //
    //     foreach (EventModel eve in ModelDb.AllEvents)
    //     {
    //         File.AppendAllText(path, eve.Title.LocEntryKey + "\n");
    //         foreach (EventOption option in eve.CurrentOptions)
    //         {
    //             File.AppendAllText(path, option.TextKey + "\n");
    //         }
    //     }
    // }
    
    // method to test parsing through run files
    private static void ReadRunTest(string path)
    {

        // count # of wins and total runs
        foreach (string line in File.ReadAllLines(path))
        {
            if (line.Contains("win"))
            {
                if (line.Contains("true"))
                {
                    _wins+=1;
                }

                _totalRuns += 1;
            }

            // extract death encounters and store in death file
            if (line.Contains("killed_by_encounter"))
            {
                File.AppendAllText(_deaths, line + "\n");
            }
            
        }
    }
}
