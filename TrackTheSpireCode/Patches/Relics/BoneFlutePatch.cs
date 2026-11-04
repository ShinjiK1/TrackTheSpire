using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Models.Monsters;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

[HarmonyPatch(typeof(BoneFlute), nameof(BoneFlute.AfterAttack))]
public static class BoneFlutePatch
{
    static void Postfix(BoneFlute __instance, AttackCommand command)
    {
        //Same trigger conditions as BoneFlute.AfterAttack
        if (!(command.Attacker?.Monster is Osty))
        {
            return;
        }
        if (command.Attacker.PetOwner?.Creature != __instance.Owner.Creature)
        {
            return;
        }
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        //No block is gained if Osty's attack ended the combat
        if (!RelicEffectHelpers.CanGainBlock(__instance.Owner.Creature))
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { __instance.DynamicVars.Block.IntValue });
        RelicStatsCache.UpdateCombatStats(__instance.Id.Entry, new List<int> { __instance.DynamicVars.Block.IntValue });
    }
}
