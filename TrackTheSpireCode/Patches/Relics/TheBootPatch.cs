using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

//TheBoot raises its owner's small attack hits up to its minimum HP loss. Like TungstenRod, the game asks every model to modify the HP loss
//(ModifyHpLostAfterOstyLate), then calls AfterModifyingHpLostAfterOsty only on the models that changed it, right before the HP is lost.
//So we work out the extra damage in the first patch, and only count it once the second confirms it was used.
[HarmonyPatch(typeof(TheBoot), nameof(TheBoot.ModifyHpLostAfterOstyLate))]
public static class TheBootModifyPatch
{
    //Extra damage TheBoot added in its most recent ModifyHpLostAfterOstyLate call
    public static int PendingExtraDamage;

    static void Postfix(TheBoot __instance, decimal amount, decimal __result)
    {
        //Damage previews (e.g. on a hovered card) also run the HP loss modifiers, but no damage is dealt, so they don't count
        if (TheBootPreviewPatch.InPreview)
        {
            return;
        }
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        //HP loss is rounded down when it's applied (Creature.LoseHpInternal). Overkill damage counts, like the other damage stats.
        PendingExtraDamage = Math.Max(0, (int)__result - (int)amount);
    }
}

[HarmonyPatch(typeof(TheBoot), nameof(TheBoot.AfterModifyingHpLostAfterOsty))]
public static class TheBootPatch
{
    static void Postfix(TheBoot __instance)
    {
        int extraDamage = TheBootModifyPatch.PendingExtraDamage;
        TheBootModifyPatch.PendingExtraDamage = 0;
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        if (extraDamage <= 0)
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { extraDamage });
        RelicStatsCache.UpdateCombatStats(__instance.Id.Entry, new List<int> { extraDamage });
    }
}

//Marks when the game is only previewing damage (CreatureCmd.GetDamageResultsPreview runs the same HP loss modifiers without dealing damage).
//A preview can run while real damage is between working out its HP loss and applying it, so it mustn't overwrite TheBoot's pending damage.
[HarmonyPatch(typeof(CreatureCmd), nameof(CreatureCmd.GetDamageResultsPreview))]
public static class TheBootPreviewPatch
{
    internal static bool InPreview;

    static void Prefix()
    {
        InPreview = true;
    }

    //A Finalizer runs even if the preview throws, so the mark is always cleared
    static void Finalizer()
    {
        InPreview = false;
    }
}
