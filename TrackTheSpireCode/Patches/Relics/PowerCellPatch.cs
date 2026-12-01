using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

//PowerCell moves 0-cost cards from its owner's draw pile to their hand at the start of their first turn of each combat
//(BeforeSideTurnStart, before their hand draw). The cards are counted by RelicCardAddPatch while PowerCell is marked.
[HarmonyPatch(typeof(PowerCell), nameof(PowerCell.BeforeSideTurnStart))]
public static class PowerCellPatch
{
    static void Prefix(PowerCell __instance, out RelicModel? __state)
    {
        RelicEffectHelpers.MarkAddingCards(__instance, out __state);
    }

    static void Postfix(RelicModel? __state)
    {
        RelicEffectHelpers.UnmarkAddingCards(__state);
    }
}
