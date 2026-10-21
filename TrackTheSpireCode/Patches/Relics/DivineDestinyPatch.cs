using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

[HarmonyPatch(typeof(DivineDestiny), nameof(DivineDestiny.AfterSideTurnStart))]
public static class DivineDestinyPatch
{
    static void Postfix(DivineDestiny __instance, IReadOnlyList<Creature> participants)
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
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { __instance.DynamicVars.Stars.IntValue });
    }
}
