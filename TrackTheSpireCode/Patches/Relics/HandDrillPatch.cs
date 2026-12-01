using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

[HarmonyPatch(typeof(HandDrill), nameof(HandDrill.AfterBlockBroken))]
public static class HandDrillPatch
{
    static void Prefix(HandDrill __instance, Creature target, Creature? breaker, out bool __state)
    {
        //Same trigger conditions as HandDrill.AfterBlockBroken (its owner or their pet broke an enemy's block), checked before the Vulnerable is applied.
        //Powers can't be applied once combat is ending (PowerCmd.Apply), e.g. if the hit that broke the block killed the last enemy, or to a creature that can't receive powers.
        //Like BagOfMarbles, Vulnerable blocked by Artifact still counts since HandDrill still applied it (and used up a stack of Artifact).
        __state = (breaker == __instance.Owner.Creature || breaker?.PetOwner == __instance.Owner) && !target.IsPlayer
            && !CombatManager.Instance.IsEnding && target.CanReceivePowers;
    }

    static void Postfix(HandDrill __instance, bool __state)
    {
        if (!__state)
        {
            return;
        }
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { __instance.DynamicVars.Vulnerable.IntValue });
        RelicStatsCache.UpdateCombatStats(__instance.Id.Entry, new List<int> { __instance.DynamicVars.Vulnerable.IntValue });
    }
}
