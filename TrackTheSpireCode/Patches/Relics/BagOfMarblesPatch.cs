using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

[HarmonyPatch(typeof(BagOfMarbles), nameof(BagOfMarbles.BeforeSideTurnStart))]
public static class BagOfMarblesPatch
{
    static void Postfix(BagOfMarbles __instance, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (CombatManager.Instance == null || !CombatManager.Instance.IsInProgress)
        {
            return;
        }
        //Not sure if this line is needed or not
        if (!LocalContext.NetId.HasValue)
        {
            return;
        }
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        //Same condition as BagOfMarbles.BeforeSideTurnStart: the player's own turn number, not the round number
        //(they differ when the player takes an extra turn)
        if (participants.Contains(__instance.Owner.Creature) && __instance.Owner.PlayerCombatState?.TurnNumber <= 1)
        {
            RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { combatState.HittableEnemies.Count });
        }
    }
}
