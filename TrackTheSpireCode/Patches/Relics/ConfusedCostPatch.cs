using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

//SneckoEye and FakeSneckoEye make their owner Confused, which gives each card they draw a random cost for the rest of combat.
//For every card drawn, we add how much less energy it costs than it would have without Confused (negative if it costs more).
[HarmonyPatch(typeof(ConfusedPower), nameof(ConfusedPower.AfterCardDrawn))]
public static class ConfusedCostPatch
{
    //A card keeps a list of everything that has changed its cost (e.g. other cards that make it cheaper), which Confused adds a random
    //cost to every time the card is drawn. These are the ones Confused added, so they can be left out to get the card's normal cost.
    private static readonly AccessTools.FieldRef<CardEnergyCost, List<LocalCostModifier>> CostModifiersRef =
        AccessTools.FieldRefAccess<CardEnergyCost, List<LocalCostModifier>>("_localModifiers");
    internal static readonly ConditionalWeakTable<LocalCostModifier, object?> ConfusedCosts = new();

    static void Prefix(CardModel card, out int __state)
    {
        //Stores how many things have changed the card's cost before Confused does
        __state = CostModifiersRef(card.EnergyCost).Count;
    }

    static void Postfix(ConfusedPower __instance, CardModel card, int __state)
    {
        Player? player = __instance.Owner.Player;
        if (player == null || player.NetId != LocalContext.NetId)
        {
            return;
        }
        //Confused doesn't change unplayable cards, or other players' cards
        List<LocalCostModifier> costModifiers = CostModifiersRef(card.EnergyCost);
        if (costModifiers.Count <= __state)
        {
            return;
        }
        ConfusedCosts.AddOrUpdate(costModifiers[^1], null);
        //Being Confused twice does nothing more, so with both relics it comes from the one the owner got first
        RelicModel? relic = player.Relics.FirstOrDefault(r => r is SneckoEye or FakeSneckoEye);
        if (relic == null)
        {
            return;
        }
        //X cost cards always spend all of the owner's energy, so Confused doesn't change them (both costs are 0 here)
        int energyGained = CostWithoutConfused(card) - RelicEffectHelpers.GetCardCost(card).energy;
        if (energyGained == 0)
        {
            return;
        }
        List<int> values = relic is SneckoEye ? new List<int> { 0, energyGained } : new List<int> { energyGained };
        RelicStatsCache.UpdateRunStats(relic.Id.Entry, values);
        RelicStatsCache.UpdateCombatStats(relic.Id.Entry, values);
    }

    //What the card would cost right now if Confused had never changed it, including every other cost modifier
    internal static int CostWithoutConfused(CardModel card)
    {
        ref List<LocalCostModifier> costModifiers = ref CostModifiersRef(card.EnergyCost);
        List<LocalCostModifier> allModifiers = costModifiers;
        costModifiers = allModifiers.Where(modifier => !ConfusedCosts.TryGetValue(modifier, out _)).ToList();
        try
        {
            return RelicEffectHelpers.GetCardCost(card).energy;
        }
        finally
        {
            costModifiers = allModifiers;
        }
    }
}

//A copy of a card also copies everything that changed its cost, so the copies of Confused's costs need to be recognized too
[HarmonyPatch(typeof(LocalCostModifier), nameof(LocalCostModifier.Clone))]
public static class ConfusedCostClonePatch
{
    static void Postfix(LocalCostModifier __instance, LocalCostModifier __result)
    {
        if (ConfusedCostPatch.ConfusedCosts.TryGetValue(__instance, out _))
        {
            ConfusedCostPatch.ConfusedCosts.AddOrUpdate(__result, null);
        }
    }
}
