using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

//BingBong adds a copy of every card added to its owner's deck (except copies, including its own)
[HarmonyPatch(typeof(BingBong), nameof(BingBong.AfterCardChangedPiles))]
public static class BingBongPatch
{
    static void Prefix(BingBong __instance, CardModel card, AbstractModel? clonedBy, out bool __state)
    {
        //Same trigger conditions as BingBong.AfterCardChangedPiles (a card that isn't a copy was added to the deck)
        CardPile? pile = card.Pile;
        __state = pile != null && pile.Type == PileType.Deck && card.Owner == __instance.Owner && clonedBy == null
            //CardPileCmd.Add doesn't add cards for a dead owner
            && !__instance.Owner.Creature.IsDead;
    }

    static void Postfix(BingBong __instance, bool __state)
    {
        if (!__state)
        {
            return;
        }
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { 1 });
    }
}
