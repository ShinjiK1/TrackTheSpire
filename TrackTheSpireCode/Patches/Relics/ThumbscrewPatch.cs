using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

//Thumbscrew adds a hit to its owner's multi-hit Attack cards. The game asks for the hit count both when an attack runs (AttackCommand.Execute)
//and to show the hit count on a card (HitCountVar), so we note the attacks it added a hit to here, and count the extra hit once the attack is done.
[HarmonyPatch(typeof(Thumbscrew), nameof(Thumbscrew.ModifyAttackHitCount))]
public static class ThumbscrewPatch
{
    //The attacks Thumbscrew added a hit to that haven't finished yet, with their hit count including the extra hit
    internal static readonly ConditionalWeakTable<AttackCommand, PendingAttack> PendingAttacks = new();

    internal sealed class PendingAttack(Thumbscrew thumbscrew, int hitCount)
    {
        public Thumbscrew Thumbscrew { get; } = thumbscrew;
        public int HitCount { get; } = hitCount;
    }

    static void Postfix(Thumbscrew __instance, AttackCommand attack, int hitCount, int __result)
    {
        if (__result <= hitCount)
        {
            return;
        }
        //The hit count shown on a card comes from an attack with no targets, which is never run (a running attack needs targets)
        if (!attack.IsSingleTargeted && !attack.IsMultiTargeted)
        {
            return;
        }
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        //Thumbscrew is the only model that changes hit counts, so __result is the attack's final hit count
        PendingAttacks.AddOrUpdate(attack, new PendingAttack(__instance, __result));
    }
}

//Hook.AfterAttack runs once an attack has made all its hits (or stopped early, e.g. once every enemy is dead)
[HarmonyPatch(typeof(Hook), nameof(Hook.AfterAttack))]
public static class ThumbscrewAttackPatch
{
    static void Prefix(AttackCommand command)
    {
        if (!ThumbscrewPatch.PendingAttacks.TryGetValue(command, out ThumbscrewPatch.PendingAttack? pending))
        {
            return;
        }
        ThumbscrewPatch.PendingAttacks.Remove(command);
        //The attack's results have one entry per hit made. Thumbscrew's extra hit is the last one, so it only happened if every hit was made.
        List<List<DamageResult>> hits = command.Results.ToList();
        if (hits.Count < pending.HitCount)
        {
            return;
        }
        int extraHitDamage = RelicEffectHelpers.DamageDealt(hits[^1]);
        RelicStatsCache.UpdateRunStats(pending.Thumbscrew.Id.Entry, new List<int> { 1, extraHitDamage });
        RelicStatsCache.UpdateCombatStats(pending.Thumbscrew.Id.Entry, new List<int> { 1, extraHitDamage });
    }
}
