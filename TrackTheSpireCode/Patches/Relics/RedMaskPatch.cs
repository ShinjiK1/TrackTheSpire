using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

[HarmonyPatch(typeof(RedMask), nameof(RedMask.BeforeSideTurnStart))]
public static class RedMaskPatch
{
    static void Postfix(RedMask __instance, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (!participants.Contains(__instance.Owner.Creature))
        {
            return;
        }
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        PlayerCombatState? playerCombatState = __instance.Owner.PlayerCombatState;
        if (playerCombatState == null)
        {
            return;
        }
        if (playerCombatState.TurnNumber > 1)
        {
            return;
        }
        //Same as BagOfMarbles, Weak blocked by Artifact still counts since RedMask still applied it (and used up a stack of Artifact)
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { combatState.HittableEnemies.Count * __instance.DynamicVars["WeakPower"].IntValue });
    }
}
