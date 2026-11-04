using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

//The game only calls AfterModifyingGoldGained on BowlerHat when it changed the amount of gold gained, and amount is the final amount after every modifier.
[HarmonyPatch(typeof(BowlerHat), nameof(BowlerHat.AfterModifyingGoldGained))]
public static class BowlerHatPatch
{
    static void Postfix(BowlerHat __instance, Player player, decimal amount)
    {
        if (player != __instance.Owner)
        {
            return;
        }
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        //The only other gold modifier is Ectoplasm (sets it to 0), so the amount without BowlerHat is just amount divided by its multiplier.
        //Gold is rounded down when it's added (PlayerCmd.GainGold), so only count the extra gold that was actually gained.
        decimal amountWithoutHat = amount / __instance.DynamicVars["GoldIncrease"].BaseValue;
        int extraGold = (int)amount - (int)amountWithoutHat;
        if (extraGold <= 0)
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { extraGold });
    }
}
