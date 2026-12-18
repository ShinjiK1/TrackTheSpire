using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Rooms;
using TrackTheSpire.TrackTheSpireCode.Core;

//Storyteller gives its owner Aim at the start of each combat, and more at the end of each of their turns
[HarmonyPatch(typeof(Storyteller), nameof(Storyteller.AfterRoomEntered))]
public static class StorytellerCombatStartPatch
{
    static void Postfix(Storyteller __instance, AbstractRoom room)
    {
        if (room is not CombatRoom)
        {
            return;
        }
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        int aim = __instance.DynamicVars["AimPower"].IntValue;
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { aim });
        RelicStatsCache.UpdateCombatStats(__instance.Id.Entry, new List<int> { aim });
    }
}

[HarmonyPatch(typeof(Storyteller), nameof(Storyteller.BeforeSideTurnEnd))]
public static class StorytellerTurnEndPatch
{
    static void Postfix(Storyteller __instance, IEnumerable<Creature> participants)
    {
        if (!participants.Contains(__instance.Owner.Creature))
        {
            return;
        }
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        //Powers can't be applied once combat is ending, or to creatures that can't receive powers (PowerCmd.Apply)
        if (CombatManager.Instance.IsEnding || !__instance.Owner.Creature.CanReceivePowers)
        {
            return;
        }
        int aim = __instance.DynamicVars[Storyteller.EndOfTurnAimKey].IntValue;
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { aim });
        RelicStatsCache.UpdateCombatStats(__instance.Id.Entry, new List<int> { aim });
    }
}
