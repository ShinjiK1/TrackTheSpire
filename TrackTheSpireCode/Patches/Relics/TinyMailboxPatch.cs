using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Rewards;
using TrackTheSpire.TrackTheSpireCode.Core;

//TinyMailbox adds potion rewards when its owner heals at a rest site (or an event option that works like one, e.g. DenseVegetation's Rest).
//The rewards are offered straight afterwards (HealRestSiteOption.ExecuteRestSiteHeal). They're still offered if the owner can't obtain
//potions (e.g. Sozu), since that only stops the potion being taken.
[HarmonyPatch(typeof(TinyMailbox), nameof(TinyMailbox.TryModifyRestSiteHealRewards))]
public static class TinyMailboxPatch
{
    static void Prefix(List<Reward> rewards, out int __state)
    {
        //Stores how many rewards there are before TinyMailbox adds its own
        __state = rewards.Count;
    }

    static void Postfix(TinyMailbox __instance, List<Reward> rewards, bool __result, int __state)
    {
        //TryModifyRestSiteHealRewards returns true when TinyMailbox added its potion rewards (its owner healed)
        if (!__result)
        {
            return;
        }
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        int potionsOffered = rewards.Count - __state;
        if (potionsOffered <= 0)
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { potionsOffered });
    }
}
