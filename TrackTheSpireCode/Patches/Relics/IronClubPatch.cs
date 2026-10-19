using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

[HarmonyPatch(typeof(IronClub), nameof(IronClub.AfterCardPlayed))]
public static class IronClubPatch
{
    static void Prefix(IronClub __instance, CardPlay cardPlay, out bool __state)
    {
        //Check if the player can draw a card, sets __state to whether they can or can't.

        //Under an effect that prevents drawing
        if (!Hook.ShouldDraw(__instance.Owner.Creature.CombatState, __instance.Owner, false, out AbstractModel? modifier)) {
			__state = false;
		}
        //No cards to draw
        else if (PileType.Draw.GetPile(__instance.Owner).Cards.Count + PileType.Discard.GetPile(__instance.Owner).Cards.Count == 0)
        {
            __state = false;
        }
        //Hand is full
        else if (PileType.Hand.GetPile(__instance.Owner).Cards.Count >= CardPile.MaxCardsInHand)
        {
            __state = false;
        }
        else
		{
			__state = true;
		}
    }

    static void Postfix(IronClub __instance, CardPlay cardPlay, bool __state)
	{
		if (cardPlay.Card.Owner != __instance.Owner) { return; }
		if (__instance.CardsPlayed % __instance.DynamicVars.Cards.IntValue == 0 && __state)
		{
			RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { 1 });
			RelicStatsCache.UpdateCombatStats(__instance.Id.Entry, new List<int> { 1 });
		}
	}
}