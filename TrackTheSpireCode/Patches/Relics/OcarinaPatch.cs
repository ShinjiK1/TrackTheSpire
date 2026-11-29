using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

//Ocarina adds a random Melody card to its owner's hand before their first hand draw of each combat.
//The cards are counted by RelicCardAddPatch while Ocarina is marked.
[HarmonyPatch(typeof(Ocarina), nameof(Ocarina.BeforeHandDraw))]
public static class OcarinaPatch
{
    static void Prefix(Ocarina __instance, out RelicModel? __state)
    {
        RelicEffectHelpers.MarkAddingCards(__instance, out __state);
    }

    static void Postfix(RelicModel? __state)
    {
        RelicEffectHelpers.UnmarkAddingCards(__state);
    }
}
