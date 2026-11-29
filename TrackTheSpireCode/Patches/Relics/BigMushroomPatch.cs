using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

//BigMushroom raises its owner's max HP when it's picked up (CreatureCmd.GainMaxHp can't be blocked)
[HarmonyPatch(typeof(BigMushroom), nameof(BigMushroom.AfterObtained))]
public static class BigMushroomPatch
{
    static void Postfix(BigMushroom __instance)
    {
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { __instance.DynamicVars.MaxHp.IntValue, 0 });
    }
}

//Its downside: BigMushroom draws fewer cards at the start of the first turn of each combat
[HarmonyPatch(typeof(BigMushroom), nameof(BigMushroom.ModifyHandDraw))]
public static class BigMushroomDrawPatch
{
    static void Postfix(BigMushroom __instance, Player player, decimal cardsToDraw)
    {
        //ModifyHandDraw is only run once per turn (for the start of turn hand draw)
        if (player != __instance.Owner)
        {
            return;
        }
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        //Same trigger condition as BigMushroom.ModifyHandDraw
        PlayerCombatState? playerCombatState = __instance.Owner.PlayerCombatState;
        if (playerCombatState == null || playerCombatState.TurnNumber != 1)
        {
            return;
        }
        //On the first turn the game always draws at least the Innate cards (CombatManager), even if BigMushroom lowers the draw below that.
        //Innate cards that start at the bottom of the draw pile (enchantments) aren't counted there.
        int innateCards = PileType.Draw.GetPile(player).Cards.Count(c => c.Keywords.Contains(CardKeyword.Innate) && !(c.Enchantment?.ShouldStartAtBottomOfDrawPile ?? false));
        int drawWithoutMushroom = Math.Max((int)cardsToDraw, innateCards);
        int drawWithMushroom = Math.Max((int)cardsToDraw - __instance.DynamicVars.Cards.IntValue, innateCards);
        //Only cards that would actually have been drawn count (draws prevented by a full hand, empty piles or effects like No Draw don't)
        int fewerCards = RelicEffectHelpers.CardsThatWouldBeDrawn(player, drawWithoutMushroom, true) - RelicEffectHelpers.CardsThatWouldBeDrawn(player, drawWithMushroom, true);
        if (fewerCards <= 0)
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { 0, fewerCards });
    }
}
