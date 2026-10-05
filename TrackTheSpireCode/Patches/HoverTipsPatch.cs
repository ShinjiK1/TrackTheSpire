using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;

namespace TrackTheSpire.TrackTheSpireCode.Patches;

[HarmonyPatch(typeof(RelicModel), nameof(RelicModel.HoverTips), MethodType.Getter)]
public static class  HoverTipsPatch
{
    public static void Postfix(RelicModel __instance, ref IEnumerable<IHoverTip> __result)
    {
        MainFile.Logger.Info("Running patch");
        MainFile.Logger.Info("Running patch for, " + __instance.Title);

        string tableName = "static_hover_tips";
        string item = "TrackTheSpire-Test_Message";
        LocString title = new LocString(tableName, item + ".title");
        LocString description = new LocString(tableName, item + ".description");
        var ourTip = new HoverTip(title, description);

        var list = __result.ToList();
        list.Add(ourTip);
        __result = list;
    }
}
