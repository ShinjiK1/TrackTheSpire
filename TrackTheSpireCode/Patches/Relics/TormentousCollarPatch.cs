using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Rooms;
using TrackTheSpire.TrackTheSpireCode.Core;

[HarmonyPatch(typeof(TormentousCollar), nameof(TormentousCollar.BeforeSideTurnStart))]
public static class TormentousCollarPatch
{
    static void Postfix(TormentousCollar __instance, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        //Same trigger conditions as TormentousCollar.BeforeSideTurnStart: the owner's first turn of an elite combat
        AbstractRoom? currentRoom = __instance.Owner.RunState.CurrentRoom;
        if (currentRoom == null || currentRoom.RoomType != RoomType.Elite || !participants.Contains(__instance.Owner.Creature))
        {
            return;
        }
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        PlayerCombatState? playerCombatState = __instance.Owner.PlayerCombatState;
        if (playerCombatState == null || playerCombatState.TurnNumber > 1)
        {
            return;
        }
        //Same as RedMask, Weak blocked by Artifact still counts since TormentousCollar still applied it (and used up a stack of Artifact)
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { combatState.HittableEnemies.Count * __instance.DynamicVars.Weak.IntValue });
    }
}
