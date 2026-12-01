using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Rooms;
using TrackTheSpire.TrackTheSpireCode.Core;

[HarmonyPatch(typeof(WarHammer), nameof(WarHammer.AfterCombatVictory))]
public static class WarHammerPatch
{
    static void Prefix(WarHammer __instance, CombatRoom room, out int __state)
    {
        //Sets __state to the number of cards WarHammer will upgrade. It's counted here because once they're upgraded,
        //cards at their max upgrade are no longer upgradable.
        __state = 0;
        //Same trigger conditions as WarHammer.AfterCombatVictory: winning an elite fight
        if (room.RoomType != RoomType.Elite)
        {
            return;
        }
        //WarHammer upgrades random upgradable cards in the deck, so it upgrades fewer if there aren't enough of them
        int upgradableCards = PileType.Deck.GetPile(__instance.Owner).Cards.Count(c => c.IsUpgradable);
        __state = Math.Min(__instance.DynamicVars.Cards.IntValue, upgradableCards);
    }

    static void Postfix(WarHammer __instance, int __state)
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
    }
}
