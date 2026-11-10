using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

[HarmonyPatch(typeof(Pocketwatch), nameof(Pocketwatch.ModifyHandDraw))]
public static class PocketwatchPatch
{
    static void Postfix(Pocketwatch __instance, Player player, decimal count, int ____cardsPlayedLastTurn)
    {
        //Unlike Bread's ModifyMaxEnergy, ModifyHandDraw is only run once per turn (for the start of turn hand draw), so we don't need to keep track of the current round.

        if (player != __instance.Owner)
        {
            return;
        }
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        PlayerCombatState? playerCombatState = __instance.Owner.PlayerCombatState;
        if (playerCombatState == null)
        {
            return;
        }
        //Same trigger conditions as Pocketwatch.ModifyHandDraw: not on turn 1, and only if few enough cards were played last turn
        if (playerCombatState.TurnNumber == 1)
        {
            return;
        }
        if ((decimal)____cardsPlayedLastTurn > __instance.DynamicVars["CardThreshold"].BaseValue)
        {
            return;
        }
        int additionalCards = RelicEffectHelpers.AdditionalHandDrawCards(__instance.Owner, count, __instance.DynamicVars.Cards.IntValue);
        if (additionalCards <= 0)
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { additionalCards });
        RelicStatsCache.UpdateCombatStats(__instance.Id.Entry, new List<int> { additionalCards });
    }
}
