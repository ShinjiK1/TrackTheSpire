using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

//RazorTooth upgrades every Attack and Skill its owner plays for the rest of combat
[HarmonyPatch(typeof(RazorTooth), nameof(RazorTooth.AfterCardPlayed))]
public static class RazorToothPatch
{
    static void Prefix(RazorTooth __instance, CardPlay cardPlay, out int __state)
    {
        //Sets __state to 1 if RazorTooth will upgrade this card, or 0 if not (e.g. it's already upgraded).
        __state = 0;
        //Same trigger conditions as RazorTooth.AfterCardPlayed
        if (cardPlay.Card.Owner != __instance.Owner || cardPlay.Card.Type is not (CardType.Attack or CardType.Skill))
        {
            return;
        }
        //A dupe (e.g. HistoryCourse's replay) is gone once it's been played, so upgrading it does nothing
        if (cardPlay.Card.IsDupe)
        {
            return;
        }
        __state = RelicEffectHelpers.CardsThatWouldBeUpgraded(new[] { cardPlay.Card });
    }

    static void Postfix(RazorTooth __instance, int __state)
    {
        if (__state <= 0)
        {
            return;
        }
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { __state });
        RelicStatsCache.UpdateCombatStats(__instance.Id.Entry, new List<int> { __state });
    }
}
