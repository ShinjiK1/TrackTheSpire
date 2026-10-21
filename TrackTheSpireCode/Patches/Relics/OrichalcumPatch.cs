using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Models.Relics;
using System.Collections.Generic;
using TrackTheSpire.TrackTheSpireCode.Core;

[HarmonyPatch(typeof(Orichalcum), nameof(Orichalcum.BeforeSideTurnEndVeryEarly))]
public static class OrichalcumPatch
{
    static void Postfix(Orichalcum __instance, CombatSide side)
    {
        if (side != __instance.Owner.Creature.Side)
        {
            return;
        }
        if (__instance.Owner.Creature.IsDead)
        {
            return;
        }
        if (__instance.Owner.Creature.Block > 0)
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { __instance.DynamicVars.Block.IntValue });
        RelicStatsCache.UpdateCombatStats(__instance.Id.Entry, new List<int> { __instance.DynamicVars.Block.IntValue });
    }
}