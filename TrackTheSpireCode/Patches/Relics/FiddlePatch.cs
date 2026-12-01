using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

//Fiddle adds to its owner's start of turn hand draw, but stops them drawing any other cards during their turn.

[HarmonyPatch(typeof(Fiddle), nameof(Fiddle.ModifyHandDraw))]
public static class FiddleHandDrawPatch
{
    static void Postfix(Fiddle __instance, Player player, decimal count)
    {
        //ModifyHandDraw is only run once per turn (for the start of turn hand draw), and Fiddle adds to it every turn.
        if (player != __instance.Owner)
        {
            return;
        }
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        if (__instance.Owner.PlayerCombatState == null)
        {
            return;
        }
        int additionalCards = RelicEffectHelpers.AdditionalHandDrawCards(__instance.Owner, count, __instance.DynamicVars.Cards.IntValue);
        if (additionalCards <= 0)
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { additionalCards, 0 });
        RelicStatsCache.UpdateCombatStats(__instance.Id.Entry, new List<int> { additionalCards, 0 });
    }
}

//Every draw goes through CardPileCmd.DrawInternal (private, so it's named by string), which asks Hook.ShouldDraw once for the
//whole draw and draws nothing if a model says no. Hook.ShouldDraw names the first model that said no, so Fiddle is only counted
//when it's the one that stopped the draw (not e.g. No Draw).
[HarmonyPatch(typeof(CardPileCmd), "DrawInternal")]
public static class FiddleDrawPreventedPatch
{
    static void Prefix(decimal count, Player player, bool fromHandDraw)
    {
        //Same checks as DrawInternal: nothing is drawn (or prevented) once combat is over or ending
        if (CombatManager.Instance.IsOverOrEnding)
        {
            return;
        }
        ICombatState? combatState = player.Creature.CombatState;
        if (combatState == null)
        {
            return;
        }
        if (Hook.ShouldDraw(combatState, player, fromHandDraw, out AbstractModel? modifier))
        {
            return;
        }
        if (modifier is not Fiddle fiddle || fiddle.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        //Only count the cards that would really have been drawn (not more than are left in the piles or fit in the hand)
        int drawsRequested = count > 0m ? (int)Math.Ceiling(count) : 0;
        int cardsPrevented = RelicEffectHelpers.CardsThatCouldBeDrawn(player, drawsRequested);
        if (cardsPrevented <= 0)
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(fiddle.Id.Entry, new List<int> { 0, cardsPrevented });
        RelicStatsCache.UpdateCombatStats(fiddle.Id.Entry, new List<int> { 0, cardsPrevented });
    }
}
