using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Rooms;
using TrackTheSpire.TrackTheSpireCode.Core;

[HarmonyPatch(typeof(Vajra), nameof(Vajra.AfterRoomEntered))]
public static class VajraPatch
{
    static void Postfix(Vajra __instance, AbstractRoom room)
    {
        if (room is not CombatRoom)
        {
            return;
        }
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        //RuinedHelmet can double this Strength, but that extra Strength comes from RuinedHelmet so we only count Vajra's own amount here
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { __instance.DynamicVars.Strength.IntValue });
    }
}
