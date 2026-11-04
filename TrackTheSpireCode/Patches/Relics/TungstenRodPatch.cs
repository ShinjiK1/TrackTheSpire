using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

//TungstenRod reduces the HP the player loses. The game asks every model to modify the HP loss (ModifyHpLostAfterOsty),
//then calls AfterModifyingHpLostAfterOsty only on the models that changed it, right before the HP is lost.
//So we work out the HP loss prevented in the first patch, and only count it once the second confirms it was used.
[HarmonyPatch(typeof(TungstenRod), nameof(TungstenRod.ModifyHpLostAfterOsty))]
public static class TungstenRodModifyPatch
{
    //HP loss TungstenRod prevented in its most recent ModifyHpLostAfterOsty call
    public static int PendingHpLossPrevented;

    static void Postfix(TungstenRod __instance, Creature target, decimal amount, decimal __result)
    {
        if (target != __instance.Owner.Creature)
        {
            return;
        }
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        //HP loss is rounded down when it's applied (Creature.LoseHpInternal), and can't go below 0
        PendingHpLossPrevented = Math.Max(0, (int)amount - Math.Max(0, (int)__result));
    }
}

[HarmonyPatch(typeof(TungstenRod), nameof(TungstenRod.AfterModifyingHpLostAfterOsty))]
public static class TungstenRodPatch
{
    static void Postfix(TungstenRod __instance)
    {
        int hpLossPrevented = TungstenRodModifyPatch.PendingHpLossPrevented;
        TungstenRodModifyPatch.PendingHpLossPrevented = 0;
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        if (hpLossPrevented <= 0)
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { hpLossPrevented });
        RelicStatsCache.UpdateCombatStats(__instance.Id.Entry, new List<int> { hpLossPrevented });
    }
}
