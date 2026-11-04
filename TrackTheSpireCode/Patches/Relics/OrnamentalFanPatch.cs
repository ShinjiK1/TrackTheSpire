using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

[HarmonyPatch(typeof(OrnamentalFan), nameof(OrnamentalFan.AfterCardPlayed))]
public static class OrnamentalFanPatch
{
    static void Prefix(OrnamentalFan __instance, CardPlay cardPlay, int ____attacksPlayedThisTurn, out bool __state)
    {
        //Sets __state to whether OrnamentalFan will give block for this card.
        __state = false;
        //Same trigger conditions as OrnamentalFan.AfterCardPlayed (the attack counter is incremented before it is checked)
        if (cardPlay.Card.Owner != __instance.Owner || !CombatManager.Instance.IsInProgress || cardPlay.Card.Type != CardType.Attack)
        {
            return;
        }
        if ((____attacksPlayedThisTurn + 1) % __instance.DynamicVars.Cards.IntValue != 0)
        {
            return;
        }
        //No block if this attack ended the combat
        __state = RelicEffectHelpers.CanGainBlock(__instance.Owner.Creature);
    }

    static void Postfix(OrnamentalFan __instance, bool __state)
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
