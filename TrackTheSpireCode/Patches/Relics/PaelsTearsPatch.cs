using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

[HarmonyPatch(typeof(PaelsTears), nameof(PaelsTears.AfterSideTurnStart))]
public static class PaelsTearsPatch
{
    static void Prefix(PaelsTears __instance, IReadOnlyList<Creature> participants, bool ____hadLeftoverEnergy, out bool __state)
    {
        //Sets __state to whether PaelsTears will give energy this turn.
        //Same trigger conditions as PaelsTears.AfterSideTurnStart: the owner had unspent energy at the end of their last turn
        //(checked in BeforeSideTurnEnd)
        __state = participants.Contains(__instance.Owner.Creature)
            && ____hadLeftoverEnergy
            && RelicEffectHelpers.CanGainEnergy(__instance.Owner);
    }

    static void Postfix(PaelsTears __instance, bool __state)
    {
        if (!__state)
        {
            return;
        }
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { __instance.DynamicVars.Energy.IntValue });
        RelicStatsCache.UpdateCombatStats(__instance.Id.Entry, new List<int> { __instance.DynamicVars.Energy.IntValue });
    }
}
