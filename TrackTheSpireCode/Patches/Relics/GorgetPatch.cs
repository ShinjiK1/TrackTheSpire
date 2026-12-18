using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Rooms;
using TrackTheSpire.TrackTheSpireCode.Core;

//Gorget gives its owner Plating at the start of each combat
[HarmonyPatch(typeof(Gorget), nameof(Gorget.AfterRoomEntered))]
public static class GorgetPatch
{
    static void Postfix(Gorget __instance, AbstractRoom room)
    {
        if (room is not CombatRoom)
        {
            return;
        }
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { __instance.DynamicVars["PlatingPower"].IntValue });
    }
}
