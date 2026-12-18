using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Rewards;
using TrackTheSpire.TrackTheSpireCode.Core;

//FresnelLens (Nimble), Glitter (Glam) and WingCharm (Swift) enchant cards offered in card rewards. Their stat is how many of the cards
//they enchanted their owner took. Only card rewards count, so not cards from shops or events that FresnelLens enchants.

//A relic enchants an offered card by replacing it with an enchanted copy, always through CardCreationResult.ModifyCard. Other relics can
//replace that copy again (e.g. LavaLamp upgrading it), so each new copy keeps the relic that enchanted the card it replaces.
[HarmonyPatch]
public static class EnchantedCardRewardModifyPatch
{
    //The relic that enchanted each offered card. A card can only have one enchantment, and each of these relics gives a different one,
    //so there's at most one. Cards that are no longer used anywhere drop out of the table by themselves.
    private static readonly ConditionalWeakTable<CardModel, RelicModel> EnchantingRelics = new();

    static IEnumerable<MethodBase> TargetMethods()
    {
        //One overload takes the relic replacing the card, and the other is for replacements that don't come from a relic
        return AccessTools.GetDeclaredMethods(typeof(CardCreationResult)).Where(method => method.Name == nameof(CardCreationResult.ModifyCard));
    }

    static void Prefix(CardCreationResult __instance, CardModel card, object[] __args)
    {
        RelicModel? enchantingRelic = __args.OfType<RelicModel>().FirstOrDefault(relic => relic is FresnelLens or Glitter or WingCharm)
            ?? GetEnchantingRelic(__instance.Card);
        if (enchantingRelic != null)
        {
            EnchantingRelics.AddOrUpdate(card, enchantingRelic);
        }
    }

    internal static RelicModel? GetEnchantingRelic(CardModel card)
    {
        return EnchantingRelics.TryGetValue(card, out RelicModel? relic) ? relic : null;
    }
}

//CardReward.OnSelect runs from when the player opens a card reward until they're done with it
[HarmonyPatch(typeof(CardReward), "OnSelect")]
public static class EnchantedCardRewardSelectPatch
{
    //The card reward the local player has open, or null if they don't have one open
    internal static CardReward? Selecting;

    static void Prefix(CardReward __instance)
    {
        if (__instance.Player.NetId != LocalContext.NetId)
        {
            return;
        }
        Selecting = __instance;
    }

    static void Postfix(CardReward __instance, ref Task<bool> __result)
    {
        if (Selecting != __instance)
        {
            return;
        }
        __result = StopTrackingWhenDone(__instance, __result);
    }

    private static async Task<bool> StopTrackingWhenDone(CardReward cardReward, Task<bool> selectTask)
    {
        try
        {
            return await selectTask;
        }
        finally
        {
            if (Selecting == cardReward)
            {
                Selecting = null;
            }
        }
    }
}

//CardReward.OnSelect adds each card the player picks to their deck with this
[HarmonyPatch(typeof(CardPileCmd), nameof(CardPileCmd.Add), typeof(CardModel), typeof(PileType), typeof(CardPilePosition), typeof(AbstractModel), typeof(bool))]
public static class EnchantedCardRewardTakenPatch
{
    static void Postfix(CardModel card, PileType newPileType, ref Task<CardPileAddResult> __result)
    {
        CardReward? cardReward = EnchantedCardRewardSelectPatch.Selecting;
        if (cardReward == null || newPileType != PileType.Deck || !cardReward.Cards.Any(offered => ReferenceEquals(offered, card)))
        {
            return;
        }
        RelicModel? relic = EnchantedCardRewardModifyPatch.GetEnchantingRelic(card);
        if (relic == null)
        {
            return;
        }
        __result = UpdateStatsAfterAdding(relic, __result);
    }

    //Returns the same result, so the game's code awaiting the card gets exactly what it would have
    private static async Task<CardPileAddResult> UpdateStatsAfterAdding(RelicModel relic, Task<CardPileAddResult> addTask)
    {
        CardPileAddResult result = await addTask;
        if (result.success)
        {
            RelicStatsCache.UpdateRunStats(relic.Id.Entry, new List<int> { 1 });
        }
        return result;
    }
}
