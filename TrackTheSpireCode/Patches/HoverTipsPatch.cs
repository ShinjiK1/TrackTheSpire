﻿using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Cards.Holders;
using MegaCrit.Sts2.Core.Nodes.Events;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.Nodes.Screens;
using MegaCrit.Sts2.Core.Nodes.Screens.RelicCollection;
using MegaCrit.Sts2.Core.Nodes.Screens.Shops;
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

    public static HoverTip Create(string item, string description)
    {
        return new HoverTip(new LocString("static_hover_tips", item + ".title"), description);
    }

    // Removes the tips RelicHoverTipsPatch adds to a relic, found by Id since a tip's Id comes from its title key.
    // The Stats key is shared with the card tip, but that one is only added to card holders, shops and inspect views.
    public static IEnumerable<IHoverTip> WithoutRelicTips(IEnumerable<IHoverTip> hoverTips)
    {
        string runStatsId = Create(Stats, "").Id;
        string winRateId = Create(RelicWinRate, "").Id;
        return hoverTips.Where(tip => tip.Id != runStatsId && tip.Id != winRateId);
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

        list.Add(StatHoverTip.Create(StatHoverTip.RelicWinRate, RunExtract.GetFormattedRelicStats(__instance)));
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

        string description = RunExtract.GetFormattedCardStats(card);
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
            tip = StatHoverTip.Create(StatHoverTip.Ancient, RunExtract.GetFormattedAncientStats(option.Title.LocEntryKey, character));
        }
        // Event choices are saved under their history name, and only ones from the events table are tracked
        // (see RunExtract.EventStats). Others, like DollRoom's relic choices, have no stats and keep the relic's tips.
        else if (option.ShouldSaveChoiceToHistory && option.HistoryName.LocTable == "events")
        {
            tip = StatHoverTip.Create(StatHoverTip.Event, RunExtract.GetFormattedEventStats(option.HistoryName.LocEntryKey));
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