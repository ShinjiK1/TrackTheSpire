using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Entities.Cards;
using TrackTheSpire.TrackTheSpireCode.Core;

[HarmonyPatch(typeof(IronClub), nameof(IronClub.AfterCardPlayed))]
public static class IronClubPatch
{
	// Quick test version, will incorrectly count if the relic triggers but no card can be drawn, fix later.

	static void Postfix(IronClub __instance, CardPlay cardPlay)
	{
		if (cardPlay.Card.Owner != __instance.Owner) { return; }
		if (__instance.CardsPlayed % __instance.DynamicVars.Cards.IntValue == 0)
		{
			RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { 1 });
			RelicStatsCache.UpdateCombatStats(__instance.Id.Entry, new List<int> { 1 });
		}
	}
}