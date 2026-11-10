using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

//JossPaper draws from two places: right after a card is exhausted, and at the end of the turn for Ethereal cards exhausted at turn end.
public static class JossPaperDraws
{
    //Number of cards JossPaper will actually draw once its exhaust counter reaches cardsExhausted, or 0 if it won't draw
    public static int CardsDrawnAt(JossPaper joss, int cardsExhausted)
    {
        int exhaustAmount = joss.DynamicVars["ExhaustAmount"].IntValue;
        if (cardsExhausted < exhaustAmount)
        {
            return 0;
        }
        return RelicEffectHelpers.CardsThatWouldBeDrawn(joss.Owner, cardsExhausted / exhaustAmount, false);
    }

    public static void UpdateStats(JossPaper joss, int cardsDrawn)
    {
        if (joss.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        if (cardsDrawn <= 0)
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(joss.Id.Entry, new List<int> { cardsDrawn });
        RelicStatsCache.UpdateCombatStats(joss.Id.Entry, new List<int> { cardsDrawn });
    }
}

[HarmonyPatch(typeof(JossPaper), nameof(JossPaper.AfterCardExhausted))]
public static class JossPaperExhaustPatch
{
    static void Prefix(JossPaper __instance, CardModel card, bool causedByEthereal, out int __state)
    {
        //Same trigger conditions as JossPaper.AfterCardExhausted, Ethereal cards are only counted at the end of the turn
        __state = 0;
        if (card.Owner != __instance.Owner || causedByEthereal)
        {
            return;
        }
        __state = JossPaperDraws.CardsDrawnAt(__instance, __instance.CardsExhausted + 1);
    }

    static void Postfix(JossPaper __instance, int __state)
    {
        JossPaperDraws.UpdateStats(__instance, __state);
    }
}

[HarmonyPatch(typeof(JossPaper), nameof(JossPaper.AfterSideTurnEnd))]
public static class JossPaperTurnEndPatch
{
    static void Prefix(JossPaper __instance, IEnumerable<Creature> participants, int ____etherealCount, out int __state)
    {
        __state = 0;
        if (!participants.Contains(__instance.Owner.Creature))
        {
            return;
        }
        __state = JossPaperDraws.CardsDrawnAt(__instance, __instance.CardsExhausted + ____etherealCount);
    }

    static void Postfix(JossPaper __instance, int __state)
    {
        JossPaperDraws.UpdateStats(__instance, __state);
    }
}
