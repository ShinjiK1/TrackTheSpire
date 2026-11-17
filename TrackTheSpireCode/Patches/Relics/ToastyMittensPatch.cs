using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

//At the start of every turn, ToastyMittens has its owner pick a card in their hand to exhaust, then gives them Strength
//(AfterPlayerTurnStart). Picking the card waits on the player, so both parts are counted once they've actually happened.

//The owner picks the card through CardSelectCmd.FromHand with ToastyMittens as the source, and every picked card is exhausted
[HarmonyPatch(typeof(CardSelectCmd), nameof(CardSelectCmd.FromHand))]
public static class ToastyMittensExhaustPatch
{
    static void Postfix(AbstractModel source, ref Task<IEnumerable<CardModel>> __result)
    {
        if (source is not ToastyMittens toastyMittens)
        {
            return;
        }
        if (toastyMittens.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        __result = UpdateStatsAfterSelection(toastyMittens, __result);
    }

    private static async Task<IEnumerable<CardModel>> UpdateStatsAfterSelection(ToastyMittens toastyMittens, Task<IEnumerable<CardModel>> selectionTask)
    {
        //ToastyMittens enumerates the selection afterwards, so make sure it's a list rather than enumerating a lazy sequence twice
        List<CardModel> selected = (await selectionTask).ToList();
        //CardCmd.Exhaust does nothing once combat is over or ending, or if the owner is dead (an empty hand gives no cards to exhaust)
        if (selected.Count <= 0 || CombatManager.Instance.IsOverOrEnding || toastyMittens.Owner.Creature.IsDead)
        {
            return selected;
        }
        RelicStatsCache.UpdateRunStats(toastyMittens.Id.Entry, new List<int> { selected.Count, 0 });
        RelicStatsCache.UpdateCombatStats(toastyMittens.Id.Entry, new List<int> { selected.Count, 0 });
        return selected;
    }
}

[HarmonyPatch(typeof(ToastyMittens), nameof(ToastyMittens.AfterPlayerTurnStart))]
public static class ToastyMittensStrengthPatch
{
    static void Postfix(ToastyMittens __instance, Player player, ref Task __result)
    {
        //Same trigger conditions as ToastyMittens.AfterPlayerTurnStart: the start of every one of the owner's turns
        if (player != __instance.Owner.Creature.Player)
        {
            return;
        }
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        __result = UpdateStatsAfterTurnStart(__instance, __result);
    }

    //The Strength is applied after the owner picks a card to exhaust, so wait for that before checking whether it could be applied
    private static async Task UpdateStatsAfterTurnStart(ToastyMittens toastyMittens, Task turnStartTask)
    {
        await turnStartTask;
        //Powers can't be applied once combat is ending (PowerCmd.Apply), e.g. if exhausting the card killed the last enemy
        if (CombatManager.Instance.IsOverOrEnding)
        {
            return;
        }
        //RuinedHelmet can double this Strength, but that extra Strength comes from RuinedHelmet so we only count ToastyMittens' own amount here
        RelicStatsCache.UpdateRunStats(toastyMittens.Id.Entry, new List<int> { 0, toastyMittens.DynamicVars.Strength.IntValue });
        RelicStatsCache.UpdateCombatStats(toastyMittens.Id.Entry, new List<int> { 0, toastyMittens.DynamicVars.Strength.IntValue });
    }
}
