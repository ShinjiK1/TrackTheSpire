using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

[HarmonyPatch(typeof(Shuriken), nameof(Shuriken.AfterCardPlayed))]
public static class ShurikenPatch
{
    static void Prefix(Shuriken __instance, CardPlay cardPlay, int ____attacksPlayedThisTurn, out bool __state)
    {
        //Sets __state to whether Shuriken will give Strength for this card.
        __state = false;
        //Same trigger conditions as Shuriken.AfterCardPlayed (the attack counter is incremented before it is checked)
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

    static void Postfix(Shuriken __instance, bool __state)
    {
        if (!__state)
        {
            return;
        }
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        //RuinedHelmet can double this Strength, but that extra Strength comes from RuinedHelmet so we only count Shuriken's own amount here
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { __instance.DynamicVars.Strength.IntValue });
        RelicStatsCache.UpdateCombatStats(__instance.Id.Entry, new List<int> { __instance.DynamicVars.Strength.IntValue });
    }
}
