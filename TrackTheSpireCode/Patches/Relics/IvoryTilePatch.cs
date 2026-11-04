using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

[HarmonyPatch(typeof(IvoryTile), nameof(IvoryTile.AfterCardPlayed))]
public static class IvoryTilePatch
{
    static void Postfix(IvoryTile __instance, CardPlay cardPlay)
    {
        //Same trigger conditions as IvoryTile.AfterCardPlayed: the card cost at least 3 energy
        if (cardPlay.Card.Owner != __instance.Owner || cardPlay.Resources.EnergyValue < __instance.DynamicVars["EnergyThreshold"].IntValue)
        {
            return;
        }
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        //No energy if this card ended the combat
        if (!RelicEffectHelpers.CanGainEnergy(__instance.Owner))
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { __instance.DynamicVars.Energy.IntValue });
        RelicStatsCache.UpdateCombatStats(__instance.Id.Entry, new List<int> { __instance.DynamicVars.Energy.IntValue });
    }
}
