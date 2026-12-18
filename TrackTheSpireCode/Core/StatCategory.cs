using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace TrackTheSpire.TrackTheSpireCode.Core;

// The game modes pick and win rates are split into. Custom runs, daily runs and Blitz all go in Other.
public enum RunMode
{
    A0ToA8,
    A9ToA10,
    Dread,
    Other
}

// The kind of a single run, which decides the stats it's counted in: its mode, played singleplayer or multiplayer
public readonly record struct RunKind(bool Multiplayer, RunMode Mode)
{
    private static readonly RunMode[] Modes = Enum.GetValues<RunMode>();

    public static readonly IReadOnlyList<RunKind> AllKinds =
        new[] { false, true }.SelectMany(multiplayer => Modes.Select(mode => new RunKind(multiplayer, mode))).ToList();

    // This kind's position in AllKinds
    public int Index => (Multiplayer ? Modes.Length : 0) + (int)Mode;

    // The current run's kind. Uses the same fields as a .run file, so a run is shown the stats it's counted in once it's over.
    public static RunKind Of(RunState state)
    {
        return new RunKind(state.Players.Count > 1, ModeOf(state.GameMode, state.IsCustomGame, state.AscensionLevel));
    }

    public static RunMode ModeOf(GameMode gameMode, bool isCustomGame, int ascension)
    {
        if (isCustomGame)
        {
            return RunMode.Other;
        }

        return gameMode switch
        {
            GameMode.Standard => ascension <= 8 ? RunMode.A0ToA8 : RunMode.A9ToA10,
            GameMode.Dread => RunMode.Dread,
            _ => RunMode.Other
        };
    }

    // A mode's name in the stats JSON files
    public static string ModeKey(RunMode mode)
    {
        return mode switch
        {
            RunMode.A0ToA8 => "A0-A8",
            RunMode.A9ToA10 => "A9-A10",
            RunMode.Dread => "dread",
            _ => "other"
        };
    }

    // A mode's name in hover tips
    public static string ModeLabel(RunMode mode)
    {
        return mode switch
        {
            RunMode.A0ToA8 => "A0-A8",
            RunMode.A9ToA10 => "A9-A10",
            RunMode.Dread => "Dread",
            _ => "Other"
        };
    }
}

// The runs a stat is shown for: Multiplayer null means singleplayer and multiplayer runs, Mode null means every mode, and
// Character null means every character (otherwise it's a character id, e.g. "CHARACTER.IRONCLAD").
// E.g. All, every singleplayer run, or only A0-A8 singleplayer runs on Ironclad.
public readonly record struct StatCategory(bool? Multiplayer, RunMode? Mode, string? Character = null)
{
    public static readonly StatCategory All = new(null, null);

    // Whether a kind of run is in this category, whichever character it was played on
    public bool Contains(RunKind kind)
    {
        return (Multiplayer == null || Multiplayer == kind.Multiplayer) && (Mode == null || Mode == kind.Mode);
    }

    // How a hover tip names the category, e.g. "All", "All singleplayer" or "Dread multiplayer", with the character first
    // if it's only one character's runs, e.g. "The Ironclad, A0-A8 singleplayer"
    public string Label
    {
        get
        {
            string mode = Mode == null ? "All" : RunKind.ModeLabel(Mode.Value);
            string runs = Multiplayer == null ? mode : $"{mode} {(Multiplayer.Value ? "multiplayer" : "singleplayer")}";
            return Character == null ? runs : $"{CharacterName(Character)}, {runs}";
        }
    }

    // A character's name in the game's language
    private static string CharacterName(string characterId)
    {
        return ModelDb.AllCharacters.FirstOrDefault(character => character.Id.ToString() == characterId)?.Title.GetFormattedText() ?? characterId;
    }
}

// One item's stats (a card, relic, event option or ancient choice), counted separately for each character and kind of run
// so they can be shown for any category
public class CategorizedStats
{
    // Character id -> that character's stats for each kind of run, by RunKind.Index. Only has the characters the item has
    // been counted for.
    private readonly Dictionary<string, Stats[]> _byCharacter = new();

    public IReadOnlyCollection<string> Characters => _byCharacter.Keys;

    // The stats from one character's runs of one kind, to count into while reading run files
    public Stats this[string character, RunKind kind]
    {
        get
        {
            if (!_byCharacter.TryGetValue(character, out Stats[]? byKind))
            {
                byKind = RunKind.AllKinds.Select(_ => new Stats()).ToArray();
                _byCharacter.Add(character, byKind);
            }
            return byKind[kind.Index];
        }
    }

    // The stats summed over every character and kind of run in a category
    public Stats Sum(StatCategory category)
    {
        var total = new Stats();
        if (category.Character == null)
        {
            foreach (Stats[] byKind in _byCharacter.Values)
            {
                AddKinds(total, byKind, category);
            }
        }
        else if (_byCharacter.TryGetValue(category.Character, out Stats[]? byKind))
        {
            AddKinds(total, byKind, category);
        }
        return total;
    }

    private static void AddKinds(Stats total, Stats[] byKind, StatCategory category)
    {
        foreach (RunKind kind in RunKind.AllKinds)
        {
            if (category.Contains(kind))
            {
                total.Add(byKind[kind.Index]);
            }
        }
    }

    // Replaces these stats with a copy of another item's
    public void CopyFrom(CategorizedStats other)
    {
        _byCharacter.Clear();
        foreach (var (character, byKind) in other._byCharacter)
        {
            foreach (RunKind kind in RunKind.AllKinds)
            {
                this[character, kind].Add(byKind[kind.Index]);
            }
        }
    }
}
