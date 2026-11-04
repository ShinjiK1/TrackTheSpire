using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

//RedSkull gains and removes its Strength from a private method that both AfterRoomEntered and AfterCurrentHpChanged call, so we patch that instead.
[HarmonyPatch(typeof(RedSkull), "ModifyStrengthIfNecessary")]
public static class RedSkullPatch
{
    static void Prefix(RedSkull __instance, bool ____strengthApplied, out bool __state)
    {
        //Sets __state to whether RedSkull will give Strength this time (it also removes it again when the player heals above the threshold).
        __state = false;
        if (____strengthApplied)
        {
            return;
        }
        Creature creature = __instance.Owner.Creature;
        //Same threshold check as RedSkull.ModifyStrengthIfNecessary
        bool aboveThreshold = (decimal)creature.CurrentHp > (decimal)creature.MaxHp * (__instance.DynamicVars["HpThreshold"].BaseValue / 100m);
        if (aboveThreshold)
        {
            return;
        }
        //Powers can't be applied once combat is ending (PowerCmd.Apply), but RedSkull still marks its Strength as applied
        if (CombatManager.Instance.IsEnding || !creature.CanReceivePowers)
        {
            return;
        }
        __state = true;
    }

    static void Postfix(RedSkull __instance, bool __state)
    {
        if (!__state)
        {
            return;
        }
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { __instance.DynamicVars.Strength.IntValue });
    }
}
