using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

[HarmonyPatch(typeof(SealOfGold), nameof(SealOfGold.AfterSideTurnStart))]
public static class SealOfGoldPatch
{
    static void Prefix(SealOfGold __instance, IReadOnlyList<Creature> participants, out (int gold, int energy) __state)
    {
        //Sets __state to the gold SealOfGold spends and the energy it gives this turn.
        //It's checked here because SealOfGold spends the gold, so it can't be checked afterwards.
        __state = (0, 0);
        //Same trigger conditions as SealOfGold.AfterSideTurnStart: the start of every one of the owner's turns, if they can pay
        if (!participants.Contains(__instance.Owner.Creature) || __instance.Owner.Gold < __instance.DynamicVars.Gold.IntValue)
        {
            return;
        }
        //The gold is always spent (PlayerCmd.LoseGold), even if the energy can't be gained
        int energy = RelicEffectHelpers.CanGainEnergy(__instance.Owner) ? __instance.DynamicVars.Energy.IntValue : 0;
        __state = (__instance.DynamicVars.Gold.IntValue, energy);
    }

    static void Postfix(SealOfGold __instance, (int gold, int energy) __state)
    {
        if (__state.gold <= 0)
        {
            return;
        }
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { __state.gold, __state.energy });
        RelicStatsCache.UpdateCombatStats(__instance.Id.Entry, new List<int> { __state.gold, __state.energy });
    }
}
