using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Rooms;
using TrackTheSpire.TrackTheSpireCode.Core;

//MawBank gives gold every time its owner enters a room, until they buy something from a merchant
[HarmonyPatch(typeof(MawBank), nameof(MawBank.AfterRoomEntered))]
public static class MawBankPatch
{
    static void Postfix(MawBank __instance, AbstractRoom room)
    {
        //Same trigger conditions as MawBank.AfterRoomEntered
        if (__instance.Owner.RunState.BaseRoom != room || __instance.HasItemBeenBought)
        {
            return;
        }
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        // Ectoplasm relic prevents gold gain, so if the player has it we do not update the gold gained stats anymore
        if (__instance.Owner.GetRelic<Ectoplasm>() != null)
        {
            return;
        }
        //BowlerHat can increase this gold, but that extra gold is counted by BowlerHat so we only count MawBank's own amount here
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { __instance.DynamicVars.Gold.IntValue });
    }
}
