using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

//MrStruggles damages all enemies at the start of its owner's turns, for the turn number. It passes its damage as a plain number,
//so it's marked while its hook runs and RelicAmountDamagePatch counts the damage.
[HarmonyPatch(typeof(MrStruggles), nameof(MrStruggles.AfterPlayerTurnStart))]
public static class MrStrugglesPatch
{
    static void Prefix(MrStruggles __instance, out RelicModel? __state)
    {
        RelicEffectHelpers.MarkDealingDamage(__instance, out __state);
    }

    static void Postfix(RelicModel? __state)
    {
        RelicEffectHelpers.UnmarkDealingDamage(__state);
    }
}
