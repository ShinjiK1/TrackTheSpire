using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

//BigHat adds random Ethereal cards to its owner's hand at the start of their first turn of each combat.
//The cards are counted by RelicCardAddPatch while BigHat is marked.
[HarmonyPatch(typeof(BigHat), nameof(BigHat.AfterSideTurnStart))]
public static class BigHatPatch
{
    static void Prefix(BigHat __instance, out RelicModel? __state)
    {
        RelicEffectHelpers.MarkAddingCards(__instance, out __state);
    }

    static void Postfix(RelicModel? __state)
    {
        RelicEffectHelpers.UnmarkAddingCards(__state);
    }
}
