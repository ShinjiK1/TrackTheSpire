﻿﻿using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Multiplayer.Game.Lobby;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Cards.Holders;
using MegaCrit.Sts2.Core.Nodes.Events;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.Nodes.Screens;
using MegaCrit.Sts2.Core.Nodes.Screens.CardLibrary;
using MegaCrit.Sts2.Core.Nodes.Screens.CharacterSelect;
using MegaCrit.Sts2.Core.Nodes.Screens.MainMenu;
using MegaCrit.Sts2.Core.Nodes.Screens.RelicCollection;
using MegaCrit.Sts2.Core.Nodes.Screens.RunHistoryScreen;
using MegaCrit.Sts2.Core.Nodes.Screens.Shops;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.sts2.Core.Nodes.TopBar;
using TrackTheSpire.TrackTheSpireCode.Core;

namespace TrackTheSpire.TrackTheSpireCode.Patches;

// Makes our stat tips. Each kind of tip needs its own title key in static_hover_tips.json: the game treats tips with the
// same title key as duplicates and only shows the last one (IHoverTip.RemoveDupes), e.g. a relic's run stats and win rate.
public static class StatHoverTip
{
    public const string Stats = "TrackTheSpire-Stat_Hovertip";
    public const string RelicWinRate = "TrackTheSpire-Relic_Win_Rate_Hovertip";
    public const string Event = "TrackTheSpire-Event_Hovertip";
    public const string Ancient = "TrackTheSpire-Ancient_Hovertip";
    public const string Character = "TrackTheSpire-Character_Hovertip";

    public static HoverTip Create(string item, string description)
    {
        return new HoverTip(new LocString("static_hover_tips", item + ".title"), description);
    }

    // The category pick and win rate tips show stats from: the one chosen in the mod config, or with Current Game Mode the
    // run's own kind (its game mode, singleplayer or multiplayer). Filter By Character narrows either one down to the local
    // player's character. Outside a run, and on screens that aren't part of the run even when opened from the pause menu
    // (see MenuScreenPatch), Current Game Mode shows every run and there's no character to filter by.
    public static StatCategory CategoryToShow()
    {
        if (MenuScreenPatch.IsShowingMenuScreen || RunStartedPatch.GetState(RunManager.Instance) is not { } state)
        {
            return TrackTheSpireConfig.ChosenCategory ?? StatCategory.All;
        }

        StatCategory category = CategoryFor(RunKind.Of(state));
        return TrackTheSpireConfig.FilterStatsByCharacter
            ? category with { Character = LocalContext.GetMe(state.Players)?.Character.Id.ToString() }
            : category;
    }

    // The category of the run a character select screen is setting up: its mode and ascension, and whether it's a
    // multiplayer lobby. Its tips only show character win rates, which don't need filtering by character.
    public static StatCategory CategoryFor(StartRunLobby lobby)
    {
        return CategoryFor(new RunKind(lobby.NetService.Type.IsMultiplayer(),
            RunKind.ModeOf(lobby.GameMode, lobby.IsCustom, lobby.Ascension)));
    }

    // The category chosen in the mod config, or with Current Game Mode this kind of run's own
    private static StatCategory CategoryFor(RunKind kind)
    {
        return TrackTheSpireConfig.ChosenCategory ?? new StatCategory(kind.Multiplayer, kind.Mode);
    }

    // Removes the tips RelicHoverTipsPatch adds to a relic, found by Id since a tip's Id comes from its title key.
    // The Stats key is shared with the card tip, but that one is only added to card holders, shops and inspect views.
    public static IEnumerable<IHoverTip> WithoutRelicTips(IEnumerable<IHoverTip> hoverTips)
    {
        string runStatsId = Create(Stats, "").Id;
        string winRateId = Create(RelicWinRate, "").Id;
        return hoverTips.Where(tip => tip.Id != runStatsId && tip.Id != winRateId);
    }

