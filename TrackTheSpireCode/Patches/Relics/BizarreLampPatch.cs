using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

//BizarreLamp adds one Joy and one Sadness to its owner's hand, so it only needs one value for both.
[HarmonyPatch(typeof(BizarreLamp), nameof(BizarreLamp.BeforeHandDraw))]
public static class BizarreLampPatch
{
    static void Postfix(BizarreLamp __instance, Player player)
    {
        //Same trigger conditions as BizarreLamp.BeforeHandDraw: before the owner's first hand draw
        if (player != __instance.Owner)
        {
            return;
        }
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        PlayerCombatState? playerCombatState = __instance.Owner.PlayerCombatState;
        if (playerCombatState == null || playerCombatState.TurnNumber > 1)
        {
            return;
        }
        //Generated cards aren't added once combat is no longer in progress (CardPileCmd.AddGeneratedCardsToCombat)
        if (!CombatManager.Instance.IsInProgress)
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { 1 });
    }
}
