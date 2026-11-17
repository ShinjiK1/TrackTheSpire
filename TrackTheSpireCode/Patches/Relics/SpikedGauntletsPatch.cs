using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

//SpikedGauntlets raises its owner's max energy, which is given at the start of every turn (see RelicEffectHelpers.TurnStartEnergyMethods)
[HarmonyPatch]
public static class SpikedGauntletsPatch
{
    static IEnumerable<MethodBase> TargetMethods()
    {
        return RelicEffectHelpers.TurnStartEnergyMethods();
    }

    static void Prefix(Player ____player)
    {
        RelicEffectHelpers.TrackMaxEnergyRelic<SpikedGauntlets>(____player);
    }
}
