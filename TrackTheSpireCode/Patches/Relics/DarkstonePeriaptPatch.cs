using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

//DarkstonePeriapt raises its owner's max HP whenever a Curse is added to their deck (CreatureCmd.GainMaxHp can't be blocked)
[HarmonyPatch(typeof(DarkstonePeriapt), nameof(DarkstonePeriapt.AfterCardChangedPiles))]
public static class DarkstonePeriaptPatch
{
    static void Postfix(DarkstonePeriapt __instance, CardModel card)
    {
        //Same trigger conditions as DarkstonePeriapt.AfterCardChangedPiles (a Curse was added to the deck)
        CardPile? pile = card.Pile;
        if (pile == null || pile.Type != PileType.Deck || card.Owner != __instance.Owner || card.Type != CardType.Curse)
        {
            return;
        }
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { __instance.DynamicVars.MaxHp.IntValue });
    }
}
