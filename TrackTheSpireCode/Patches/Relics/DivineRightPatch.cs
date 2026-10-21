using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Rooms;
using TrackTheSpire.TrackTheSpireCode.Core;

[HarmonyPatch(typeof(DivineRight), nameof(DivineRight.AfterRoomEntered))]
public static class DivineRightPatch
{
    static void Postfix(DivineRight __instance, AbstractRoom room)
    {
        if (room is not CombatRoom)
        {
            return;
        }
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { __instance.DynamicVars.Stars.IntValue });
    }
}
