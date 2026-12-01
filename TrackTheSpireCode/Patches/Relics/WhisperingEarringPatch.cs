using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

//WhisperingEarring raises its owner's max energy, which is given at the start of every turn (see RelicEffectHelpers.TurnStartEnergyMethods)
[HarmonyPatch]
public static class WhisperingEarringEnergyPatch
{
    static IEnumerable<MethodBase> TargetMethods()
    {
        return RelicEffectHelpers.TurnStartEnergyMethods();
    }

    static void Prefix(Player ____player)
    {
        RelicEffectHelpers.TrackMaxEnergyRelic<WhisperingEarring>(____player);
    }
}

//On its owner's first turn, WhisperingEarring plays the cards in their hand for them (AfterAutoPrePlayPhaseEnteredLate).
//It counts how many it plays in a local variable, so we mark while it's running and count the cards it plays in WhisperingEarringCardPatch.
[HarmonyPatch(typeof(WhisperingEarring), nameof(WhisperingEarring.AfterAutoPrePlayPhaseEnteredLate))]
public static class WhisperingEarringAutoPlayPatch
{
    //The local player's WhisperingEarring while it's playing their cards, otherwise null
    internal static WhisperingEarring? Playing;

    //Set in a Prefix rather than the Postfix, because the Postfix only runs once the first card is already being played
    static void Prefix(WhisperingEarring __instance, Player player)
    {
        if (player != __instance.Owner || __instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        Playing = __instance;
    }

    static void Postfix(WhisperingEarring __instance, ref Task __result)
    {
        if (Playing != __instance)
        {
            return;
        }
        __result = StopTrackingWhenDone(__instance, __result);
    }

    //The cards are played over several awaits, so stop counting once it's finished (or failed)
    private static async Task StopTrackingWhenDone(WhisperingEarring whisperingEarring, Task autoPlayTask)
    {
        try
        {
            await autoPlayTask;
        }
        finally
        {
            if (Playing == whisperingEarring)
            {
                Playing = null;
            }
        }
    }
}

//WhisperingEarring spends each card's cost (CardModel.SpendResources) right before playing it, once per card it plays.
//The owner can't play cards themselves until it's done (it runs before their turn's play phase).
[HarmonyPatch(typeof(CardModel), nameof(CardModel.SpendResources))]
public static class WhisperingEarringCardPatch
{
    static void Prefix(CardModel __instance)
    {
        WhisperingEarring? whisperingEarring = WhisperingEarringAutoPlayPatch.Playing;
        if (whisperingEarring == null || __instance.Owner != whisperingEarring.Owner)
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(whisperingEarring.Id.Entry, new List<int> { 0, 1 });
    }
}
