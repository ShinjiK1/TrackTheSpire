using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

[HarmonyPatch(typeof(GremlinHorn), nameof(GremlinHorn.AfterDeath))]
public static class GremlinHornPatch
{
    static void Prefix(GremlinHorn __instance, Creature target, out (int energy, int cards) __state)
    {
        //Sets __state to the energy and cards GremlinHorn will actually give for this death.
        //When the last enemy dies the combat is already ending, so GremlinHorn gives nothing.
        __state = (0, 0);
        if (target.Side == __instance.Owner.Creature.Side)
        {
            return;
        }
        int energy = RelicEffectHelpers.CanGainEnergy(__instance.Owner) ? __instance.DynamicVars.Energy.IntValue : 0;
        int cards = RelicEffectHelpers.CardsThatWouldBeDrawn(__instance.Owner, __instance.DynamicVars.Cards.IntValue, false);
        __state = (energy, cards);
    }

    static void Postfix(GremlinHorn __instance, (int energy, int cards) __state)
    {
        if (__state.energy <= 0 && __state.cards <= 0)
        {
            return;
        }
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { __state.energy, __state.cards });
        RelicStatsCache.UpdateCombatStats(__instance.Id.Entry, new List<int> { __state.energy, __state.cards });
    }
}
