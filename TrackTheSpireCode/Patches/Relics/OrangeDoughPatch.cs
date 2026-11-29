using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

//OrangeDough adds random Colorless cards to its owner's hand at the start of their first turn of each combat.
//The cards are counted by RelicCardAddPatch while OrangeDough is marked.
[HarmonyPatch(typeof(OrangeDough), nameof(OrangeDough.AfterSideTurnStart))]
public static class OrangeDoughPatch
{
    static void Prefix(OrangeDough __instance, out RelicModel? __state)
    {
        RelicEffectHelpers.MarkAddingCards(__instance, out __state);
    }

    static void Postfix(RelicModel? __state)
    {
        RelicEffectHelpers.UnmarkAddingCards(__state);
    }
}
