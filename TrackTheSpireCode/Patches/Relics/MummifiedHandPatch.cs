using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

[HarmonyPatch(typeof(MummifiedHand), nameof(MummifiedHand.AfterCardPlayed))]
public static class MummifiedHandPatch
{
    static void Prefix(MummifiedHand __instance, CardPlay cardPlay, out Dictionary<CardModel, (int energy, int stars)>? __state)
    {
        //Stores the cost of each card in hand before MummifiedHand makes a random one free, or null if MummifiedHand won't trigger.
        __state = null;
        //Same trigger conditions as MummifiedHand.AfterCardPlayed
        if (!CombatManager.Instance.IsInProgress || cardPlay.Card.Owner != __instance.Owner || cardPlay.Card.Type != CardType.Power)
        {
            return;
        }
        __state = RelicEffectHelpers.GetCardCosts(PileType.Hand.GetPile(__instance.Owner).Cards);
    }

    static void Postfix(MummifiedHand __instance, Dictionary<CardModel, (int energy, int stars)>? __state)
    {
        if (__state == null)
        {
            return;
        }
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        //MummifiedHand can pick a card that already costs nothing, in which case no cost was reduced
        (int energy, int stars) costReduced = RelicEffectHelpers.CostReducedSince(__state);
        if (costReduced.energy <= 0 && costReduced.stars <= 0)
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { costReduced.energy, costReduced.stars });
        RelicStatsCache.UpdateCombatStats(__instance.Id.Entry, new List<int> { costReduced.energy, costReduced.stars });
    }
}
