using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

//SneckoEye's run and combat stats are both { additional cards drawn, net energy from Confused }. This counts the cards, and
//ConfusedCostPatch counts the energy.
[HarmonyPatch(typeof(SneckoEye), nameof(SneckoEye.ModifyHandDraw))]
public static class SneckoEyePatch
{
    static void Postfix(SneckoEye __instance, Player player, decimal count)
    {
        //ModifyHandDraw is only run once per turn (for the start of turn hand draw), and SneckoEye adds to it every turn.
        if (player != __instance.Owner)
        {
            return;
        }
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        if (__instance.Owner.PlayerCombatState == null)
        {
            return;
        }
        int additionalCards = RelicEffectHelpers.AdditionalHandDrawCards(__instance.Owner, count, __instance.DynamicVars.Cards.IntValue);
        if (additionalCards <= 0)
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { additionalCards, 0 });
        RelicStatsCache.UpdateCombatStats(__instance.Id.Entry, new List<int> { additionalCards, 0 });
    }
}
