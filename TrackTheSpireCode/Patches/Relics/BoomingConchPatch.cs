using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Rooms;
using TrackTheSpire.TrackTheSpireCode.Core;

//BoomingConch gives extra cards in the first hand draw and energy on turn 1 of Elite combats.
[HarmonyPatch(typeof(BoomingConch), nameof(BoomingConch.ModifyHandDraw))]
public static class BoomingConchDrawPatch
{
    static void Postfix(BoomingConch __instance, Player player, decimal count)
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
        if (playerCombatState.TurnNumber > 1)
        {
            return;
        }
        if (player.RunState.CurrentRoom?.RoomType != RoomType.Elite)
        {
            return;
        }
        int additionalCards = RelicEffectHelpers.AdditionalHandDrawCards(__instance.Owner, count, __instance.DynamicVars.Cards.IntValue);
        if (additionalCards <= 0)
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { additionalCards, 0 });
    }
}

[HarmonyPatch(typeof(BoomingConch), nameof(BoomingConch.AfterSideTurnStart))]
public static class BoomingConchEnergyPatch
{
    static void Postfix(BoomingConch __instance, IReadOnlyList<Creature> participants)
    {
        if (!participants.Contains(__instance.Owner.Creature))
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
        if (playerCombatState.TurnNumber > 1)
        {
            return;
        }
        if (__instance.Owner.RunState.CurrentRoom?.RoomType != RoomType.Elite)
        {
            return;
        }
        if (!RelicEffectHelpers.CanGainEnergy(__instance.Owner))
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { 0, __instance.DynamicVars.Energy.IntValue });
    }
}
