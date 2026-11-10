using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

[HarmonyPatch(typeof(ArtOfWar), nameof(ArtOfWar.AfterEnergyReset))]
public static class ArtOfWarPatch
{
    static void Prefix(ArtOfWar __instance, Player player, bool ____anyAttacksPlayedLastTurn, out bool __state)
    {
        //Sets __state to whether ArtOfWar will give energy this turn. Its attack tracking is reset once the energy is gained, so check it here.
        __state = false;
        //Same trigger conditions as ArtOfWar.AfterEnergyReset: no attacks were played last turn
        if (player != __instance.Owner || ____anyAttacksPlayedLastTurn)
        {
            return;
        }
        PlayerCombatState? playerCombatState = __instance.Owner.PlayerCombatState;
        if (playerCombatState == null || playerCombatState.TurnNumber <= 1)
        {
            return;
        }
        __state = RelicEffectHelpers.CanGainEnergy(__instance.Owner);
    }

    static void Postfix(ArtOfWar __instance, bool __state)
    {
        if (!__state)
        {
            return;
        }
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { __instance.DynamicVars.Energy.IntValue });
        RelicStatsCache.UpdateCombatStats(__instance.Id.Entry, new List<int> { __instance.DynamicVars.Energy.IntValue });
    }
}
