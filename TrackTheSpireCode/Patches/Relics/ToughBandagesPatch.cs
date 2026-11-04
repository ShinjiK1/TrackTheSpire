using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

[HarmonyPatch(typeof(ToughBandages), nameof(ToughBandages.AfterCardDiscarded))]
public static class ToughBandagesPatch
{
    static void Postfix(ToughBandages __instance, CardModel card)
    {
        //Same trigger conditions as ToughBandages.AfterCardDiscarded: only cards discarded during the player's turn
        if (card.Owner != __instance.Owner || __instance.Owner.Creature.Side != __instance.Owner.Creature.CombatState?.CurrentSide)
        {
            return;
        }
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        if (!RelicEffectHelpers.CanGainBlock(__instance.Owner.Creature))
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { __instance.DynamicVars.Block.IntValue });
        RelicStatsCache.UpdateCombatStats(__instance.Id.Entry, new List<int> { __instance.DynamicVars.Block.IntValue });
    }
}
