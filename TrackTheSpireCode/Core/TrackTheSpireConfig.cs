using BaseLib.Config;

namespace TrackTheSpire.TrackTheSpireCode.Core;

// The choices in the config's game mode dropdown: Current Game Mode, then every category the stats are tracked in. BaseLib
// labels each one from settings_ui.json (TRACKTHESPIRE-STATS_GAME_MODE.<value name>) and saves the chosen value by name,
// so don't rename these.
public enum GameModeOption
{
    CurrentGameMode,
    All,
    AllSingleplayer,
    AllMultiplayer,
    SingleplayerA0ToA8,
    SingleplayerA9ToA10,
    SingleplayerDread,
    SingleplayerOther,
    MultiplayerA0ToA8,
    MultiplayerA9ToA10,
    MultiplayerDread,
    MultiplayerOther
}

// TrackTheSpire's tab in BaseLib's mod config screen, registered in MainFile. BaseLib builds a row for each static
// property (a dropdown for an enum, a checkbox for a bool), labelled from localization/eng/settings_ui.json (TRACKTHESPIRE-<PROPERTY_NAME>.title,
// .hover.desc), and saves them to mod_configs/TrackTheSpire.cfg in the game's user data folder.
public class TrackTheSpireConfig : SimpleModConfig
{
    // Which runs the pick and win rate tips show stats from (see StatHoverTip.CategoryToShow)
    [ConfigHoverTip]
    public static GameModeOption StatsGameMode { get; set; } = GameModeOption.CurrentGameMode;

    // Whether those tips only show stats from runs on the current run's character, on top of the game mode chosen above
    [ConfigHoverTip]
    public static bool FilterStatsByCharacter { get; set; } = false;

    // The category chosen in the dropdown, shown everywhere, or null for Current Game Mode (which follows the run)
    public static StatCategory? ChosenCategory => StatsGameMode switch
    {
        GameModeOption.All => StatCategory.All,
        GameModeOption.AllSingleplayer => new StatCategory(false, null),
        GameModeOption.AllMultiplayer => new StatCategory(true, null),
        GameModeOption.SingleplayerA0ToA8 => new StatCategory(false, RunMode.A0ToA8),
        GameModeOption.SingleplayerA9ToA10 => new StatCategory(false, RunMode.A9ToA10),
        GameModeOption.SingleplayerDread => new StatCategory(false, RunMode.Dread),
        GameModeOption.SingleplayerOther => new StatCategory(false, RunMode.Other),
        GameModeOption.MultiplayerA0ToA8 => new StatCategory(true, RunMode.A0ToA8),
        GameModeOption.MultiplayerA9ToA10 => new StatCategory(true, RunMode.A9ToA10),
        GameModeOption.MultiplayerDread => new StatCategory(true, RunMode.Dread),
        GameModeOption.MultiplayerOther => new StatCategory(true, RunMode.Other),
        _ => null
    };
}
