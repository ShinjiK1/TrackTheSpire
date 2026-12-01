using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

//Once per combat, if its owner ends a turn without playing a card, PaelsEye exhausts their hand (BeforeSideTurnEndEarly)
//and gives them an extra turn (AfterTakingExtraTurn).
[HarmonyPatch(typeof(PaelsEye), nameof(PaelsEye.BeforeSideTurnEndEarly))]
public static class PaelsEyeExhaustPatch
{
    //AnyCardsPlayedThisTurn is private, so it's called through a delegate
    private static readonly Func<PaelsEye, bool> AnyCardsPlayedThisTurn =
        AccessTools.MethodDelegate<Func<PaelsEye, bool>>(AccessTools.Method(typeof(PaelsEye), "AnyCardsPlayedThisTurn"));

    static void Prefix(PaelsEye __instance, IEnumerable<Creature> participants, bool ____usedThisCombat, bool ____wasOwnerPartOfLastPlayerTurn, out List<CardModel>? __state)
    {
        //Sets __state to the cards PaelsEye is about to exhaust (the owner's hand), or null if it won't trigger.
        __state = null;
        //Same trigger conditions as PaelsEye.BeforeSideTurnEndEarly
        if (!participants.Contains(__instance.Owner.Creature) || ____usedThisCombat || AnyCardsPlayedThisTurn(__instance) || !____wasOwnerPartOfLastPlayerTurn)
        {
            return;
        }
        __state = PileType.Hand.GetPile(__instance.Owner).Cards.ToList();
    }

    static void Postfix(PaelsEye __instance, ref Task __result, List<CardModel>? __state)
    {
        if (__state == null || __state.Count == 0)
        {
            return;
        }
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        __result = UpdateStatsAfterExhaust(__instance, __result, __state);
    }

    //The hand is exhausted one card at a time over several awaits, and CardCmd.Exhaust stops exhausting once combat is ending
    //(e.g. if an exhaust effect kills the last enemy), so wait for it to finish and count the cards that actually were exhausted.
    private static async Task UpdateStatsAfterExhaust(PaelsEye paelsEye, Task exhaustTask, List<CardModel> hand)
    {
        await exhaustTask;
        int cardsExhausted = hand.Count(card => card.Pile?.Type == PileType.Exhaust);
        if (cardsExhausted <= 0)
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(paelsEye.Id.Entry, new List<int> { cardsExhausted, 0 });
    }
}

//The game only calls AfterTakingExtraTurn on the model that gave the extra turn (Hook.AfterTakingExtraTurn)
[HarmonyPatch(typeof(PaelsEye), nameof(PaelsEye.AfterTakingExtraTurn))]
public static class PaelsEyeExtraTurnPatch
{
    static void Postfix(PaelsEye __instance, Player player)
    {
        if (player != __instance.Owner)
        {
            return;
        }
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { 0, 1 });
    }
}
