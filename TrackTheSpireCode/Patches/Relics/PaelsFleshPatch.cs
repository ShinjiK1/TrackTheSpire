using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

//PaelsFlesh raises its owner's max energy from their third turn on, which is given at the start of every turn
//(see RelicEffectHelpers.TurnStartEnergyMethods; before turn 3 PaelsFlesh adds nothing, so nothing is counted)
[HarmonyPatch]
public static class PaelsFleshPatch
{
    static IEnumerable<MethodBase> TargetMethods()
    {
        return RelicEffectHelpers.TurnStartEnergyMethods();
    }

    static void Prefix(Player ____player)
    {
        RelicEffectHelpers.TrackMaxEnergyRelic<PaelsFlesh>(____player);
    }
}
