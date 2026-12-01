using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Rewards;
using TrackTheSpire.TrackTheSpireCode.Core;

//Driftwood is the only thing that lets card rewards be rerolled (it sets CardReward.CanReroll), so every reroll by its owner is Driftwood's.
[HarmonyPatch(typeof(CardReward), nameof(CardReward.Reroll))]
public static class DriftwoodPatch
{
    static void Postfix(CardReward __instance)
    {
        Driftwood? driftwood = __instance.Player.GetRelic<Driftwood>();
        if (driftwood == null)
        {
            return;
        }
        if (driftwood.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(driftwood.Id.Entry, new List<int> { 1 });
    }
}
