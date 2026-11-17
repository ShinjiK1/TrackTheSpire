using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

//OnSacrifice runs when the owner picks PaelsWing's "Sacrifice" option instead of a card reward
[HarmonyPatch(typeof(PaelsWing), nameof(PaelsWing.OnSacrifice))]
public static class PaelsWingPatch
{
    static void Prefix(PaelsWing __instance, out bool __state)
    {
        //Sets __state to whether this sacrifice gives a relic. OnSacrifice increments RewardsSacrificed before checking it,
        //and gives a relic every time it reaches a multiple of Sacrifices.
        __state = (__instance.RewardsSacrificed + 1) % __instance.DynamicVars["Sacrifices"].IntValue == 0;
    }

    static void Postfix(PaelsWing __instance, bool __state)
    {
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { 1, __state ? 1 : 0 });
    }
}
