using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

[HarmonyPatch(typeof(ExerciseMat), nameof(ExerciseMat.AfterSideTurnStart))]
public static class ExerciseMatPatch
{
    static void Postfix(ExerciseMat __instance, IReadOnlyList<Creature> participants)
    {
        //Same trigger conditions as ExerciseMat.AfterSideTurnStart: the start of the owner's first turn
        if (!participants.Contains(__instance.Owner.Creature))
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
        //Powers can't be applied once combat is ending (PowerCmd.Apply)
        if (CombatManager.Instance.IsEnding)
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { __instance.DynamicVars["StretchPower"].IntValue });
    }
}
