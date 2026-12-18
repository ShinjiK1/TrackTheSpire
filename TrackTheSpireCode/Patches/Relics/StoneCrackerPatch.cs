using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Rooms;
using TrackTheSpire.TrackTheSpireCode.Core;

//StoneCracker upgrades random cards in its owner's draw pile at the start of each combat
[HarmonyPatch(typeof(StoneCracker), nameof(StoneCracker.AfterRoomEntered))]
public static class StoneCrackerPatch
{
    static void Prefix(StoneCracker __instance, AbstractRoom room, out int __state)
    {
        //Sets __state to how many cards StoneCracker will upgrade. It only picks cards that can be upgraded, so it upgrades fewer
        //than usual if there aren't enough of them in the draw pile.
        __state = 0;
        if (room is not CombatRoom)
        {
            return;
        }
        int upgradableCards = RelicEffectHelpers.CardsThatWouldBeUpgraded(PileType.Draw.GetPile(__instance.Owner).Cards);
        __state = Math.Min(upgradableCards, __instance.DynamicVars.Cards.IntValue);
    }

    static void Postfix(StoneCracker __instance, int __state)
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
