using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;
using MegaCrit.Sts2.Core.Rooms;
using TrackTheSpire.TrackTheSpireCode;

[HarmonyPatch(typeof(AmethystAubergine), nameof(AmethystAubergine.TryModifyRewards))]
public static class AmethystAuberginePatch
{
    static void Postfix(AmethystAubergine __instance, Player player, List<Reward> rewards, AbstractRoom? room)
    {
        if (player != __instance.Owner)
        {
            return;
        }
        if (room == null)
        {
            return;
        }
        if (!room.RoomType.IsCombatRoom())
        {
            return;
        }
        if (room.RoomType == RoomType.Boss && player.RunState.CurrentActIndex >= player.RunState.Acts.Count - 1)
        {
            return;
        }
        // Ectoplasm relic prevents gold gain, so if the player has it we do not update the gold gained stats anymore
        if (__instance.Owner.GetRelic<Ectoplasm>() != null)
        {
            return;
        }
        MainFile.Logger.Info("Got Here");
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { __instance.DynamicVars.Gold.IntValue });
    }
}
