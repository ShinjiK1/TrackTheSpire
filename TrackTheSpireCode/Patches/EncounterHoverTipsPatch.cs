using HarmonyLib;
using Godot;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using System.Collections.Generic;
using System.Linq;

namespace TrackTheSpire.TrackTheSpireCode.Patches;

[HarmonyPatch(
    typeof(NHoverTipSet),
    nameof(NHoverTipSet.CreateAndShow),
    typeof(Control),
    typeof(IEnumerable<IHoverTip>),
    typeof(HoverTipAlignment)
)]
public static class EncounterHoverTipsPatch
{
    public static void Prefix(Control owner, ref IEnumerable<IHoverTip> hoverTips)
    {
        // Find the creature associated with the hover tip.
        NCreature? creature = GetCreature(owner);

        if (creature == null)
            return;

        // Don't display encounter stats when hovering over the player.
        if (creature.Entity.Side.ToString() == "Player")
            return;

        // Get the current run state.
        RunState? state = RunManager.Instance.DebugOnlyGetState();

        if (state?.CurrentRoom is not CombatRoom combatRoom)
            return;

        // Get the current encounter ID.
        string encounterId = "ENCOUNTER." + combatRoom.Encounter.Id.Entry;

        // Get the selected run category.
        var category = StatHoverTip.CategoryToShow();

        // Retrieve the encounter statistics.
        string description = RunExtract.GetFormattedEncounterStats(
            encounterId,
            category
        );

        // Add the encounter statistics to the existing hover tips.
        hoverTips = hoverTips.Append(
            StatHoverTip.Create(
                StatHoverTip.Encounter,
                description
            )
        );
    }

    private static NCreature? GetCreature(Control owner)
    {
        Node? current = owner;

        while (current != null)
        {
            if (current is NCreature creature)
                return creature;

            current = current.GetParent();
        }

        return null;
    }
}