using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

//IceCream stops the player's energy from being reset at the start of their turn (ShouldPlayerResetEnergy), and IceCream is the only thing that does.
//When it's not reset, the game adds the turn's energy on top of the unspent energy instead (CombatManager.SetupPlayerTurn), so we patch that.
[HarmonyPatch(typeof(PlayerCombatState), nameof(PlayerCombatState.AddMaxEnergyToCurrent))]
public static class IceCreamPatch
{
    static void Prefix(PlayerCombatState __instance, Player ____player)
    {
        IceCream? iceCream = ____player.GetRelic<IceCream>();
        if (iceCream == null)
        {
            return;
        }
        if (iceCream.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        //The energy left over from last turn, which would otherwise have been lost
        int energyKept = __instance.Energy;
        if (energyKept <= 0)
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(iceCream.Id.Entry, new List<int> { energyKept });
        RelicStatsCache.UpdateCombatStats(iceCream.Id.Entry, new List<int> { energyKept });
    }
}
