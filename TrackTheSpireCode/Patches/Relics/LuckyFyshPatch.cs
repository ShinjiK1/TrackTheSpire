using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

[HarmonyPatch(typeof(LuckyFysh), nameof(LuckyFysh.AfterCardChangedPiles))]
public static class LuckyFyshPatch
{
    static void Postfix(LuckyFysh __instance, CardModel card)
    {
        //Same trigger conditions as LuckyFysh.AfterCardChangedPiles (a card was added to the deck)
        CardPile? pile = card.Pile;
        if (pile == null || pile.Type != PileType.Deck || card.Owner != __instance.Owner)
        {
            return;
        }
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        // Ectoplasm relic prevents gold gain, so if the player has it we do not update the gold gained stats anymore
        if (__instance.Owner.GetRelic<Ectoplasm>() != null)
        {
            return;
        }
        //BowlerHat can increase this gold, but that extra gold is counted by BowlerHat so we only count LuckyFysh's own amount here
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { __instance.DynamicVars.Gold.IntValue });
    }
}
