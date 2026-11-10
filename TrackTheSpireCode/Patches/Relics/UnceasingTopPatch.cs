using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

[HarmonyPatch(typeof(UnceasingTop), nameof(UnceasingTop.AfterHandEmptied))]
public static class UnceasingTopPatch
{
    static void Prefix(UnceasingTop __instance, Player player, out int __state)
    {
        //Sets __state to the number of cards UnceasingTop will actually draw, or 0 if it won't trigger.
        __state = 0;
        if (player != __instance.Owner)
        {
            return;
        }
        PlayerCombatState? playerCombatState = player.PlayerCombatState;
        if (playerCombatState == null)
        {
            return;
        }
        //Same as UnceasingTop.IsValidPhase: it doesn't trigger before the hand draw or after the end of turn discard
        PlayerTurnPhase phase = playerCombatState.Phase;
        if (phase != PlayerTurnPhase.AutoPrePlay && phase != PlayerTurnPhase.Play && phase != PlayerTurnPhase.AutoPostPlay)
        {
            return;
        }
        __state = RelicEffectHelpers.CardsThatWouldBeDrawn(__instance.Owner, 1, false);
    }

    static void Postfix(UnceasingTop __instance, int __state)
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
