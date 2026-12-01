using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TrainworksReloaded.Base;
using TrainworksReloaded.Core;
using TrainworksReloaded.Core.Interfaces;

namespace HexTrolls.Plugin.code
{
    /// <summary>
    /// Celebrate: when a surviving PocketMon reaches its configured Evolve level,
    /// replace its identified permanent deck card with the next registered form.
    /// Copies permanent card upgrades from the saved deck card.
    /// This changes the run deck at the end of the fight, not the in-battle unit.
    /// </summary>
    public sealed class CardEffectTrainersEvolveOnCelebrate : CardEffectBase
    {
        private const string LevelId = "hextrolls.plugin_level";
        private const string EvolveId = "hextrolls.plugin_evolve";

        public override PropDescriptions CreateEditorInspectorDescriptions()
        {
            return new PropDescriptions();
        }

        public override bool TestEffect(CardEffectState effect, CardEffectParams parameters,
            ICoreGameManagers managers)
        {
            CharacterState unit = parameters != null ? parameters.selfTarget : null;
            return unit != null && unit.IsAlive && !unit.IsDestroyed &&
                unit.GetTeamType() == Team.Type.Monsters && managers != null &&
                managers.GetSaveManager() != null &&
                !managers.GetSaveManager().PreviewMode;
        }

