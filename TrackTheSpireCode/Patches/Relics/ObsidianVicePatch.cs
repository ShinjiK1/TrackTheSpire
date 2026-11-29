using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

//ObsidianVice damages a random enemy at the end of its owner's turn, for each card left in their hand. It passes its damage as a plain number,
//so it's marked while its hook runs and RelicAmountDamagePatch counts the damage.
[HarmonyPatch(typeof(ObsidianVice), nameof(ObsidianVice.BeforeSideTurnEnd))]
public static class ObsidianVicePatch
{
    static void Prefix(ObsidianVice __instance, out RelicModel? __state)
    {
        RelicEffectHelpers.MarkDealingDamage(__instance, out __state);
    }

    static void Postfix(RelicModel? __state)
    {
        RelicEffectHelpers.UnmarkDealingDamage(__state);
    }
}
