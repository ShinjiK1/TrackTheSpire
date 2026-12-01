using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

//BurningSticks adds a copy of the first Skill its owner Exhausts each combat to their hand.
//The copy is counted by RelicCardAddPatch while BurningSticks is marked.
[HarmonyPatch(typeof(BurningSticks), nameof(BurningSticks.AfterCardExhausted))]
public static class BurningSticksPatch
{
    static void Prefix(BurningSticks __instance, out RelicModel? __state)
    {
        RelicEffectHelpers.MarkAddingCards(__instance, out __state);
    }

    static void Postfix(RelicModel? __state)
    {
        RelicEffectHelpers.UnmarkAddingCards(__state);
    }
}
