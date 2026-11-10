using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

[HarmonyPatch(typeof(LeesWaffle), nameof(LeesWaffle.AfterObtained))]
public static class LeesWafflePatch
{
    static void Prefix(LeesWaffle __instance, out (int maxHp, int currentHp) __state)
    {
        //Stores the player's max and current HP before LeesWaffle takes effect.
        Creature creature = __instance.Owner.Creature;
        __state = (creature.MaxHp, creature.CurrentHp);
    }

    static void Postfix(LeesWaffle __instance, ref Task __result, (int maxHp, int currentHp) __state)
    {
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        //LeesWaffle gains max HP and then heals over several awaits, so wait for it to finish before comparing HP.
        __result = UpdateStatsAfterObtained(__instance, __result, __state);
    }

    private static async Task UpdateStatsAfterObtained(LeesWaffle leesWaffle, Task obtainedTask, (int maxHp, int currentHp) previousHp)
    {
        await obtainedTask;
        Creature creature = leesWaffle.Owner.Creature;
        int maxHpGained = Math.Max(0, creature.MaxHp - previousHp.maxHp);
        //Gaining max HP also raises current HP by the same amount (CreatureCmd.GainMaxHp), so that part isn't counted as healing
        int healing = Math.Max(0, creature.CurrentHp - previousHp.currentHp - maxHpGained);
        if (maxHpGained <= 0 && healing <= 0)
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(leesWaffle.Id.Entry, new List<int> { maxHpGained, healing });
    }
}