        public override IEnumerator ApplyEffect(CardEffectState effect, CardEffectParams parameters,
            ICoreGameManagers managers, ISystemManagers systems)
        {
            CharacterState unit = parameters != null ? parameters.selfTarget : null;
            if (!TestEffect(effect, parameters, managers))
                yield break;

            var save = managers != null ? managers.GetSaveManager() : null;
            var gameData = managers != null ? managers.GetAllGameData() : null;
            if (save == null || save.PreviewMode || gameData == null)
                yield break;

            CardState oldCard = CardEffectTrainersGainExp.FindSavedSourceCard(unit, save);
            if (oldCard == null) yield break;
            var spawner = unit.GetSpawnerCard();
            if (spawner == null || !String.Equals(oldCard.GetCardDataID(), spawner.GetCardDataID(), StringComparison.Ordinal))
                yield break;
            // Match actual registered runtime IDs, not numbered display names.
            TrainersPocketMonCatalog.Form form = null;
            foreach (var candidate in TrainersPocketMonCatalog.AllForms)
            {
                if (candidate.EvolveLevel <= 0 || String.IsNullOrEmpty(candidate.NextCardId)) continue;
                var registered = FindRegisteredCard(gameData, candidate.CardId);
                if (registered != null && String.Equals(registered.GetID(), oldCard.GetCardDataID(), StringComparison.Ordinal))
                {
                    form = candidate;
                    break;
                }
            }
            if (form == null) yield break; // final forms and Gem-only routes
            CardData evolvedData = FindRegisteredCard(gameData, form.NextCardId);
            if (evolvedData == null)
            {
                Warn("Evolution destination not registered: " + form.NextCardId);
                yield break;
            }
            int requirement = form.EvolveLevel;
            int savedLevel;
            if (!CardEffectTrainersGainExp.TryReadSavedLevel(oldCard, out savedLevel))
            {
                Warn("Could not read saved Level for " + oldCard.GetID() + "; evolution cancelled.");
                yield break;
            }
            Info("Celebrate: card=" + oldCard.GetID() +
                 ", saved Level=" + savedLevel +
                 ", live Level=" + unit.GetStatusEffectStacks(LevelId) +
                 ", Evolve requirement=" + requirement);
            if (savedLevel < requirement)
                yield break;

            // Copy saved upgrades, including inherited training, EXP bits and shop upgrades.
            // Defer the roster marker so the HUD never sees two permanent owners during AddCardToDeck.
            var sourceUpgrades = oldCard.GetCardStateModifiers()?.GetCardUpgrades();
            if (sourceUpgrades == null) yield break;
            var carriedModifiers = new CardStateModifiers();
            var deferredRoster = new List<CardUpgradeState>();
            var expected = sourceUpgrades.Where(u => u != null).ToList();
            foreach (var upgrade in expected)
            {
                string id = upgrade.GetCardUpgradeDataId();
                if (!String.IsNullOrEmpty(id) && id.StartsWith("HexTrolls.Plugin-Upgrade-TrainersRosterSlot", StringComparison.OrdinalIgnoreCase))
                    deferredRoster.Add(upgrade);
                else carriedModifiers.AddUpgrade(upgrade);
            }
            if (deferredRoster.Count > 1) { Warn("Multiple roster markers; evolution cancelled."); yield break; }
            var deck = save.GetDeckState();
            if (deck == null || !deck.Any(c => Object.ReferenceEquals(c, oldCard))) yield break;
            CardState newCard = null;
            bool removedOriginal = false;
            try
            {
                newCard = save.AddCardToDeck(evolvedData, carriedModifiers, false, 0, false, false, true, false, true);
                if (newCard == null || !save.GetDeckState().Any(c => Object.ReferenceEquals(c, newCard)))
                    throw new InvalidOperationException("Replacement card was not added to the permanent deck.");
                var newModifiers = newCard.GetCardStateModifiers();
                var saved = newModifiers?.GetCardUpgrades() as IList<CardUpgradeState>;
                if (saved == null) throw new InvalidOperationException("Replacement modifiers are unavailable.");
                // Native additions may append the destination's initial Level 1 marker.
                var registry = Railend.GetContainer().GetInstance<IRegister<CardUpgradeData>>();
                if (registry.TryGetValue(MyPluginInfo.PLUGIN_GUID + "-Upgrade-TrainersLevelBaseMarker", out var baseTemplate) && baseTemplate != null)
                {
                    var probe = new CardUpgradeState(); probe.Setup(baseTemplate, false, false);
                    string baseId = probe.GetCardUpgradeDataId();
                    if (expected.Count(u => u.GetCardUpgradeDataId() == baseId) == 1)
                    {
                        while (saved.Count(u => u != null && u.GetCardUpgradeDataId() == baseId) > 1)
                            saved.RemoveAt(saved.ToList().FindLastIndex(u => u != null && u.GetCardUpgradeDataId() == baseId));
                    }
                }
                foreach (var group in expected.Where(u => !deferredRoster.Contains(u)).GroupBy(u => u.GetCardUpgradeDataId()))
                    if (saved.Count(u => u != null && u.GetCardUpgradeDataId() == group.Key) < group.Count())
                        throw new InvalidOperationException("Replacement lost a saved upgrade: " + group.Key);
                if (!CardEffectTrainersGainExp.TryReadSavedLevel(newCard, out int copiedLevel) || copiedLevel != savedLevel)
                    throw new InvalidOperationException("Replacement Level differs from original.");
                save.RemoveCardFromDeck(oldCard);
                removedOriginal = !save.GetDeckState().Any(c => Object.ReferenceEquals(c, oldCard));
                if (!removedOriginal) throw new InvalidOperationException("Original card could not be removed.");
                foreach (var upgrade in deferredRoster) newModifiers.AddUpgrade(upgrade);
                newCard.UpdateCardBodyText();
                Info(form.CardId + " -> " + form.NextCardId + " on Celebrate; saved Level " + savedLevel + ".");
            }
            catch (Exception ex)
            {
                // Before removal, discard only the speculative card. Never remove the sole remaining card.
                if (!removedOriginal && newCard != null && save.GetDeckState().Any(c => Object.ReferenceEquals(c, oldCard)))
                    try { save.RemoveCardFromDeck(newCard); } catch (Exception rollback) { Warn("Rollback: " + rollback); }
                Warn("Evolution failed: " + ex);
            }
        }

        private static CardData FindRegisteredCard(AllGameData data, string shortName)
        {
            CardData card = data.FindCardDataByName("HexTrolls.Plugin-Card-" + shortName);
            if (card != null) return card;
            card = data.FindCardDataByName(shortName);
            if (card != null) return card;
            // Some Trainworks versions prefix assets slightly differently.
            return data.GetAllCardData().FirstOrDefault(c => c != null &&
                c.name != null &&
                (c.name == shortName || c.name.EndsWith("-Card-" + shortName,
                    StringComparison.OrdinalIgnoreCase)));
        }

        private static void Info(string message)
        {
            global::HexTrolls.Plugin.Plugin.Logger.LogInfo("[TrainersEvolve] " + message);
        }

        private static void Warn(string message)
        {
            global::HexTrolls.Plugin.Plugin.Logger.LogWarning("[TrainersEvolve] " + message);
        }
    }
}