    public static HoverTip CreateWithTitle(LocString title, string description)
    {
        return new HoverTip(title, description);
    }
}

[HarmonyPatch(typeof(RelicModel), nameof(RelicModel.HoverTips), MethodType.Getter)]
public static class  RelicHoverTipsPatch
{
    public static void Postfix(RelicModel __instance, ref IEnumerable<IHoverTip> __result)
    {
        MainFile.Logger.Info("Running patch for, " + __instance.Title);

        var list = __result.ToList();

        // The relic collection isn't tied to any run, so it only gets the win rate tip, which covers every run
        if (!RelicCollectionHoverPatch.IsShowingHoverTip)
        {
            // Relics on the run history screen show that run's stats from its stats file, the rest show the current run's
            string description = RunHistoryStats.IsShownRelic(__instance)
                ? RunHistoryStats.GetFormattedDescription(__instance.Id.Entry)
                : RelicStatsCache.GetFormattedDescription(__instance.Id.Entry);
            list.Add(StatHoverTip.Create(StatHoverTip.Stats, description));
        }

        list.Add(StatHoverTip.Create(StatHoverTip.RelicWinRate, RunExtract.GetFormattedRelicStats(__instance, StatHoverTip.CategoryToShow())));
        __result = list;
    }
}

// Marks while a relic collection entry is building its tip, since RelicModel.HoverTips can't tell where it's shown.
// OnFocus reads relic.HoverTips synchronously; it's protected, so it's named by string.
[HarmonyPatch(typeof(NRelicCollectionEntry), "OnFocus")]
public static class RelicCollectionHoverPatch
{
    public static bool IsShowingHoverTip { get; private set; }

    static void Prefix()
    {
        IsShowingHoverTip = true;
    }

    // A finalizer runs even if OnFocus throws, so the flag can't get stuck on and hide stats everywhere else
    static void Finalizer()
    {
        IsShowingHoverTip = false;
    }
}

// Keeps track of the screens whose tips show stats from every run, since they aren't part of the current run even when
// opened from the pause menu: the card library and relic collection (the compendium), and the run history. Submenus
// stay loaded once opened and are hidden when closed (NSubmenuStack.Pop), so one is showing while it's visible.
[HarmonyPatch(typeof(NSubmenuStack), nameof(NSubmenuStack.Push))]
public static class MenuScreenPatch
{
    private static readonly List<NSubmenu> Screens = new();

    public static bool IsShowingMenuScreen
    {
        get
        {
            // The main menu's screens are freed when a run starts
            Screens.RemoveAll(screen => !GodotObject.IsInstanceValid(screen));
            return Screens.Any(screen => screen.IsVisibleInTree());
        }
    }

    static void Postfix(NSubmenu screen)
    {
        if (screen is NCardLibrary or NRelicCollection or NRunHistory && !Screens.Contains(screen))
        {
            Screens.Add(screen);
        }
    }
}

// Patches the tip display rather than CardModel.HoverTips, since only the display knows what's being hovered
[HarmonyPatch(typeof(NHoverTipSet), nameof(NHoverTipSet.CreateAndShow), typeof(Control), typeof(IEnumerable<IHoverTip>), typeof(HoverTipAlignment))]
public static class CardHoverTipsPatch
{
    public static void Prefix(Control owner, ref IEnumerable<IHoverTip> hoverTips)
    {
        CardModel? card = GetCardToShowStatsFor(owner);
        if (card == null)
        {
            return;
        }

        string description = RunExtract.GetFormattedCardStats(card, StatHoverTip.CategoryToShow());
        hoverTips = hoverTips.Append(StatHoverTip.Create(StatHoverTip.Stats, description));
    }

    private static CardModel? GetCardToShowStatsFor(Control owner)
    {
        return owner switch
        {
            NHandCardHolder => null,
            NCardHolder holder => holder.CardNode?.Model,
            // The shop and inspect view don't use card holders, so the slot or screen itself owns the tip
            NMerchantCard { Entry: MerchantCardEntry { CreationResult: { } creationResult } } => creationResult.Card,
            NInspectCardScreen inspectScreen => inspectScreen.GetNodeOrNull<NCard>("Card")?.Model,
            _ => null,
        };
    }
}

