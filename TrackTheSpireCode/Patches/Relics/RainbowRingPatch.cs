using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

[HarmonyPatch(typeof(RainbowRing), nameof(RainbowRing.AfterCardPlayed))]
public static class RainbowRingPatch
{
    static void Prefix(RainbowRing __instance, CardPlay cardPlay, int ____attacksPlayedThisTurn, int ____skillsPlayedThisTurn, int ____powersPlayedThisTurn, int ____activationCountThisTurn, out bool __state)
    {
        //Sets __state to whether RainbowRing will give Strength and Dexterity for this card.
        __state = false;
        //Same trigger conditions as RainbowRing.AfterCardPlayed: once per turn, after an Attack, a Skill and a Power have been played
        if (cardPlay.Card.Owner != __instance.Owner || !CombatManager.Instance.IsInProgress || ____activationCountThisTurn >= 1)
        {
            return;
        }
        CardType type = cardPlay.Card.Type;
        bool playedAttack = ____attacksPlayedThisTurn > 0 || type == CardType.Attack;
        bool playedSkill = ____skillsPlayedThisTurn > 0 || type == CardType.Skill;
        bool playedPower = ____powersPlayedThisTurn > 0 || type == CardType.Power;
        if (!playedAttack || !playedSkill || !playedPower)
        {
            return;
        }
        //Powers can't be applied once combat is ending (PowerCmd.Apply), e.g. if this card killed the last enemy
        __state = !CombatManager.Instance.IsEnding;
    }

    static void Postfix(RainbowRing __instance, bool __state)
    {
        if (!__state)
        {
            return;
        }
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        //RuinedHelmet can double this Strength, but that extra Strength comes from RuinedHelmet so we only count RainbowRing's own amount here
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { __instance.DynamicVars.Strength.IntValue, __instance.DynamicVars.Dexterity.IntValue });
        RelicStatsCache.UpdateCombatStats(__instance.Id.Entry, new List<int> { __instance.DynamicVars.Strength.IntValue, __instance.DynamicVars.Dexterity.IntValue });
    }
}
