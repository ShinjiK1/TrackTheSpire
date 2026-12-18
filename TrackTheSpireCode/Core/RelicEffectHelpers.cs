using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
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
            return CardsThatCouldBeDrawn(player, count);
        }

        // How many of count cards there are to draw and room for right now, ignoring effects that prevent drawing
        public static int CardsThatCouldBeDrawn(Player player, int count)
        {
            //Can't draw more cards than there are in the draw and discard piles, or more than there is room for in the hand
            int cardsLeftToDraw = PileType.Draw.GetPile(player).Cards.Count + PileType.Discard.GetPile(player).Cards.Count;
            int roomInHand = CardPile.MaxCardsInHand - PileType.Hand.GetPile(player).Cards.Count;
            return Math.Max(0, Math.Min(count, Math.Min(cardsLeftToDraw, roomInHand)));
        }

        // For relics that add to the start of turn hand draw (ModifyHandDraw): how many of the extra cards will actually be drawn,
        // given that count cards were already going to be drawn
        public static int AdditionalHandDrawCards(Player player, decimal count, int extraCards)
        {
            return CardsThatWouldBeDrawn(player, (int)count + extraCards, true) - CardsThatWouldBeDrawn(player, (int)count, true);
        }

        // How many of these cards CardCmd.Upgrade would actually upgrade: it skips cards that can't be upgraded (any further),
        // and does nothing once combat is ending
        public static int CardsThatWouldBeUpgraded(IEnumerable<CardModel> cards)
        {
            return CombatManager.Instance.IsEnding ? 0 : cards.Count(card => card.IsUpgradable);
        }

        // A card's current energy and star cost, including every cost modifier.
        // Cards without a cost (e.g. unplayable cards, or no star cost) have a negative cost, which counts as 0.
        public static (int energy, int stars) GetCardCost(CardModel card)
        {
            return (Math.Max(0, card.EnergyCost.GetWithModifiers(CostModifiers.All)), Math.Max(0, card.GetStarCostWithModifiers()));
        }

        // Snapshot of the cards' costs, to compare against after a relic changes them
        public static Dictionary<CardModel, (int energy, int stars)> GetCardCosts(IEnumerable<CardModel> cards)
        {
            return cards.ToDictionary(card => card, GetCardCost);
        }

        // How much energy and star cost the cards in the snapshot have lost since it was taken
        public static (int energy, int stars) CostReducedSince(Dictionary<CardModel, (int energy, int stars)> previousCosts)
        {
            (int energy, int stars) reduced = (0, 0);
            foreach ((CardModel card, (int energy, int stars) previous) in previousCosts)
            {
                (int energy, int stars) current = GetCardCost(card);
                reduced.energy += Math.Max(0, previous.energy - current.energy);
                reduced.stars += Math.Max(0, previous.stars - current.stars);
            }
            return reduced;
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

        // The whole Postfix of a damage relic patch on DamageVarOverloads: if this damage came from the local player's relic
        // of type T, replaces the damage task with one that also adds the damage dealt to that relic's stats.
        // (The patch classes themselves can't be generic, since Harmony's PatchAll skips open generic classes.)
        public static void TrackRelicDamage<T>(DamageVar damageVar, Creature? dealer, ref Task<IEnumerable<DamageResult>> damageTask, bool updateCombatStats = true) where T : RelicModel
        {
            T? relic = FindRelicDealingDamage<T>(dealer, damageVar);
            if (relic == null || relic.Owner.NetId != LocalContext.NetId)
            {
                return;
            }
            damageTask = UpdateStatsAfterDamage(relic, damageTask, updateCombatStats);
        }

        // CreatureCmd.Damage is async and hands back its task before the damage is done (it's dealt over several awaits,
        // e.g. hit animations), so this waits for the damage to finish before adding the damage dealt to the relic's stats.
        // Returns the same results, so the game's code awaiting the damage gets exactly what it would have.
        public static async Task<IEnumerable<DamageResult>> UpdateStatsAfterDamage(RelicModel relic, Task<IEnumerable<DamageResult>> damageTask, bool updateCombatStats = true)
        {
            IEnumerable<DamageResult> results = await damageTask;
            int damageDealt = DamageDealt(results);
            if (damageDealt > 0)
            {
                RelicStatsCache.UpdateRunStats(relic.Id.Entry, new List<int> { damageDealt });
                if (updateCombatStats)
                {
                    RelicStatsCache.UpdateCombatStats(relic.Id.Entry, new List<int> { damageDealt });
                }
            }
            return results;
        }

        // Some relics (LostWisp, MrStruggles, ObsidianVice) pass their damage to CreatureCmd.Damage as a plain number instead of their
        // DamageVar, so their damage can't be told apart by the DamageVar. Their patches mark the relic while its hook runs
        // (MarkDealingDamage in a Prefix, UnmarkDealingDamage in the Postfix), and RelicAmountDamagePatch claims the mark on the
        // CreatureCmd.Damage call its owner makes. The relics make that call before their first await, so it happens while marked.
        // (CharonsAshes works the same way with its own mark, see CharonsAshesPatch.)
        public static RelicModel? RelicDealingAmountDamage;

        // Marks the local player's relic as dealing damage, storing the previous mark so UnmarkDealingDamage can restore it
        public static void MarkDealingDamage(RelicModel relic, out RelicModel? previousMark)
        {
            previousMark = RelicDealingAmountDamage;
            if (relic.Owner.NetId != LocalContext.NetId)
            {
                return;
            }
            RelicDealingAmountDamage = relic;
        }

        public static void UnmarkDealingDamage(RelicModel? previousMark)
        {
            RelicDealingAmountDamage = previousMark;
        }

        // Some relics (Ocarina, OrangeDough, BigHat, PowerCell, BurningSticks) add cards to their owner's hand with one CardPileCmd call, made before their
        // first await. Their patches mark the relic while its hook runs (MarkAddingCards in a Prefix, UnmarkAddingCards in the Postfix),
        // and RelicCardAddPatch claims the mark on that call and counts the cards once they've been added.
        public static RelicModel? RelicAddingCards;

        // Marks the local player's relic as adding cards, storing the previous mark so UnmarkAddingCards can restore it
        public static void MarkAddingCards(RelicModel relic, out RelicModel? previousMark)
        {
            previousMark = RelicAddingCards;
            if (relic.Owner.NetId != LocalContext.NetId)
            {
                return;
            }
            RelicAddingCards = relic;
        }

        public static void UnmarkAddingCards(RelicModel? previousMark)
        {
            RelicAddingCards = previousMark;
        }

        // The game gives the player their energy for the turn once per turn, in CombatManager.SetupPlayerTurn: it sets their energy to
        // their max energy (ResetEnergy), or adds their max energy on top of their unspent energy if they have IceCream (AddMaxEnergyToCurrent).
        // Relics that raise max energy are tracked there rather than in ModifyMaxEnergy, which runs every time MaxEnergy is read.
        public static IEnumerable<MethodBase> TurnStartEnergyMethods()
        {
            yield return AccessTools.Method(typeof(PlayerCombatState), nameof(PlayerCombatState.ResetEnergy));
            yield return AccessTools.Method(typeof(PlayerCombatState), nameof(PlayerCombatState.AddMaxEnergyToCurrent));
        }

        // The whole Prefix of a max energy relic patch on TurnStartEnergyMethods: if the local player whose turn is starting has a relic
        // of type T, adds the energy it adds to their max energy this turn to its run and combat stats (index 0 of each).
        // Max energy is set rather than gained, so effects that stop energy gain (e.g. No Energy Gain) don't stop it.
        public static void TrackMaxEnergyRelic<T>(Player player) where T : RelicModel
        {
            T? relic = player.GetRelic<T>();
            if (relic == null || relic.Owner.NetId != LocalContext.NetId)
            {
                return;
            }
            //These relics add a flat amount (or nothing, e.g. PaelsFlesh before turn 3), so asking the relic itself what it adds to 0
            //gives exactly what it adds this turn, with the same conditions it uses
            int energy = (int)relic.ModifyMaxEnergy(player, 0m);
            if (energy <= 0)
            {
                return;
            }
            RelicStatsCache.UpdateRunStats(relic.Id.Entry, new List<int> { energy });
            RelicStatsCache.UpdateCombatStats(relic.Id.Entry, new List<int> { energy });
        }
    }
}
