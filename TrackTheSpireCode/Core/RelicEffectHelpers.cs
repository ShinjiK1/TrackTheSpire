using System.Collections.Generic;
using System.Reflection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;

namespace TrackTheSpire.TrackTheSpireCode.Core
{
    // Shared checks for whether a relic's effect will actually happen, so relic stats only count effects that really occur
    public static class RelicEffectHelpers
    {
        // Same conditions as PlayerCmd.GainEnergy: no energy is gained once combat is ending (e.g. the last enemy just died),
        // and No Energy Gain power prevents energy gain
        public static bool CanGainEnergy(Player player)
        {
            return !CombatManager.Instance.IsEnding && !player.Creature.HasPower<NoEnergyGainPower>();
        }

        // Same conditions as CreatureCmd.GainBlock
        public static bool CanGainBlock(Creature creature)
        {
            return !CombatManager.Instance.IsOverOrEnding && !creature.IsDead;
        }

        // How many cards CardPileCmd.Draw would actually draw if asked to draw count cards right now
        public static int CardsThatWouldBeDrawn(Player player, int count, bool fromHandDraw)
        {
            ICombatState? combatState = player.Creature.CombatState;
            if (combatState == null || CombatManager.Instance.IsOverOrEnding)
            {
                return 0;
            }
            //Under an effect that prevents drawing
            if (!Hook.ShouldDraw(combatState, player, fromHandDraw, out _))
            {
                return 0;
            }
            //Can't draw more cards than there are in the draw and discard piles, or more than there is room for in the hand
            int cardsLeftToDraw = PileType.Draw.GetPile(player).Cards.Count + PileType.Discard.GetPile(player).Cards.Count;
            int roomInHand = CardPile.MaxCardsInHand - PileType.Hand.GetPile(player).Cards.Count;
            return Math.Max(0, Math.Min(count, Math.Min(cardsLeftToDraw, roomInHand)));
        }

        // Relics deal damage by passing their own DamageVar to one of these CreatureCmd.Damage overloads, so damage relic patches
        // patch all of them and use FindRelicDealingDamage to pick out their relic's damage.
        // The patches take the damageVar and dealer arguments by name, so only overloads with both are returned.
        public static IEnumerable<MethodBase> DamageVarOverloads()
        {
            return typeof(CreatureCmd).GetMethods(BindingFlags.Public | BindingFlags.Static).Where(m =>
                m.Name == nameof(CreatureCmd.Damage)
                && m.GetParameters().Any(p => p.Name == "damageVar" && p.ParameterType == typeof(DamageVar))
                && m.GetParameters().Any(p => p.Name == "dealer" && p.ParameterType == typeof(Creature)));
        }

        // The dealer's relic of type T that owns this DamageVar, or null if the damage didn't come from that relic
        public static T? FindRelicDealingDamage<T>(Creature? dealer, DamageVar damageVar) where T : RelicModel
        {
            Player? player = dealer?.Player;
            if (player == null)
            {
                return null;
            }
            return player.Relics.OfType<T>().FirstOrDefault(relic => ReferenceEquals(relic.DynamicVars.Damage, damageVar));
        }

        // Total damage dealt, including damage absorbed by the enemy's block and overkill damage
        // (UnblockedDamage is only the HP lost, which stops at 0, so overkill is tracked separately)
        public static int DamageDealt(IEnumerable<DamageResult> results)
        {
            int damageDealt = 0;
            foreach (DamageResult result in results)
            {
                damageDealt += result.BlockedDamage + result.UnblockedDamage + result.OverkillDamage;
            }
            return damageDealt;
        }
    }
}
