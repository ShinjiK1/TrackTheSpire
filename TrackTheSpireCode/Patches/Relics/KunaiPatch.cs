using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

[HarmonyPatch(typeof(Kunai), nameof(Kunai.AfterCardPlayed))]
public static class KunaiPatch
{
    static void Prefix(Kunai __instance, CardPlay cardPlay, int ____attacksPlayedThisTurn, out bool __state)
    {
        //Sets __state to whether Kunai will give Dexterity for this card.
        __state = false;
        //Same trigger conditions as Kunai.AfterCardPlayed (the attack counter is incremented before it is checked)
        if (cardPlay.Card.Owner != __instance.Owner || !CombatManager.Instance.IsInProgress || cardPlay.Card.Type != CardType.Attack)
        {
            return;
        }
        if ((____attacksPlayedThisTurn + 1) % __instance.DynamicVars.Cards.IntValue != 0)
        {
            return;
        }
        //Powers can't be applied once combat is ending (PowerCmd.Apply), e.g. if this attack killed the last enemy
        __state = !CombatManager.Instance.IsEnding;
    }

    static void Postfix(Kunai __instance, bool __state)
    {
        if (!__state)
        {
            return;
        }
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { __instance.DynamicVars.Dexterity.IntValue });
        RelicStatsCache.UpdateCombatStats(__instance.Id.Entry, new List<int> { __instance.DynamicVars.Dexterity.IntValue });
    }
}
