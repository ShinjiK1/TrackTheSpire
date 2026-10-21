using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

[HarmonyPatch(typeof(Lantern), nameof(Lantern.AfterSideTurnStart))]
public static class LanternPatch
{
    static void Postfix(Lantern __instance, IReadOnlyList<Creature> participants)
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
        // No Energy Gain power prevents energy gain, so if the player has it we do not update the energy gained stats
        if (__instance.Owner.Creature.HasPower<NoEnergyGainPower>())
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { __instance.DynamicVars.Energy.IntValue });
    }
}
