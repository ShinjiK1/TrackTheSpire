using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

[HarmonyPatch(typeof(Nunchaku), nameof(Nunchaku.AfterCardPlayed))]
public static class NunchakuPatch
{
    static void Prefix(Nunchaku __instance, CardPlay cardPlay, out bool __state)
    {
        //Sets __state to whether Nunchaku will give energy for this card.
        __state = false;
        //Same trigger conditions as Nunchaku.AfterCardPlayed (the attack counter is incremented before it is checked, and carries over between combats)
        if (cardPlay.Card.Owner != __instance.Owner || cardPlay.Card.Type != CardType.Attack || !CombatManager.Instance.IsInProgress)
        {
            return;
        }
        if ((__instance.AttacksPlayed + 1) % __instance.DynamicVars.Cards.IntValue != 0)
        {
            return;
        }
        //No energy if this attack ended the combat
        __state = RelicEffectHelpers.CanGainEnergy(__instance.Owner);
    }

    static void Postfix(Nunchaku __instance, bool __state)
    {
        if (!__state)
        {
            return;
        }
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { __instance.DynamicVars.Energy.IntValue });
        RelicStatsCache.UpdateCombatStats(__instance.Id.Entry, new List<int> { __instance.DynamicVars.Energy.IntValue });
    }
}
