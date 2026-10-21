using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.RestSite;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

//RegalPillow doesn't heal by itself, it only increases the rest site heal amount, so we patch the rest site heal instead of the relic.
[HarmonyPatch(typeof(HealRestSiteOption), nameof(HealRestSiteOption.ExecuteRestSiteHeal))]
public static class RegalPillowPatch
{
    static void Prefix(Player player)
    {
        //Unlike BurningBlood, the healing is worked out here in the Prefix instead of comparing HP in the Postfix,
        //because other relics (like StoneHumidifier) can change the player's HP right after the rest site heal.

        if (player.NetId != LocalContext.NetId)
        {
            return;
        }
        RegalPillow? regalPillow = player.GetRelic<RegalPillow>();
        if (regalPillow == null)
        {
            return;
        }
        decimal healAmount = HealRestSiteOption.GetHealAmount(player);
        decimal healAmountWithoutPillow = healAmount - regalPillow.DynamicVars.Heal.BaseValue;
        int currentHp = player.Creature.CurrentHp;
        int maxHp = player.Creature.MaxHp;
        //Healing is rounded down and capped at max HP (same as Creature.HealInternal), so only count the extra HP that was actually healed because of the pillow
        int extraHealing = Math.Min((int)(currentHp + healAmount), maxHp) - Math.Min((int)(currentHp + healAmountWithoutPillow), maxHp);
        if (extraHealing <= 0)
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(regalPillow.Id.Entry, new List<int> { extraHealing });
    }
}
