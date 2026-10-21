using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

[HarmonyPatch(typeof(FestivePopper), nameof(FestivePopper.AfterPlayerTurnStart))]
public static class FestivePopperPatch
{
    static void Prefix(FestivePopper __instance, Player player, out Dictionary<Creature, int>? __state)
    {
        //Stores each enemy's HP before FestivePopper's damage is dealt, or null if FestivePopper won't trigger.
        __state = null;
        if (player != __instance.Owner)
        {
            return;
        }
        PlayerCombatState? playerCombatState = __instance.Owner.PlayerCombatState;
        if (playerCombatState == null)
        {
            return;
        }
        if (playerCombatState.TurnNumber != 1)
        {
            return;
        }
        ICombatState? combatState = player.Creature.CombatState;
        if (combatState == null)
        {
            return;
        }
        __state = new Dictionary<Creature, int>();
        foreach (Creature enemy in combatState.HittableEnemies)
        {
            __state[enemy] = enemy.CurrentHp;
        }
    }

    static void Postfix(FestivePopper __instance, ref Task __result, Dictionary<Creature, int>? __state)
    {
        if (__state == null)
        {
            return;
        }
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        //Unlike healing (like BurningBlood), damage is dealt over several awaits (hit animations) so the enemies' HP hasn't changed yet when the Postfix runs.
        //So we wait for FestivePopper to finish dealing its damage before comparing HP.
        __result = UpdateStatsAfterDamage(__instance, __result, __state);
    }

    private static async Task UpdateStatsAfterDamage(FestivePopper festivePopper, Task festivePopperTask, Dictionary<Creature, int> previousHp)
    {
        await festivePopperTask;
        int damageDealt = 0;
        foreach (KeyValuePair<Creature, int> enemy in previousHp)
        {
            damageDealt += Math.Max(0, enemy.Value - enemy.Key.CurrentHp);
        }
        if (damageDealt <= 0)
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(festivePopper.Id.Entry, new List<int> { damageDealt });
    }
}
