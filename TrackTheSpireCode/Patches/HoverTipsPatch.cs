using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Cards.Holders;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.Nodes.Screens;
using MegaCrit.Sts2.Core.Nodes.Screens.Shops;
using TrackTheSpire.TrackTheSpireCode.Core;

namespace TrackTheSpire.TrackTheSpireCode.Patches;

[HarmonyPatch(typeof(RelicModel), nameof(RelicModel.HoverTips), MethodType.Getter)]
public static class  RelicHoverTipsPatch
{
    public static void Postfix(RelicModel __instance, ref IEnumerable<IHoverTip> __result)
    {
        MainFile.Logger.Info("Running patch for, " + __instance.Title);

        string tableName = "static_hover_tips";
        string item = "TrackTheSpire-Stat_Hovertip";
        LocString title = new LocString(tableName, item + ".title");
        string description = RelicStatsCache.GetFormattedDescription(__instance.Id.Entry);
        var ourTip = new HoverTip(title, description);

        var list = __result.ToList();
        list.Add(ourTip);
        __result = list;
    }
}

// Patches the tip display rather than CardModel.HoverTips, since only the display knows what's being hovered
[HarmonyPatch(typeof(NHoverTipSet), nameof(NHoverTipSet.CreateAndShow), typeof(Control), typeof(IEnumerable<IHoverTip>), typeof(HoverTipAlignment))]
public static class CardHoverTipsPatch
{
    public static void Prefix(Control owner, ref IEnumerable<IHoverTip> hoverTips)
    {
        CardModel? card = GetCardToShowStatsFor(owner);
        if (card == null)
        {
            return;
        }

        string tableName = "static_hover_tips";
        string item = "TrackTheSpire-Stat_Hovertip";
        LocString title = new LocString(tableName, item + ".title");
        string description = RunExtract.GetFormattedCardStats(card);
        hoverTips = hoverTips.Append(new HoverTip(title, description));
    }

    private static CardModel? GetCardToShowStatsFor(Control owner)
    {
        return owner switch
        {
            NHandCardHolder => null,
            NCardHolder holder => holder.CardNode?.Model,
            // The shop and inspect view don't use card holders, so the slot or screen itself owns the tip
            NMerchantCard { Entry: MerchantCardEntry { CreationResult: { } creationResult } } => creationResult.Card,
            NInspectCardScreen inspectScreen => inspectScreen.GetNodeOrNull<NCard>("Card")?.Model,
            _ => null,
        };
    }
}