using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

[HarmonyPatch(typeof(CloakClasp), nameof(CloakClasp.BeforeSideTurnEnd))]
public static class CloakClaspPatch
{
    static void Prefix(CloakClasp __instance, IEnumerable<Creature> participants, out int __state)
    {
        //Sets __state to the block CloakClasp will give (based on the cards in hand at the end of turn), or 0 if it won't trigger.
        __state = 0;
        if (!participants.Contains(__instance.Owner.Creature))
        {
            return;
        }
        if (!RelicEffectHelpers.CanGainBlock(__instance.Owner.Creature))
        {
            return;
        }
        //Same block calculation as CloakClasp.BeforeSideTurnEnd
        __state = (int)((decimal)PileType.Hand.GetPile(__instance.Owner).Cards.Count * __instance.DynamicVars.Block.BaseValue);
    }

    static void Postfix(CloakClasp __instance, int __state)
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
