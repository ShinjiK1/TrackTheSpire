using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

[HarmonyPatch(typeof(CentennialPuzzle), nameof(CentennialPuzzle.AfterDamageReceived))]
public static class CentennialPuzzlePatch
{
    static void Prefix(CentennialPuzzle __instance, Creature target, DamageResult result, out int __state)
    {
        //Sets __state to the number of cards the puzzle will actually draw, or 0 if it won't trigger from this damage.
        __state = 0;

        //Same trigger conditions as CentennialPuzzle.AfterDamageReceived
        if (!CombatManager.Instance.IsInProgress || target != __instance.Owner.Creature || result.UnblockedDamage <= 0 || __instance.UsedThisCombat)
        {
            return;
        }
        //Under an effect that prevents drawing
        if (!Hook.ShouldDraw(__instance.Owner.Creature.CombatState, __instance.Owner, false, out AbstractModel? modifier))
        {
            return;
        }
        //Can't draw more cards than there are in the draw and discard piles, or more than there is room for in the hand
        int cardsLeftToDraw = PileType.Draw.GetPile(__instance.Owner).Cards.Count + PileType.Discard.GetPile(__instance.Owner).Cards.Count;
        int roomInHand = CardPile.MaxCardsInHand - PileType.Hand.GetPile(__instance.Owner).Cards.Count;
        __state = Math.Max(0, Math.Min(__instance.DynamicVars.Cards.IntValue, Math.Min(cardsLeftToDraw, roomInHand)));
    }

    static void Postfix(CentennialPuzzle __instance, int __state)
    {
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        if (__state <= 0)
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { __state });
    }
}
