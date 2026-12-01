using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

[HarmonyPatch(typeof(PollinousCore), nameof(PollinousCore.ModifyHandDraw))]
public static class PollinousCorePatch
{
    static void Postfix(PollinousCore __instance, Player player, decimal count)
    {
        //ModifyHandDraw is only run once per turn (for the start of turn hand draw)
        if (player != __instance.Owner)
        {
            return;
        }
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        //Same trigger condition as PollinousCore.ModifyHandDraw. TurnsSeen goes up before the hand draw (BeforeHandDraw)
        //and is only reset after it (AfterModifyingHandDraw), so it's still at the threshold here.
        if (__instance.TurnsSeen < __instance.DynamicVars["Turns"].IntValue)
        {
            return;
        }
        int additionalCards = RelicEffectHelpers.AdditionalHandDrawCards(__instance.Owner, count, __instance.DynamicVars.Cards.IntValue);
        if (additionalCards <= 0)
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { additionalCards });
        RelicStatsCache.UpdateCombatStats(__instance.Id.Entry, new List<int> { additionalCards });
    }
}
