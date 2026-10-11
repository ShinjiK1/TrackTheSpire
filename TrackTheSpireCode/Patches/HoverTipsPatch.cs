using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using TrackTheSpire.TrackTheSpireCode.Core;

namespace TrackTheSpire.TrackTheSpireCode.Patches;

[HarmonyPatch(typeof(RelicModel), nameof(RelicModel.HoverTips), MethodType.Getter)]
public static class  HoverTipsPatch
{
    public static void Postfix(RelicModel __instance, ref IEnumerable<IHoverTip> __result)
    {
        MainFile.Logger.Info("Running patch");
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
