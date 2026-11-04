using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

[HarmonyPatch(typeof(Regalite), nameof(Regalite.AfterCardGeneratedForCombat))]
public static class RegalitePatch
{
    static void Prefix(Regalite __instance, Player? creator, bool ____usedThisTurn, out bool __state)
    {
        //Sets __state to whether Regalite will give block for this card. Its used flag is set as soon as it triggers, so check it here.
        //Same trigger conditions as Regalite.AfterCardGeneratedForCombat (only the first card each turn)
        __state = creator != null && creator == __instance.Owner && !____usedThisTurn && RelicEffectHelpers.CanGainBlock(__instance.Owner.Creature);
    }

    static void Postfix(Regalite __instance, bool __state)
    {
        if (!__state)
        {
            return;
        }
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { __instance.DynamicVars.Block.IntValue });
        RelicStatsCache.UpdateCombatStats(__instance.Id.Entry, new List<int> { __instance.DynamicVars.Block.IntValue });
    }
}
