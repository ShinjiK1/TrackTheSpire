using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

[HarmonyPatch(typeof(RingOfTheDrake), nameof(RingOfTheDrake.ModifyHandDraw))]
public static class RingOfTheDrakePatch
{
    static void Postfix(RingOfTheDrake __instance, Player player, decimal count)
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
        if (playerCombatState.TurnNumber > __instance.DynamicVars["Turns"].IntValue)
        {
            return;
        }
        //Under an effect that prevents drawing
        if (!Hook.ShouldDraw(__instance.Owner.Creature.CombatState, __instance.Owner, true, out AbstractModel? modifier))
        {
            return;
        }
        //Can't draw more cards than there are in the draw and discard piles, or more than there is room for in the hand
        int cardsLeftToDraw = PileType.Draw.GetPile(__instance.Owner).Cards.Count + PileType.Discard.GetPile(__instance.Owner).Cards.Count;
        int roomInHand = CardPile.MaxCardsInHand - PileType.Hand.GetPile(__instance.Owner).Cards.Count;
        int maxCardsDrawn = Math.Max(0, Math.Min(cardsLeftToDraw, roomInHand));
        int additionalCards = Math.Min((int)count + __instance.DynamicVars.Cards.IntValue, maxCardsDrawn) - Math.Min((int)count, maxCardsDrawn);
        if (additionalCards <= 0)
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { additionalCards });
        RelicStatsCache.UpdateCombatStats(__instance.Id.Entry, new List<int> { additionalCards });
    }
}
