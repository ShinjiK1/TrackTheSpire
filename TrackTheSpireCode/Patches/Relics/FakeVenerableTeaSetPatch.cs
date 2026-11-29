using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

[HarmonyPatch(typeof(FakeVenerableTeaSet), nameof(FakeVenerableTeaSet.AfterEnergyReset))]
public static class FakeVenerableTeaSetPatch
{
    static void Prefix(FakeVenerableTeaSet __instance, Player player, out bool __state)
    {
        //GainEnergyInNextCombat is cleared once the energy is gained, so check it before the relic runs.
        __state = player == __instance.Owner && __instance.GainEnergyInNextCombat && RelicEffectHelpers.CanGainEnergy(__instance.Owner);
    }

    static void Postfix(FakeVenerableTeaSet __instance, bool __state)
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
    }
}
