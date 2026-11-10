using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

[HarmonyPatch(typeof(Bookmark), nameof(Bookmark.AfterFlush))]
public static class BookmarkPatch
{
    static void Prefix(Bookmark __instance, Player player, IReadOnlyCollection<CardModel> retainedCards, out Dictionary<CardModel, (int energy, int stars)>? __state)
    {
        //Stores the cost of each retained card before Bookmark reduces a random one, or null if Bookmark won't trigger.
        __state = null;
        if (player != __instance.Owner)
        {
            return;
        }
        __state = RelicEffectHelpers.GetCardCosts(retainedCards);
    }

    static void Postfix(Bookmark __instance, Dictionary<CardModel, (int energy, int stars)>? __state)
    {
        if (__state == null)
        {
            return;
        }
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        //Bookmark only reduces energy costs
        int energyReduced = RelicEffectHelpers.CostReducedSince(__state).energy;
        if (energyReduced <= 0)
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { energyReduced });
        RelicStatsCache.UpdateCombatStats(__instance.Id.Entry, new List<int> { energyReduced });
    }
}
