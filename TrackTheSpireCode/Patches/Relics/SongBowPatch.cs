using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Rooms;
using TrackTheSpire.TrackTheSpireCode.Core;

//SongBow gives its owner Aim at the start of each combat
[HarmonyPatch(typeof(SongBow), nameof(SongBow.AfterRoomEntered))]
public static class SongBowPatch
{
    static void Postfix(SongBow __instance, AbstractRoom room)
    {
        if (room is not CombatRoom)
        {
            return;
        }
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { __instance.DynamicVars["AimPower"].IntValue });
    }
}
