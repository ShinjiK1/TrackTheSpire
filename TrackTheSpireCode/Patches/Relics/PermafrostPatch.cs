using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

[HarmonyPatch(typeof(Permafrost), nameof(Permafrost.AfterCardPlayed))]
public static class PermafrostPatch
{
    static void Prefix(Permafrost __instance, CardPlay cardPlay, bool ____activatedThisCombat, out bool __state)
    {
        //Sets __state to whether Permafrost will give block for this card. Its activated flag is only set after the block is gained, so check it here.
        __state = false;
        //Same trigger conditions as Permafrost.AfterCardPlayed
        if (!CombatManager.Instance.IsInProgress || cardPlay.Card.Owner != __instance.Owner || cardPlay.Card.Type != CardType.Power || ____activatedThisCombat)
        {
            return;
        }
        __state = RelicEffectHelpers.CanGainBlock(__instance.Owner.Creature);
    }

    static void Postfix(Permafrost __instance, bool __state)
    {
        if (!__state)
        {
            return;
        }
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { __instance.DynamicVars.Block.IntValue });
    }
}
