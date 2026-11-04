using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

[HarmonyPatch(typeof(TwistedFunnel), nameof(TwistedFunnel.BeforeSideTurnStart))]
public static class TwistedFunnelPatch
{
    static void Postfix(TwistedFunnel __instance, IReadOnlyList<Creature> participants, ICombatState combatState)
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
        //Same as BagOfMarbles, Poison blocked by Artifact still counts since TwistedFunnel still applied it (and used up a stack of Artifact).
        //SneckoSkull adds 1 to each of these, but that extra Poison is counted by SneckoSkull so we only count TwistedFunnel's own amount here
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { combatState.HittableEnemies.Count * __instance.DynamicVars["PoisonPower"].IntValue });
    }
}
