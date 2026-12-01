using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.FoolArrows;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

[HarmonyPatch(typeof(Twine), nameof(Twine.AfterArrowDislodged))]
public static class TwinePatch
{
    static void Postfix(Twine __instance, ArrowSlot arrow)
    {
        //Same trigger conditions as Twine.AfterArrowDislodged: one of the owner's arrows was dislodged
        if (arrow.owner != __instance.Owner)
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
