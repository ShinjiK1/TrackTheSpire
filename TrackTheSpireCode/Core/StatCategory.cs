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

// The runs a stat is shown for: Multiplayer null means singleplayer and multiplayer runs, Mode null means every mode.
// E.g. All, every singleplayer run, or only A0-A8 singleplayer runs.
public readonly record struct StatCategory(bool? Multiplayer, RunMode? Mode)
{
    public static readonly StatCategory All = new(null, null);

    public bool Contains(RunKind kind)
    {
        return (Multiplayer == null || Multiplayer == kind.Multiplayer) && (Mode == null || Mode == kind.Mode);
    }

    // How a hover tip names the category, e.g. "All", "All singleplayer" or "Dread multiplayer"
    public string Label
    {
        get
        {
            string mode = Mode == null ? "All" : RunKind.ModeLabel(Mode.Value);
            return Multiplayer == null ? mode : $"{mode} {(Multiplayer.Value ? "multiplayer" : "singleplayer")}";
        }
    }
}

// One item's stats (a card, relic, event option or ancient choice), counted separately for each kind of run so they can
// be shown for any category
public class CategorizedStats
{
    private readonly Stats[] _byKind = RunKind.AllKinds.Select(_ => new Stats()).ToArray();

    // The stats from one kind of run, to count into while reading run files
    public Stats this[RunKind kind] => _byKind[kind.Index];

    // The stats summed over every kind of run in a category
    public Stats Sum(StatCategory category)
    {
        var total = new Stats();
        foreach (RunKind kind in RunKind.AllKinds)
        {
            if (category.Contains(kind))
            {
                total.Add(this[kind]);
            }
        }
        return total;
    }
}
