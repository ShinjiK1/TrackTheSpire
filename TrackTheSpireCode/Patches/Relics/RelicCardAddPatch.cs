using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using TrackTheSpire.TrackTheSpireCode.Core;

//Counts the cards added to the hand by the relics that mark themselves with RelicEffectHelpers.MarkAddingCards (Ocarina, OrangeDough,
//BigHat, PowerCell, BurningSticks). The first of these calls made while a relic is marked is that relic's.
[HarmonyPatch]
public static class RelicCardAddPatch
{
    static IEnumerable<MethodBase> TargetMethods()
    {
        //Ocarina, OrangeDough, BigHat and BurningSticks make new cards in their owner's hand (BurningSticks through AddGeneratedCardToCombat,
        //which calls this straight away)
        yield return AccessTools.Method(typeof(CardPileCmd), nameof(CardPileCmd.AddGeneratedCardsToCombat));
        //PowerCell moves cards from its owner's draw pile to their hand
        yield return AccessTools.Method(typeof(CardPileCmd), nameof(CardPileCmd.Add),
            new[] { typeof(IEnumerable<CardModel>), typeof(PileType), typeof(CardPilePosition), typeof(AbstractModel), typeof(bool) });
    }

    static void Prefix(out RelicModel? __state)
    {
        __state = RelicEffectHelpers.RelicAddingCards;
        RelicEffectHelpers.RelicAddingCards = null;
    }

    static void Postfix(RelicModel? __state, ref Task<IReadOnlyList<CardPileAddResult>> __result)
    {
        if (__state == null)
        {
            return;
        }
        //The cards are added over several awaits, so wait for them before counting them
        __result = UpdateStatsAfterAdding(__state, __result);
    }

    //Returns the same results, so the game's code awaiting the cards gets exactly what it would have
    private static async Task<IReadOnlyList<CardPileAddResult>> UpdateStatsAfterAdding(RelicModel relic, Task<IReadOnlyList<CardPileAddResult>> addTask)
    {
        IReadOnlyList<CardPileAddResult> results = await addTask;
        //A card isn't added once combat is ending or if its owner is dead. A card that doesn't fit in a full hand goes to the
        //discard pile instead, but it's still added (like the other relics that add cards to the hand, e.g. NinjaScroll).
        int cardsAdded = results.Count(result => result.success);
        if (cardsAdded > 0)
        {
            RelicStatsCache.UpdateRunStats(relic.Id.Entry, new List<int> { cardsAdded });
        }
        return results;
    }
}