// Event and ancient options both use NEventOptionButton, which owns its tip (OnFocus, only for unlocked options)
[HarmonyPatch(typeof(NHoverTipSet), nameof(NHoverTipSet.CreateAndShow), typeof(Control), typeof(IEnumerable<IHoverTip>), typeof(HoverTipAlignment))]
public static class EventOptionHoverTipsPatch
{
    public static void Prefix(Control owner, ref IEnumerable<IHoverTip> hoverTips)
    {
        // The proceed button at the end of an event isn't a choice
        if (owner is not NEventOptionButton { Option.IsProceed: false } button)
        {
            return;
        }

        EventOption option = button.Option;
        HoverTip tip;
        if (button.Event is AncientEventModel)
        {
            // Ancient choices are saved under their title, some per character (see RunExtract.AncientStats)
            string? character = button.Event.Owner?.Character.Id.ToString();
            tip = StatHoverTip.Create(StatHoverTip.Ancient, RunExtract.GetFormattedAncientStats(option.Title.LocEntryKey, character, StatHoverTip.CategoryToShow()));
        }
        // Event choices are saved under their history name, and only ones from the events table are tracked
        // (see RunExtract.EventStats). Others, like DollRoom's relic choices, have no stats and keep the relic's tips.
        else if (option.ShouldSaveChoiceToHistory && option.HistoryName.LocTable == "events")
        {
            tip = StatHoverTip.Create(StatHoverTip.Event, RunExtract.GetFormattedEventStats(option.HistoryName.LocEntryKey, StatHoverTip.CategoryToShow()));
        }
        else
        {
            return;
        }

        // Options that give a relic show that relic's tips (relic.HoverTips), including our relic stats and win rate.
        // Only the choice's own stats are shown, so they aren't confused with the relic's.
        hoverTips = StatHoverTip.WithoutRelicTips(hoverTips).Append(tip);
    }
}

// The character portrait in the top bar shows the game's ascension tip; this adds the local player's character win rate
[HarmonyPatch(typeof(NHoverTipSet), nameof(NHoverTipSet.CreateAndShow), typeof(Control), typeof(IEnumerable<IHoverTip>), typeof(HoverTipAlignment))]
public static class CharacterPortraitHoverTipsPatch
{
    public static void Prefix(Control owner, ref IEnumerable<IHoverTip> hoverTips)
    {
        if (owner is not NTopBarPortraitTip || LocalContext.GetMe(RunStartedPatch.GetState(RunManager.Instance)) is not { } player)
        {
            return;
        }

        string description = RunExtract.GetFormattedCharacterStats(player.Character.Id.ToString(), StatHoverTip.CategoryToShow());
        hoverTips = hoverTips.Append(StatHoverTip.Create(StatHoverTip.Character, description));
    }
}

// On a character select screen (standard, Dread, Blitz and custom runs all use these buttons), shows the selected
// character's win rate in a tip that stays up while it's selected. Checked every frame, so the tip follows the lobby's
// ascension as it changes (also when the host changes it in multiplayer), and goes away when another character is picked
// or the screen is closed (submenus are only hidden, and hidden nodes still process).
[HarmonyPatch(typeof(NCharacterSelectButton), nameof(NCharacterSelectButton._Process))]
public static class CharacterSelectTipPatch
{
    // The tip has its own owner node, since the button removes its own tips when the cursor leaves it (OnUnfocus)
    private const string TipOwnerName = "TrackTheSpireCharacterStatsTipOwner";

    // Gap between the tip and the row of character buttons
    private const float TipMargin = 20f;

