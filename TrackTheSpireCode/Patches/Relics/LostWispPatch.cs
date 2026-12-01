using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

//LostWisp damages all enemies when its owner plays a Power. It passes its damage as a plain number rather than its DamageVar,
//so it's marked while its hook runs and RelicAmountDamagePatch counts the damage.
[HarmonyPatch(typeof(LostWisp), nameof(LostWisp.AfterCardPlayed))]
public static class LostWispPatch
{
    static void Prefix(LostWisp __instance, out RelicModel? __state)
    {
        RelicEffectHelpers.MarkDealingDamage(__instance, out __state);
    }

    static void Postfix(RelicModel? __state)
    {
        RelicEffectHelpers.UnmarkDealingDamage(__state);
    }
}
