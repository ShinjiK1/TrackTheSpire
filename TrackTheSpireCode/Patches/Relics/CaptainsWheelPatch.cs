using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

//AfterBlockCleared is called for every creature at the start of each of its turns, even if it had no block.
[HarmonyPatch(typeof(CaptainsWheel), nameof(CaptainsWheel.AfterBlockCleared))]
public static class CaptainsWheelPatch
{
    static void Postfix(CaptainsWheel __instance, Creature creature)
    {
        if (creature != __instance.Owner.Creature)
        {
            return;
        }
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        PlayerCombatState? playerCombatState = __instance.Owner.PlayerCombatState;
        if (playerCombatState == null)
        {
            return;
        }
        if (playerCombatState.TurnNumber != 3)
        {
            return;
        }
        if (!RelicEffectHelpers.CanGainBlock(__instance.Owner.Creature))
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { __instance.DynamicVars.Block.IntValue });
    }
}
