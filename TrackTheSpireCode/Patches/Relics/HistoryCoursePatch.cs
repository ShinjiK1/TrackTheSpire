using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

//At the start of its owner's turn, HistoryCourse plays a copy of the last Attack they played last turn (CardCmd.AutoPlay).
//AutoPlay can still decide not to play the copy (e.g. no enemy to target, or combat is ending), so we note the copy when HistoryCourse
//hands it to AutoPlay, and only count it once AutoPlay is about to play it (Hook.BeforeCardAutoPlayed).
[HarmonyPatch(typeof(HistoryCourse), nameof(HistoryCourse.AfterAutoPrePlayPhaseEntered))]
public static class HistoryCoursePatch
{
    //The local player's HistoryCourse while its hook is running, otherwise null.
    //HistoryCourse calls CardCmd.AutoPlay before its first await, so the call happens while this is set.
    internal static HistoryCourse? Replaying;

    //The copy HistoryCourse last handed to CardCmd.AutoPlay, until it's played
    internal static CardModel? ReplayedCard;

    static void Prefix(HistoryCourse __instance, Player player, out HistoryCourse? __state)
    {
        __state = Replaying;
        if (player != __instance.Owner || __instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        Replaying = __instance;
    }

    static void Postfix(HistoryCourse? __state)
    {
        Replaying = __state;
    }
}

[HarmonyPatch(typeof(CardCmd), nameof(CardCmd.AutoPlay))]
public static class HistoryCourseAutoPlayPatch
{
    static void Prefix(CardModel card)
    {
        HistoryCourse? historyCourse = HistoryCoursePatch.Replaying;
        if (historyCourse == null || card.Owner != historyCourse.Owner)
        {
            return;
        }
        //Only the first card played while HistoryCourse is running is its copy
        HistoryCoursePatch.Replaying = null;
        HistoryCoursePatch.ReplayedCard = card;
    }
}

[HarmonyPatch(typeof(Hook), nameof(Hook.BeforeCardAutoPlayed))]
public static class HistoryCourseCardPatch
{
    static void Prefix(CardModel card)
    {
        if (card != HistoryCoursePatch.ReplayedCard)
        {
            return;
        }
        HistoryCoursePatch.ReplayedCard = null;
        HistoryCourse? historyCourse = card.Owner.GetRelic<HistoryCourse>();
        if (historyCourse == null)
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(historyCourse.Id.Entry, new List<int> { 1 });
        RelicStatsCache.UpdateCombatStats(historyCourse.Id.Entry, new List<int> { 1 });
    }
}
