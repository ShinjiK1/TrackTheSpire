using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;

//At the start of its owner's turn, if they lost HP on their previous turn, EmotionChip triggers each of their orbs' passive through
//OrbCmd.Passive with countAffectedByHooks (only EmotionChip passes it). OrbCmd.Passive goes straight into OrbModel.TriggerPassive,
//which works out the trigger count before its first await, so the orb is marked until then and OrbPassivePatch counts its triggers.
[HarmonyPatch(typeof(OrbCmd), nameof(OrbCmd.Passive))]
public static class EmotionChipPatch
{
    private static OrbModel? _triggeringOrb;

    static void Prefix(OrbModel orb, bool countAffectedByHooks)
    {
        if (countAffectedByHooks)
        {
            _triggeringOrb = orb;
        }
    }

    //OrbCmd.Passive doesn't trigger the orb once combat is over or ending, so the mark may not have been claimed
    static void Postfix()
    {
        _triggeringOrb = null;
    }

    //The local player's EmotionChip, if it's triggering this orb right now
    internal static EmotionChip? ClaimOrbTrigger(OrbModel orb)
    {
        if (orb != _triggeringOrb)
        {
            return null;
        }
        _triggeringOrb = null;
        EmotionChip? emotionChip = orb.Owner.GetRelic<EmotionChip>();
        if (emotionChip == null || emotionChip.Owner.NetId != LocalContext.NetId)
        {
            return null;
        }
        return emotionChip;
    }
}
