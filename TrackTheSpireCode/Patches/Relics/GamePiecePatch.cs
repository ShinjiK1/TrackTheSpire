using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

[HarmonyPatch(typeof(GamePiece), nameof(GamePiece.AfterCardPlayed))]
public static class GamePiecePatch
{
    static void Prefix(GamePiece __instance, CardPlay cardPlay, out int __state)
    {
        //Sets __state to the number of cards GamePiece will actually draw for this card, or 0 if it won't trigger.
        __state = 0;
        //Same trigger conditions as GamePiece.AfterCardPlayed
        if (cardPlay.Card.Owner != __instance.Owner || !CombatManager.Instance.IsInProgress || cardPlay.Card.Type != CardType.Power)
        {
            return;
        }
        __state = RelicEffectHelpers.CardsThatWouldBeDrawn(__instance.Owner, __instance.DynamicVars.Cards.IntValue, false);
    }

    static void Postfix(GamePiece __instance, int __state)
    {
        if (__state <= 0)
        {
            return;
        }
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { __state });
        RelicStatsCache.UpdateCombatStats(__instance.Id.Entry, new List<int> { __state });
    }
}
