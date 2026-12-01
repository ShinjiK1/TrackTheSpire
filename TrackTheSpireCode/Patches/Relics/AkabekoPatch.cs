using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

//Akabeko gives its owner Vigor at the start of each combat (AfterSideTurnStart on their first turn). Vigor adds its whole amount to
//every hit of its owner's next attack, then that attack uses it all up (VigorPower). The owner can also get Vigor from other sources,
//so we keep track of how much of their Vigor came from Akabeko, and DamageModifierTracker counts the damage that part added.
[HarmonyPatch(typeof(Akabeko), nameof(Akabeko.AfterSideTurnStart))]
public static class AkabekoPatch
{
    //The local player's Vigor that Akabeko last added to, and how much of it came from Akabeko and hasn't been used up yet
    internal static VigorPower? Vigor;
    internal static int VigorFromAkabeko;

    static void Prefix(Akabeko __instance, out int __state)
    {
        //Stores how much Vigor the owner has before Akabeko takes effect
        __state = __instance.Owner.Creature.GetPower<VigorPower>()?.Amount ?? 0;
    }

    static void Postfix(Akabeko __instance, ref Task __result, int __state)
    {
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        //The Vigor is applied after an await, so wait for it before counting it
        __result = UpdateStatsAfterTurnStart(__instance, __result, __state);
    }

    private static async Task UpdateStatsAfterTurnStart(Akabeko akabeko, Task turnStartTask, int previousVigor)
    {
        await turnStartTask;
        //Comparing amounts counts the Vigor actually gained: none on later turns or once combat is ending (PowerCmd.Apply),
        //and anything that changes the amount of powers applied is included
        VigorPower? vigor = akabeko.Owner.Creature.GetPower<VigorPower>();
        int vigorGained = (vigor?.Amount ?? 0) - previousVigor;
        if (vigor == null || vigorGained <= 0)
        {
            return;
        }
        if (vigor != Vigor)
        {
            Vigor = vigor;
            VigorFromAkabeko = 0;
        }
        VigorFromAkabeko += vigorGained;
        RelicStatsCache.UpdateRunStats(akabeko.Id.Entry, new List<int> { vigorGained, 0 });
    }
}

//Every change to a power's amount goes through PowerModel.SetAmount. When the Vigor Akabeko added to goes down, Akabeko's part is
//used up first: an attack uses up all the Vigor its owner had when it started, which includes all of Akabeko's.
[HarmonyPatch(typeof(PowerModel), nameof(PowerModel.SetAmount))]
public static class AkabekoVigorUsedPatch
{
    static void Prefix(PowerModel __instance, int amount)
    {
        if (__instance != AkabekoPatch.Vigor || amount >= __instance.Amount)
        {
            return;
        }
        AkabekoPatch.VigorFromAkabeko = Math.Max(0, AkabekoPatch.VigorFromAkabeko - (__instance.Amount - amount));
    }
}

//DamageModifierTracker works each hit out again without Akabeko to count the damage its Vigor added.
//Vigor adds its whole amount to the hit, so leaving Akabeko out takes away the part of that amount that came from Akabeko.
[HarmonyPatch(typeof(VigorPower), nameof(VigorPower.ModifyDamageAdditive))]
public static class AkabekoVigorDamagePatch
{
    static void Postfix(VigorPower __instance, ref decimal __result)
    {
        if (__result <= 0m || DamageModifierTracker.ExcludedRelic is not Akabeko || __instance != AkabekoPatch.Vigor)
        {
            return;
        }
        __result = Math.Max(0m, __result - Math.Min(AkabekoPatch.VigorFromAkabeko, __instance.Amount));
    }
}
