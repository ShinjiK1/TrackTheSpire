using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

//The game only calls AfterModifyingBlockAmount on Vambrace when it doubled the block, and modifiedAmount is the final block after every modifier.
[HarmonyPatch(typeof(Vambrace), nameof(Vambrace.AfterModifyingBlockAmount))]
public static class VambracePatch
{
    static void Postfix(Vambrace __instance, decimal modifiedAmount, CardModel? cardSource)
    {
        //Same conditions as Vambrace.AfterModifyingBlockAmount
        if (modifiedAmount <= 0m || cardSource == null)
        {
            return;
        }
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        //Vambrace's multiplier is always 2, so the block without it is half the final block.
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