    private static readonly AccessTools.FieldRef<NCharacterSelectButton, ICharacterSelectButtonDelegate?> Delegate =
        AccessTools.FieldRefAccess<NCharacterSelectButton, ICharacterSelectButtonDelegate?>("_delegate");

    // The tip's text box, which the game itself moves to place a tip (NHoverTipSet.SetAlignment)
    private static readonly AccessTools.FieldRef<NHoverTipSet, VFlowContainer> TextContainer =
        AccessTools.FieldRefAccess<NHoverTipSet, VFlowContainer>("_textHoverTipContainer");

    private static Control? _tipOwner;
    private static NHoverTipSet? _tip;
    private static string? _tipDescription;
    private static bool _loggedError;

    static void Postfix(NCharacterSelectButton __instance)
    {
        try
        {
            Update(__instance);
        }
        catch (Exception e)
        {
            // Runs every frame, so only log once
            if (!_loggedError)
            {
                _loggedError = true;
                MainFile.Logger.Warn($"Failed to show character select stats: {e}");
            }
        }
    }

    private static void Update(NCharacterSelectButton button)
    {
        Control? owner = button.GetNodeOrNull<Control>(TipOwnerName);
        StartRunLobby? lobby = Delegate(button)?.Lobby;
        bool show = button.IsSelected && !button.IsRandom && !button.IsLocked && button.IsVisibleInTree() && lobby != null;

        if (!show)
        {
            // Only this button's own tip; another button may be showing the current one
            if (owner != null && owner == _tipOwner)
            {
                HideTip();
            }
            return;
        }

        if (owner == null)
        {
            owner = new Control { Name = TipOwnerName, MouseFilter = Control.MouseFilterEnum.Ignore };
            button.AddChild(owner);
        }

        string description = RunExtract.GetFormattedCharacterStats(button.Character.Id.ToString(), StatHoverTip.CategoryFor(lobby!));
        if (owner != _tipOwner || description != _tipDescription || _tip == null || !GodotObject.IsInstanceValid(_tip))
        {
            HideTip();
            // Replaces any tip this owner already has
            _tip = NHoverTipSet.CreateAndShow(owner, StatHoverTip.Create(StatHoverTip.Character, description));
            _tipOwner = owner;
            _tipDescription = description;
        }

        // Placed every frame, so it follows the buttons, e.g. while the screen slides in
        if (_tip != null && GodotObject.IsInstanceValid(_tip))
        {
            PlaceBesideButtons(_tip, button);
        }
    }

    // Puts the tip beside the row of character buttons (all of them, so it doesn't cover any), vertically centered on it:
    // to the right of the row, or to the left if there's no room on the right
    private static void PlaceBesideButtons(NHoverTipSet tip, NCharacterSelectButton button)
    {
        if (button.GetParent() is not Control row)
        {
            return;
        }

        // From the buttons' layout positions, which (unlike their global rects) don't change as a hovered button grows
        Rect2? buttons = null;
        foreach (NCharacterSelectButton other in row.GetChildren().OfType<NCharacterSelectButton>())
        {
            if (other.Visible)
            {
                Rect2 rect = new(other.Position, other.Size);
                buttons = buttons?.Merge(rect) ?? rect;
            }
        }

        if (buttons == null)
        {
            return;
        }

        Rect2 rowRect = row.GetGlobalTransform() * buttons.Value;
        Control text = TextContainer(tip);
        Vector2 size = text.Size;

        float x = rowRect.End.X + TipMargin;
        if (x + size.X > button.GetViewportRect().Size.X)
        {
            x = rowRect.Position.X - TipMargin - size.X;
        }

        text.GlobalPosition = new Vector2(x, rowRect.Position.Y + (rowRect.Size.Y - size.Y) / 2);
    }

    private static void HideTip()
    {
        if (_tipOwner != null && GodotObject.IsInstanceValid(_tipOwner))
        {
            NHoverTipSet.Remove(_tipOwner);
        }
        _tipOwner = null;
        _tip = null;
        _tipDescription = null;
    }
}