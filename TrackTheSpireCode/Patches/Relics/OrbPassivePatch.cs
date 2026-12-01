using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

//GoldPlatedCables and EmotionChip make orbs trigger their passive more. Both go through OrbModel.TriggerPassive, which asks how many
//times to trigger the orb (Hook.ModifyOrbPassiveTriggerCount) and then runs the orb's Passive that many times, with awaits in between.
//So we note the relics behind an orb's triggers here, and count each trigger as it runs. A trigger that runs once combat is over or
//ending (e.g. the first trigger killed the last enemy) does nothing, so it isn't counted.

//The triggers of one TriggerPassive call that haven't run yet, and the local player's relics they count towards
internal sealed class PendingOrbTriggers(int count, GoldPlatedCables? goldPlatedCables, EmotionChip? emotionChip)
{
    public int Remaining { get; set; } = count;
    //GoldPlatedCables adds 1 trigger to its owner's first orb, so the last trigger is its extra one
    public GoldPlatedCables? GoldPlatedCables { get; } = goldPlatedCables;
    //EmotionChip triggered all of them
    public EmotionChip? EmotionChip { get; } = emotionChip;
}

//Hook.ModifyOrbPassiveTriggerCount is only called from OrbModel.TriggerPassive, right before it runs the orb's Passive __result times
[HarmonyPatch(typeof(Hook), nameof(Hook.ModifyOrbPassiveTriggerCount))]
public static class OrbPassiveTriggerCountPatch
{
    internal static readonly Dictionary<OrbModel, PendingOrbTriggers> PendingTriggers = new();

    static void Postfix(OrbModel orb, ref List<AbstractModel> modifyingModels, int __result)
    {
        //modifyingModels are the models that changed the trigger count
        GoldPlatedCables? goldPlatedCables = modifyingModels.OfType<GoldPlatedCables>().FirstOrDefault(relic => relic.Owner.NetId == LocalContext.NetId);
        EmotionChip? emotionChip = EmotionChipPatch.ClaimOrbTrigger(orb);
        //A new TriggerPassive call for this orb replaces any triggers left over from an earlier one
        if (__result <= 0 || (goldPlatedCables == null && emotionChip == null))
        {
            PendingTriggers.Remove(orb);
            return;
        }
        PendingTriggers[orb] = new PendingOrbTriggers(__result, goldPlatedCables, emotionChip);
    }
}

//Runs at the start of each orb trigger
[HarmonyPatch]
public static class OrbPassivePatch
{
    static IEnumerable<MethodBase> TargetMethods()
    {
        //Every orb type has its own Passive
        return typeof(OrbModel).Assembly.GetTypes()
            .Where(type => type.IsSubclassOf(typeof(OrbModel)) && !type.IsAbstract)
            .Select(type => AccessTools.DeclaredMethod(type, nameof(OrbModel.Passive)))
            .OfType<MethodBase>();
    }

    static void Prefix(OrbModel __instance)
    {
        if (!OrbPassiveTriggerCountPatch.PendingTriggers.TryGetValue(__instance, out PendingOrbTriggers? triggers))
        {
            return;
        }
        triggers.Remaining--;
        bool isLastTrigger = triggers.Remaining <= 0;
        if (isLastTrigger)
        {
            OrbPassiveTriggerCountPatch.PendingTriggers.Remove(__instance);
        }
        if (CombatManager.Instance.IsOverOrEnding)
        {
            return;
        }
        if (triggers.EmotionChip != null)
        {
            RelicStatsCache.UpdateRunStats(triggers.EmotionChip.Id.Entry, new List<int> { 1 });
            RelicStatsCache.UpdateCombatStats(triggers.EmotionChip.Id.Entry, new List<int> { 1 });
        }
        if (isLastTrigger && triggers.GoldPlatedCables != null)
        {
            RelicStatsCache.UpdateRunStats(triggers.GoldPlatedCables.Id.Entry, new List<int> { 1 });
            RelicStatsCache.UpdateCombatStats(triggers.GoldPlatedCables.Id.Entry, new List<int> { 1 });
        }
    }
}
