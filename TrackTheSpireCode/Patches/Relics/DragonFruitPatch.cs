using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

//AfterGoldGained is only called when gold was actually gained, so gold blocked by Ectoplasm doesn't trigger DragonFruit.
[HarmonyPatch(typeof(DragonFruit), nameof(DragonFruit.AfterGoldGained))]
public static class DragonFruitPatch
{
    static void Postfix(DragonFruit __instance, Player player)
    {
        if (player != __instance.Owner)
        {
            return;
        }
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { __instance.DynamicVars.MaxHp.IntValue });
    }
}
