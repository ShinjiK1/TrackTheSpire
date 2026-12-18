using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

//Bellows upgrades every card in its owner's first hand each combat
[HarmonyPatch(typeof(Bellows), nameof(Bellows.AfterPlayerTurnStart))]
public static class BellowsPatch
{
    static void Prefix(Bellows __instance, Player player, out int __state)
    {
        //Sets __state to how many cards Bellows will upgrade, since they can't be told apart from already upgraded cards afterwards.
        __state = 0;
        //Same trigger conditions as Bellows.AfterPlayerTurnStart
        if (player != __instance.Owner || __instance.Owner.PlayerCombatState is not { TurnNumber: <= 1 })
        {
            return;
        }
        __state = RelicEffectHelpers.CardsThatWouldBeUpgraded(PileType.Hand.GetPile(__instance.Owner).Cards);
    }

    static void Postfix(Bellows __instance, int __state)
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
