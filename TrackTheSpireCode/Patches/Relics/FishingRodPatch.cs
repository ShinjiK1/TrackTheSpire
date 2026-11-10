using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Rooms;
using TrackTheSpire.TrackTheSpireCode.Core;

[HarmonyPatch(typeof(FishingRod), nameof(FishingRod.AfterCombatEnd))]
public static class FishingRodPatch
{
    static void Prefix(FishingRod __instance, CombatRoom room, out bool __state)
    {
        //Sets __state to whether FishingRod will upgrade a card after this combat.
        __state = false;
        //Same trigger conditions as FishingRod.AfterCombatEnd: every few normal combats (the count carries over between combats)
        if (room.Encounter.RoomType != RoomType.Monster)
        {
            return;
        }
        if ((__instance.CombatsSeen + 1) % __instance.DynamicVars["Combats"].IntValue != 0)
        {
            return;
        }
        //Nothing is upgraded if every card in the deck is already upgraded
        __state = PileType.Deck.GetPile(__instance.Owner).Cards.Any(c => c.IsUpgradable);
    }

    static void Postfix(FishingRod __instance, bool __state)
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
