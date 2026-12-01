using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

//The game only calls AfterModifyingBlockAmount on PaelsLegion when it doubled the block (Hook.ModifyBlock lists it as a modifier),
//and modifiedAmount is the final amount after every modifier.
[HarmonyPatch(typeof(PaelsLegion), nameof(PaelsLegion.AfterModifyingBlockAmount))]
public static class PaelsLegionPatch
{
    static void Postfix(PaelsLegion __instance, decimal modifiedAmount)
    {
        if (modifiedAmount <= 0m)
        {
            return;
        }
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        //PaelsLegion's multiplier is always 2, so the block without it is half the final block.
        //Block is rounded down when it's gained (Creature.GainBlockInternal), so only count the extra block that was actually gained.
        int extraBlock = (int)modifiedAmount - (int)(modifiedAmount / 2m);
        if (extraBlock <= 0)
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { extraBlock });
        RelicStatsCache.UpdateCombatStats(__instance.Id.Entry, new List<int> { extraBlock });
    }
}
