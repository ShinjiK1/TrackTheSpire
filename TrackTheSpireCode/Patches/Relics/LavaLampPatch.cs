using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Rewards;
using TrackTheSpire.TrackTheSpireCode.Core;

//LavaLamp upgrades all card rewards after a combat where its owner took no damage. Its stat is how many card rewards it did that for,
//so a combat with more than one (e.g. from PrayerWheel) counts once for each.
[HarmonyPatch(typeof(LavaLamp), nameof(LavaLamp.TryModifyCardRewardOptionsLate))]
public static class LavaLampPatch
{
    //The card rewards that have already been counted. Ones that are no longer used anywhere drop out of the table by themselves.
    private static readonly ConditionalWeakTable<CardReward, object?> CountedRewards = new();

    static void Prefix(List<CardCreationResult> cardRewards, out List<CardModel> __state)
    {
        //Stores the cards offered before LavaLamp replaces them with upgraded copies
        __state = cardRewards.Select(reward => reward.Card).ToList();
    }

    static void Postfix(LavaLamp __instance, List<CardCreationResult> cardRewards, bool __result, List<CardModel> __state)
    {
        //TryModifyCardRewardOptionsLate returns true when LavaLamp applied, even if there was nothing left to upgrade
        if (!__result)
        {
            return;
        }
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        if (!cardRewards.Zip(__state).Any(pair => pair.First.Card.CurrentUpgradeLevel > pair.Second.CurrentUpgradeLevel))
        {
            return;
        }
        //Rerolling a card reward (Driftwood) upgrades its new cards too, but it's still the same card reward
        CardReward? cardReward = LavaLampCardRewardPatch.Modifying;
        if (cardReward == null || !CountedRewards.TryAdd(cardReward, null))
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { 1 });
    }
}

//LavaLamp is only given the cards, so this notes which card reward they're from
[HarmonyPatch]
public static class LavaLampCardRewardPatch
{
    //The card reward whose cards are being made or changed right now, if any
    internal static CardReward? Modifying;

    static IEnumerable<MethodBase> TargetMethods()
    {
        //Makes the card reward's cards, both at first and after a reroll
        yield return AccessTools.Method(typeof(CardReward), nameof(CardReward.Populate));
        //Applies a relic obtained while the card reward is already there
        yield return AccessTools.Method(typeof(CardReward), "OnRelicObtained");
    }

    static void Prefix(CardReward __instance, out CardReward? __state)
    {
        __state = Modifying;
        Modifying = __instance;
    }

    //A Finalizer also runs if the game's method throws, so a card reward can't stay noted by mistake
    static void Finalizer(CardReward? __state)
    {
        Modifying = __state;
    }
}
