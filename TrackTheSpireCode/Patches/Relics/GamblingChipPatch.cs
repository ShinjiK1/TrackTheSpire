using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

//GamblingChip asks the player which cards to discard, then discards them and draws that many cards (CardCmd.DiscardAndDraw).
//The cards are only known once the player has chosen, so we patch the card selection, which GamblingChip passes itself to as the source.
[HarmonyPatch(typeof(CardSelectCmd), nameof(CardSelectCmd.FromHandForDiscard))]
public static class GamblingChipPatch
{
    static void Postfix(AbstractModel source, ref Task<IEnumerable<CardModel>> __result)
    {
        if (source is not GamblingChip gamblingChip)
        {
            return;
        }
        if (gamblingChip.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        __result = UpdateStatsAfterSelection(gamblingChip, __result);
    }

    private static async Task<IEnumerable<CardModel>> UpdateStatsAfterSelection(GamblingChip gamblingChip, Task<IEnumerable<CardModel>> selectionTask)
    {
        //GamblingChip enumerates the selection again afterwards, so make sure it's a list rather than enumerating a lazy sequence twice
        List<CardModel> selected = (await selectionTask).ToList();
        int cardsRedrawn = selected.Count;
        if (cardsRedrawn <= 0)
        {
            return selected;
        }
        //Discarding the cards always leaves room to draw them back, so only the conditions that stop all drawing matter
        //(CardCmd.DiscardAndDraw does nothing once combat is ending)
        if (CombatManager.Instance.IsOverOrEnding)
        {
            return selected;
        }
        //Under an effect that prevents drawing
        if (gamblingChip.Owner.Creature.CombatState == null || !Hook.ShouldDraw(gamblingChip.Owner.Creature.CombatState, gamblingChip.Owner, false, out _))
        {
            return selected;
        }
        RelicStatsCache.UpdateRunStats(gamblingChip.Id.Entry, new List<int> { cardsRedrawn });
        return selected;
    }
}
