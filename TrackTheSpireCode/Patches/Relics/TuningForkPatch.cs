using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

[HarmonyPatch(typeof(TuningFork), nameof(TuningFork.AfterCardPlayed))]
public static class TuningForkPatch
{
    static void Prefix(TuningFork __instance, CardPlay cardPlay, out bool __state)
    {
        //Sets __state to whether TuningFork will give block for this card.
        __state = false;
        //Same trigger conditions as TuningFork.AfterCardPlayed (the skill counter is incremented before it is checked, and carries over between combats)
        if (cardPlay.Card.Owner != __instance.Owner || cardPlay.Card.Type != CardType.Skill)
        {
            return;
        }
        if (__instance.SkillsPlayed + 1 < __instance.DynamicVars.Cards.IntValue)
        {
            return;
        }
        //TuningFork still resets its counter if this skill ended the combat, but no block is gained
        __state = RelicEffectHelpers.CanGainBlock(__instance.Owner.Creature);
    }

    static void Postfix(TuningFork __instance, bool __state)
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
        RelicStatsCache.UpdateCombatStats(__instance.Id.Entry, new List<int> { __instance.DynamicVars.Block.IntValue });
    }
}
