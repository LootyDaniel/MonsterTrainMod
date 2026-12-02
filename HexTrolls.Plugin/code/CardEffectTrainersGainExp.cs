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
    /// Permanent EXP / Level progression. No mutation on summon or celebrate.
    ///
    /// Source of truth: saved deck card upgrades, never temporary unit stacks.
    /// Level = 1 + number of permanent level-bonus upgrades for any supported unit.
    /// EXP = sum of binary TrainersEXPBit upgrades (1, 2, 4 ...).
    ///
    /// param_int=0: kill EXP award, and permanent upgrade ONLY on level-up.
    /// param_int=1: summon / celebrate => strictly NO OPERATION.
    ///
    /// On a level-up, spend 10 * current Level, keep leftovers, and support
    /// as many consecutive level-ups as the EXP permits.
    /// </summary>
    public sealed class CardEffectTrainersGainExp : CardEffectBase
    {
        private const int ExpPerLevel = 10;
        private const int ExpBitCount = 20;
        private const int MaxLevel = 100000;
        private const string ExpId = "hextrolls.plugin_exp";

        public override PropDescriptions CreateEditorInspectorDescriptions()
        {
            return new PropDescriptions();
        }

        public override bool TestEffect(CardEffectState effect,
            CardEffectParams parameters, ICoreGameManagers managers)
        {
            return parameters != null && parameters.selfTarget != null &&
                !parameters.selfTarget.IsDestroyed &&
                parameters.selfTarget.GetTeamType() == Team.Type.Monsters && managers != null &&
                managers.GetSaveManager() != null &&
                !managers.GetSaveManager().PreviewMode;
        }

        public override IEnumerator ApplyEffect(CardEffectState effect,
            CardEffectParams parameters, ICoreGameManagers managers, ISystemManagers systems)
        {
            if (!TestEffect(effect, parameters, managers))
                yield break;

            // Summon and Celebrate are observational only.  Never change the
            // unit's Level, EXP, stats, or saved card when it enters combat.
            // Initial permanent upgrades are already transferred by the game,
            // like Multistrike.  Only a real kill can earn EXP and level up.
            if (effect == null || effect.GetParamInt() != 0 ||
                parameters.dyingCharacter == null ||
                parameters.dyingCharacter.GetTeamType() != Team.Type.Heroes)
                yield break;

            CharacterState unit = parameters.selfTarget;
            int earned = CalculateKillExp(unit, parameters.dyingCharacter);
            if (earned <= 0)
                yield break;

            SaveManager save = managers.GetSaveManager();
            CardState sourceCard = FindSavedSourceCard(unit, save);
            if (sourceCard == null)
            {
                Warn("Cannot reconcile: no uniquely identified permanent deck card " +
                     "for the triggering unit. Nothing changed.");
                yield break;
            }

            // Resolve the ACTUAL serialized upgrade IDs from registered templates.
            // Railhead's registration key is not guaranteed to be equal to
            // CardUpgradeState.GetCardUpgradeDataId() on a saved deck card.
            UpgradeIdCatalog catalog;
            if (!TryBuildUpgradeCatalog(out catalog,
                effect != null ? effect.GetParamCardUpgradeData() : null))
            {
                Warn("Cannot reconcile: upgrade identity catalog is incomplete.");
                yield break;
            }

            CardStateModifiers modifiers = sourceCard.GetCardStateModifiers();
            if (modifiers == null)
            {
                Warn("Cannot reconcile: source deck card has no modifiers.");
                yield break;
            }
            IList<CardUpgradeState> savedUpgrades =
                modifiers.GetCardUpgrades() as IList<CardUpgradeState>;
            if (savedUpgrades == null)
            {
                Warn("Cannot reconcile: permanent upgrade list is not writable.");
                yield break;
            }

            // No legacy migration during combat: the permanent card is the
            // source of truth and is never altered merely to reconcile status.
            // New cards begin with exactly one LevelBaseMarker in the JSON.
            // Count levels from permanent upgrades. These are applied by the
            // native spawn pipeline. Do NOT touch live Level here.
            int oldLevel = Math.Max(1, 1 + CountLevelUpgrades(savedUpgrades, catalog));
            long savedExp = ReadStoredExp(savedUpgrades, catalog);
            if (oldLevel == 1 && savedExp == 0 && savedUpgrades.Count > 0)
                Info("Saved card has " + savedUpgrades.Count +
                     " upgrades, but no recognized progression. IDs: " +
                     DescribeUpgrades(savedUpgrades));

            long total = savedExp + (long)earned;
            int newLevel = oldLevel;
            while (newLevel < MaxLevel && total >= (long)newLevel * ExpPerLevel)
            {
                total -= (long)newLevel * ExpPerLevel;
                newLevel++;
            }
            int levelsGained = newLevel - oldLevel;
            if (total < 0 || total >= (1L << ExpBitCount))
            {
                Warn("Cannot encode " + total + " remaining EXP. Skipping change.");
                yield break;
            }

            CardUpgradeData levelBonus = effect != null ? effect.GetParamCardUpgradeData() : null;
            if (levelsGained > 0 && levelBonus == null)
            {
                Warn("Level-up needs a registered param_upgrade. No EXP spent.");
                yield break;
            }

            // Resolve templates and plan the new EXP markers BEFORE mutating
            // the card. On failure leave the original upgrade list intact.
            List<CardUpgradeData> newExpTemplates;
            if (!TryResolveExpTemplates((int)total, catalog, out newExpTemplates))
            {
                Warn("EXP marker registration incomplete. No EXP spent.");
                yield break;
            }
            if (!ReplaceExpMarkers(modifiers, savedUpgrades, newExpTemplates, catalog))
            {
                Warn("Failed to replace EXP markers. No levels added.");
                yield break;
            }
            long committedExpBeforeLevels = ReadStoredExp(
                GetSavedUpgrades(modifiers), catalog);
            if (committedExpBeforeLevels != total)
            {
                Warn("EXP failed to persist before level-up: expected " +
                     total + ", saved " + committedExpBeforeLevels +
                     ". Aborting stat changes. Card upgrades=" +
                     DescribeUpgrades(GetSavedUpgrades(modifiers)));
                yield break;
            }

            // Apply each level's combat stat bonus once. Some game versions
            // also update the source card in ApplyCardUpgrade; check the number
            // of matching upgrades before/after to prevent double-persisting.
            if (levelsGained > 0)
            {
                for (int i = 0; i < levelsGained; i++)
                {
                    if (unit.IsDestroyed)
                    {
                        Warn("Unit destroyed while processing level-up " + (i + 1));
                        break;
                    }
                    var upgrade = new CardUpgradeState();
                    upgrade.Setup(levelBonus, false, false);
                    string upgradeId = upgrade.GetCardUpgradeDataId();
                    int countBefore = CountUpgrade(GetSavedUpgrades(modifiers), upgradeId);
                    yield return unit.ApplyCardUpgrade(
                        upgrade, false, upgradeId, true,
                        false, null, null, null, false);
                    if (CountUpgrade(GetSavedUpgrades(modifiers), upgradeId) == countBefore)
                        modifiers.AddUpgrade(upgrade);
                    int after = CountUpgrade(GetSavedUpgrades(modifiers), upgradeId);
                    if (after != countBefore + 1)
                    {
                        Warn("Level bonus persistence failed: upgrade=" + upgradeId +
                             ", before=" + countBefore + ", after=" + after +
                             ". Check CardStateModifiers and ApplyCardUpgrade lifetime.");
                        break;
                    }
                }
            }

            // Calculate the Level actually stored after the upgrades have
            // landed, not the theoretical Level if an upgrade was interrupted.
            // Re-read permanent modifiers; never trust the old list reference
            // after ApplyCardUpgrade/Modifiers.AddUpgrade mutates it.
            IList<CardUpgradeState> committed = GetSavedUpgrades(modifiers);
            int finalLevel = Math.Max(1, 1 + CountLevelUpgrades(committed, catalog));
            int finalExp = (int)ReadStoredExp(committed, catalog);
            if (finalExp != (int)total || finalLevel != newLevel)
            {
                Warn("Progression did not commit as requested: wanted Level " +
                     newLevel + ", EXP " + total + "; stored Level " +
                     finalLevel + ", EXP " + finalExp +
                     ". Upgrade IDs=" + DescribeUpgrades(committed));
            }
            // No Level syncing/reapplication/removal. Native ApplyCardUpgrade
            // updates Level and stats ONLY for true level-ups. The card's
            // permanent upgrade list is the sole source of saved progression.
            // EXP legitimately decreases when a level-up spends it.
            SyncLiveStatus(unit, FindStatusId(unit, ExpId, "exp"), finalExp);
            sourceCard.UpdateCardBodyText();

            Info("Siphon" +
                 ": card=" + sourceCard.GetID() +
                 ", Level " + oldLevel + " -> " + finalLevel +
                 ", saved EXP " + savedExp + " + " + earned +
                 " earned -> " + finalExp +
                 ", level-ups " + (finalLevel - oldLevel));
        }

        // Map reward: use exactly the same saved upgrade IDs, EXP bits, and
        // 10 * current Level threshold as the combat kill award. No live combat
        // character is required, and no fake kills or Celebrate triggers fire.
        private sealed class DeckExpPlan
        {
            public CardState Card;
            public CardStateModifiers Modifiers;
            public List<CardUpgradeState> Before;
            public List<CardUpgradeData> ExpTemplates;
            public CardUpgradeData LevelBonus;
            public bool NeedsBase;
            public int NewLevel;
            public int LevelsGained;
            public int RemainingExp;
        }

        internal static bool TryAwardDeckExp(SaveManager save, int earned,
            CardState visitAnchor, CardUpgradeState visitMarker, out int count)
        {
            count = 0;
            if (save == null || save.PreviewMode || earned <= 0 || visitAnchor == null || visitMarker == null)
                return false;
            var deck = save.GetDeckState();
            if (deck == null || !deck.Contains(visitAnchor)) return false;
            var anchorModifiers = visitAnchor.GetCardStateModifiers();
            var anchorUpgrades = GetSavedUpgrades(anchorModifiers);
            if (anchorUpgrades == null || anchorUpgrades.IsReadOnly) return false;
            string visitId = visitMarker.GetCardUpgradeDataId();
            if (string.IsNullOrEmpty(visitId) || CountUpgrade(anchorUpgrades, visitId) != 0) return false;
            var anchorBefore = new List<CardUpgradeState>(anchorUpgrades);
            var plans = new List<DeckExpPlan>();
            bool mutated = false;
            try
            {
                if (!TryBuildUpgradeCatalog(out var catalog, null)) return false;
                var registry = Railend.GetContainer().GetInstance<IRegister<CardUpgradeData>>();
                var cards = Railend.GetContainer().GetInstance<IRegister<CardData>>();
                if (registry == null || cards == null) return false;
                var levelByCardId = new Dictionary<string, CardUpgradeData>(StringComparer.Ordinal);
                // Resolve registered runtime CardData IDs rather than display names;
                // every numbered/evolved form has its own existing stat template.
                foreach (string spec in PocketMonLines)
                {
                    var parts = spec.Split(':');
                    for (int form = 1; form <= int.Parse(parts[1]); form++)
                    {
                        string prefix = "TrainersPocketMon" + parts[0] + "Form" + form;
                        if (!cards.TryGetValue(MyPluginInfo.PLUGIN_GUID + "-Card-" + prefix + "Card", out var cardData) || cardData == null ||
                            !registry.TryGetValue(MyPluginInfo.PLUGIN_GUID + "-Upgrade-" + prefix + "LevelStatBonus", out var bonus) || bonus == null)
                        {
                            Warn("Trainer Center: missing card/level template for " + prefix);
                            return false;
                        }
                        levelByCardId[cardData.GetID()] = bonus;
                    }
                }
                if (!registry.TryGetValue(MyPluginInfo.PLUGIN_GUID + "-Upgrade-TrainersCenterGenericLevelBonus", out var genericBonus) || genericBonus == null)
                    return false;
                // Non-PocketMon do not have authored per-level attack/HP bonuses.
                // They still receive the requested permanent EXP and Level markers,
                // but no new stat-growth rule is invented for allied units/champions.
                var allData = save.GetAllGameData()?.GetAllCardData();
                if (allData == null) return false;
                var monsterIds = new HashSet<string>(allData.Where(c => c != null && c.GetCardType() == CardType.Monster && !c.IsUnitAbility()).Select(c => c.GetID()), StringComparer.Ordinal);
                foreach (var id in levelByCardId.Keys) monsterIds.Add(id);
                foreach (var card in deck.ToArray())
                {
                    if (card == null || (!card.IsChampionCard() && !monsterIds.Contains(card.GetCardDataID()))) continue;
                    if (!levelByCardId.TryGetValue(card.GetCardDataID(), out var bonus)) bonus = genericBonus;
                    var modifiers = card.GetCardStateModifiers();
                    var upgrades = GetSavedUpgrades(modifiers);
                    if (upgrades == null || upgrades.IsReadOnly) return false;
                    int oldLevel = Math.Max(1, 1 + CountLevelUpgrades(upgrades, catalog));
                    int newLevel = oldLevel;
                    long total = ReadStoredExp(upgrades, catalog) + earned;
                    while (newLevel < MaxLevel && total >= (long)newLevel * ExpPerLevel)
                    {
                        total -= (long)newLevel * ExpPerLevel;
                        newLevel++;
                    }
                    if (total < 0 || total >= (1L << ExpBitCount) ||
                        !TryResolveExpTemplates((int)total, catalog, out var expTemplates)) return false;
                    plans.Add(new DeckExpPlan {
                        Card = card, Modifiers = modifiers, Before = new List<CardUpgradeState>(upgrades),
                        ExpTemplates = expTemplates, LevelBonus = bonus,
                        NeedsBase = CountUpgrade(upgrades, catalog.RuntimeIds["TrainersLevelBaseMarker"]) == 0,
                        NewLevel = newLevel, LevelsGained = newLevel - oldLevel, RemainingExp = (int)total
                    });
                }
                if (plans.Count == 0) return false;
                // All recipients and templates are validated before the first edit.
                // Apply the visit marker and progression in the same save operation.
                mutated = true;
                foreach (var plan in plans)
                {
                    if (!ReplaceExpMarkers(plan.Modifiers, GetSavedUpgrades(plan.Modifiers), plan.ExpTemplates, catalog))
                        throw new InvalidOperationException("EXP markers failed for " + plan.Card.GetID());
                    if (plan.NeedsBase)
                    {
                        var baseMarker = new CardUpgradeState();
                        baseMarker.Setup(catalog.Templates["TrainersLevelBaseMarker"], false, false);
                        plan.Modifiers.AddUpgrade(baseMarker);
                    }
                    for (int level = 0; level < plan.LevelsGained; level++)
                    {
                        var upgrade = new CardUpgradeState();
                        upgrade.Setup(plan.LevelBonus, false, false);
                        plan.Modifiers.AddUpgrade(upgrade);
                    }
                    var committed = GetSavedUpgrades(plan.Modifiers);
                    if (CountUpgrade(committed, catalog.RuntimeIds["TrainersLevelBaseMarker"]) != 1 ||
                        1 + CountLevelUpgrades(committed, catalog) != plan.NewLevel ||
                        ReadStoredExp(committed, catalog) != plan.RemainingExp)
                        throw new InvalidOperationException("Saved progression did not match planned values for " + plan.Card.GetID());
                }
                anchorModifiers.AddUpgrade(visitMarker);
                if (CountUpgrade(GetSavedUpgrades(anchorModifiers), visitId) != 1)
                    throw new InvalidOperationException("Trainer Center visit marker did not persist.");
                foreach (var plan in plans) plan.Card.UpdateCardBodyText();
                save.Save(true, false);
                count = plans.Count;
                return true;
            }
            catch (Exception ex)
            {
                Warn("Trainer Center award failed: " + ex);
                if (mutated)
                {
                    // Restore snapshots, including the champion visit flag, on a
                    // failed transaction instead of leaving partially trained cards.
                    foreach (var plan in plans)
                    {
                        try { RestoreDeckUpgrades(plan.Modifiers, plan.Before); plan.Card.UpdateCardBodyText(); }
                        catch (Exception rollback) { Warn("Trainer Center card rollback failed: " + rollback); }
                    }
                    try { RestoreDeckUpgrades(anchorModifiers, anchorBefore); visitAnchor.UpdateCardBodyText(); }
                    catch (Exception rollback) { Warn("Trainer Center visit rollback failed: " + rollback); }
                }
                return false;
            }
        }

        private static void RestoreDeckUpgrades(CardStateModifiers modifiers, List<CardUpgradeState> before)
        {
            var upgrades = GetSavedUpgrades(modifiers);
            upgrades.Clear();
            foreach (var upgrade in before) upgrades.Add(upgrade);
        }

        private static int CalculateKillExp(CharacterState unit, CharacterState slain)
        {
            if (slain == null)
                return 0;
            RoomState floor = unit.GetCurrentRoom();
            if (floor == null)
            {
                Warn("Siphon recipient is no longer on a floor. No kill reward.");
                return 0;
            }

            var allies = new List<CharacterState>();
            floor.AddCharactersToList(allies, Team.Type.Monsters);
            int living = allies.Count(c => c != null && c.IsAlive && !c.IsDestroyed);
            if (living < 1)
                return 0;

            // Keep existing rule: enemy Max HP + Attack, divided equally among
            // surviving allies on the floor, including allies without Level.
            long value = (long)Math.Max(0, slain.GetMaxHP()) +
                         Math.Max(0, slain.GetAttackDamage());
            return (int)Math.Min(int.MaxValue, value / living);
        }

        // A Trainworks registration key (used by IRegister.TryGetValue) is
        // NOT the authoritative CardUpgradeState ID saved in a run.
        // Build a probe CardUpgradeState from the registered CardUpgradeData
        // and compare its GetCardUpgradeDataId() against the saved cards.
        private sealed class UpgradeIdCatalog
        {
            public readonly Dictionary<string, string> RuntimeIds =
                new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            public readonly Dictionary<string, CardUpgradeData> Templates =
                new Dictionary<string, CardUpgradeData>(StringComparer.OrdinalIgnoreCase);
            public readonly Dictionary<string, int> ExpBits =
                new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            public readonly HashSet<string> LevelIds =
                new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        }

        // All existing Trainer PocketMon lines.  Keep the entire evolution line
        // registered so a later form can still recognize level upgrades inherited
        // from earlier forms.  Missing optional forms are harmless; the Level
        // mechanic must not depend on the old Assistant starter units.
        private static readonly string[] PocketMonLines = TrainersPocketMonCatalog.CreatureLines;

        private static bool TryBuildUpgradeCatalog(out UpgradeIdCatalog catalog,
            CardUpgradeData activeLevelBonus)
        {
            catalog = new UpgradeIdCatalog();
            var registry = Railend.GetContainer().GetInstance<IRegister<CardUpgradeData>>();
            if (registry == null)
            {
                Warn("CardUpgradeData registry is null.");
                return false;
            }

            // The base marker and EXP bits are common progression infrastructure.
            // They are required, independent of which individual units exist.
            if (!RegisterRuntimeId(registry, catalog, "TrainersLevelBaseMarker"))
                return false;

            // No Assistant-specific upgrades or dependencies are required.

            // Every registered PocketMon form has its own stat+Level upgrade.
            // The saved card may also contain bonuses inherited from earlier
            // evolutionary forms, so count all forms, not only the current one.
            foreach (string spec in PocketMonLines)
            {
                string[] parts = spec.Split(':');
                int forms = int.Parse(parts[1]);
                for (int form = 1; form <= forms; form++)
                {
                    string upgradeName = "TrainersPocketMon" + parts[0] +
                        "Form" + form + "LevelStatBonus";
                    RegisterOptionalLevelBonus(registry, catalog, upgradeName);
                }
            }

            foreach (string name in new[] { "TrainersStarterLevelStatBonus", "TrainersBannerLevelStatBonus", "TrainersVeteranLevelStatBonus", "TrainersCenterGenericLevelBonus" })
                RegisterOptionalLevelBonus(registry, catalog, name);

            // Future/non-PocketMon units can use this same Level effect: their
            // configured param_upgrade is itself a recognized Level bonus,
            // even when its name is not part of the historical form catalog.
            if (activeLevelBonus != null)
            {
                var probe = new CardUpgradeState();
                probe.Setup(activeLevelBonus, false, false);
                string id = probe.GetCardUpgradeDataId();
                if (!string.IsNullOrEmpty(id))
                    catalog.LevelIds.Add(id);
            }

            for (int bit = 0; bit < ExpBitCount; bit++)
            {
                string name = "TrainersEXPBit" + bit.ToString("D2");
                if (!RegisterRuntimeId(registry, catalog, name))
                    return false;
                string runtimeId = catalog.RuntimeIds[name];
                if (catalog.ExpBits.ContainsKey(runtimeId))
                {
                    Warn("Duplicate runtime EXP marker ID: " + runtimeId);
                    return false;
                }
                catalog.ExpBits.Add(runtimeId, bit);
            }
            return true;
        }

        private static void RegisterOptionalLevelBonus(
            IRegister<CardUpgradeData> registry, UpgradeIdCatalog catalog,
            string shortName)
        {
            string key = MyPluginInfo.PLUGIN_GUID + "-Upgrade-" + shortName;
            CardUpgradeData template;
            if (!registry.TryGetValue(key, out template) || template == null)
                return;

            var probe = new CardUpgradeState();
            probe.Setup(template, false, false);
            string id = probe.GetCardUpgradeDataId();
            if (!string.IsNullOrEmpty(id))
                catalog.LevelIds.Add(id);
        }

        private static bool RegisterRuntimeId(IRegister<CardUpgradeData> registry,
            UpgradeIdCatalog catalog, string shortName)
        {
            string registrationKey = MyPluginInfo.PLUGIN_GUID + "-Upgrade-" + shortName;
            CardUpgradeData template;
            if (!registry.TryGetValue(registrationKey, out template) || template == null)
            {
                Warn("Missing registered upgrade " + registrationKey);
                return false;
            }
            var sample = new CardUpgradeState();
            sample.Setup(template, false, false);
            string runtimeId = sample.GetCardUpgradeDataId();
            if (string.IsNullOrEmpty(runtimeId))
            {
                Warn("Registered upgrade has no serialized ID: " + registrationKey);
                return false;
            }
            catalog.Templates.Add(shortName, template);
            catalog.RuntimeIds.Add(shortName, runtimeId);
            return true;
        }

        private static IList<CardUpgradeState> GetSavedUpgrades(CardStateModifiers modifiers)
        {
            return modifiers != null
                ? modifiers.GetCardUpgrades() as IList<CardUpgradeState> : null;
        }

        private static int CountLevelUpgrades(IList<CardUpgradeState> upgrades,
            UpgradeIdCatalog catalog)
        {
            if (upgrades == null) return 0;
            int count = 0;
            foreach (CardUpgradeState upgrade in upgrades)
            {
                string id = upgrade != null ? upgrade.GetCardUpgradeDataId() : null;
                if (id != null && catalog.LevelIds.Contains(id))
                    count++;
            }
            return count;
        }

        private static int CountUpgrade(IList<CardUpgradeState> upgrades, string id)
        {
            if (upgrades == null || string.IsNullOrEmpty(id)) return 0;
            return upgrades.Count(u => u != null && string.Equals(
                u.GetCardUpgradeDataId(), id, StringComparison.OrdinalIgnoreCase));
        }

        private static long ReadStoredExp(IList<CardUpgradeState> upgrades,
            UpgradeIdCatalog catalog)
        {
            if (upgrades == null) return 0;
            long total = 0;
            foreach (CardUpgradeState upgrade in upgrades)
            {
                int bit;
                string id = upgrade != null ? upgrade.GetCardUpgradeDataId() : null;
                if (id != null && catalog.ExpBits.TryGetValue(id, out bit))
                    total += 1L << bit;
            }
            return total;
        }

        private static bool TryResolveExpTemplates(int exp,
            UpgradeIdCatalog catalog, out List<CardUpgradeData> templates)
        {
            templates = new List<CardUpgradeData>();
            for (int bit = 0; bit < ExpBitCount; bit++)
            {
                if ((exp & (1 << bit)) == 0)
                    continue;
                CardUpgradeData template;
                if (!catalog.Templates.TryGetValue(
                        "TrainersEXPBit" + bit.ToString("D2"), out template))
                    return false;
                templates.Add(template);
            }
            return true;
        }

        private static bool ReplaceExpMarkers(CardStateModifiers modifiers,
            IList<CardUpgradeState> upgrades, List<CardUpgradeData> templates,
            UpgradeIdCatalog catalog)
        {
            var before = new List<CardUpgradeState>(upgrades);
            try
            {
                for (int i = upgrades.Count - 1; i >= 0; --i)
                {
                    string id = upgrades[i] != null
                        ? upgrades[i].GetCardUpgradeDataId() : null;
                    if (id != null && catalog.ExpBits.ContainsKey(id))
                        upgrades.RemoveAt(i);
                }
                foreach (CardUpgradeData template in templates)
                {
                    var marker = new CardUpgradeState();
                    marker.Setup(template, false, false);
                    modifiers.AddUpgrade(marker);
                }
                return true;
            }
            catch (Exception ex)
            {
                Warn("EXP marker update failed: " + ex);
                try
                {
                    upgrades.Clear();
                    foreach (CardUpgradeState old in before)
                        upgrades.Add(old);
                }
                catch (Exception rollback)
                {
                    Warn("EXP rollback also failed: " + rollback);
                }
                return false;
            }
        }

        private static string DescribeUpgrades(IList<CardUpgradeState> upgrades)
        {
            if (upgrades == null) return "(null)";
            return string.Join(", ", upgrades.Where(u => u != null)
                .Take(16).Select(u => u.GetCardUpgradeDataId()).ToArray());
        }

        private static void SyncLiveStatus(CharacterState unit, string id, int desired)
        {
            int current = unit.GetStatusEffectStacks(id);
            if (current == desired)
                return;
            if (current > 0)
                unit.RemoveStatusEffect(id, current, false);
            if (desired > 0)
                unit.AddStatusEffect(id, desired, (CharacterState)null, false, false);
        }

        private static string FindStatusId(CharacterState unit, string canonicalId,
            string shortName)
        {
            if (unit.GetStatusEffectStacks(canonicalId) > 0)
                return canonicalId;
            var statuses = new List<CharacterState.StatusEffectStack>();
            unit.GetStatusEffects(ref statuses);
            foreach (CharacterState.StatusEffectStack entry in statuses)
            {
                if (entry.State == null)
                    continue;
                string id = entry.State.GetStatusId();
                if (id != null &&
                    id.StartsWith("hextrolls.plugin", StringComparison.OrdinalIgnoreCase) &&
                    (id.EndsWith("_" + shortName, StringComparison.OrdinalIgnoreCase) ||
                     id.EndsWith("-" + shortName, StringComparison.OrdinalIgnoreCase)))
                    return id;
            }
            return canonicalId;
        }

        // Reuse the exact same saved-level interpretation for Celebrate evolution.
        // Initialize a detached, newly generated trader card with exactly its advertised
        // Level and zero EXP. Never call this on an existing player card.
        internal static bool TryInitializeTradeCard(CardState card, string shortCardId, int level)
        {
            if (card == null || level < 1 || level > 1000 ||
                !TrainersPocketMonCatalog.TryFind(shortCardId, out var form) ||
                !TryBuildUpgradeCatalog(out var catalog, null)) return false;
            var mods = card.GetCardStateModifiers();
            var upgrades = GetSavedUpgrades(mods);
            if (upgrades == null || upgrades.IsReadOnly) return false;
            string bonusName = "TrainersPocketMon" + form.Line + "Form" + form.Stage + "LevelStatBonus";
            var registry = Railend.GetContainer().GetInstance<IRegister<CardUpgradeData>>();
            if (registry == null || !registry.TryGetValue(MyPluginInfo.PLUGIN_GUID + "-Upgrade-" + bonusName, out var bonus) || bonus == null ||
                !catalog.Templates.TryGetValue("TrainersLevelBaseMarker", out var marker)) return false;
            string baseId = catalog.RuntimeIds["TrainersLevelBaseMarker"];
            for (int i = upgrades.Count - 1; i >= 0; --i)
            {
                string id = upgrades[i]?.GetCardUpgradeDataId();
                if (id != null && (id == baseId || catalog.LevelIds.Contains(id) || catalog.ExpBits.ContainsKey(id)))
                    upgrades.RemoveAt(i);
            }
            var baseState = new CardUpgradeState(); baseState.Setup(marker, false, false); mods.AddUpgrade(baseState);
            for (int i = 1; i < level; ++i)
            {
                var state = new CardUpgradeState(); state.Setup(bonus, false, false); mods.AddUpgrade(state);
            }
            card.UpdateCardBodyText();
            return TryReadSavedLevel(card, out int saved) && saved == level &&
                ReadStoredExp(GetSavedUpgrades(mods), catalog) == 0;
        }

        internal static bool TryReadSavedLevel(CardState card, out int level)
        {
            level = 1;
            var upgrades = GetSavedUpgrades(card?.GetCardStateModifiers());
            if (upgrades == null || !TryBuildUpgradeCatalog(out var catalog, null)) return false;
            level = Math.Max(1, 1 + CountLevelUpgrades(upgrades, catalog));
            return true;
        }

        internal static CardState FindSavedSourceCard(CharacterState unit, SaveManager save)
        {
            if (save == null)
            {
                Warn("Card lookup failed: SaveManager is null.");
                return null;
            }
            if (unit == null)
            {
                Warn("Card lookup failed: triggering unit is null.");
                return null;
            }

            var deck = save.GetDeckState();
            if (deck == null)
            {
                Warn("Card lookup failed: GetDeckState() returned null.");
                return null;
            }

            CardState spawner = unit.GetSpawnerCard();
            if (spawner == null)
            {
                Warn("Card lookup failed: GetSpawnerCard() is null; deckCount=" + deck.Count +
                     ". Was the unit summoned without playing a permanent deck card?");
                return null;
            }

            CardState direct = deck.FirstOrDefault(c =>
                c != null && object.ReferenceEquals(c, spawner));
            if (direct != null)
                return direct;

            // A roster marker distinguishes copies even when GetID is shared by species.
            var slotOwner = TrainersNativeRosterController.ResolveSavedRosterOwner(save, spawner);
            if (slotOwner != null) return slotOwner;

            var matchingId = deck.Where(c => c != null &&
                object.Equals(c.GetID(), spawner.GetID()) &&
                string.Equals(c.GetCardDataID(), spawner.GetCardDataID(), StringComparison.Ordinal)).Take(2).ToList();
            if (matchingId.Count == 1)
                return matchingId[0];
            if (matchingId.Count > 1)
            {
                Warn("Card lookup ambiguous: multiple deck cards have spawner ID=" +
                     spawner.GetID() + "; spawnerCardData=" + spawner.GetCardDataID() +
                     "; deckCount=" + deck.Count + ". Leaving progress unchanged.");
                return null;
            }

            var sameType = deck.Where(c => c != null &&
                string.Equals(c.GetCardDataID(), spawner.GetCardDataID(),
                    StringComparison.Ordinal)).Take(3).ToList();
            if (sameType.Count == 1)
                return sameType[0];

            Warn("Card lookup failed: spawnerID=" + spawner.GetID() +
                 "; spawnerCardData=" + spawner.GetCardDataID() +
                 "; deckCount=" + deck.Count +
                 "; exactIDMatches=0; sameCardDataMatches=" +
                 (sameType.Count == 3 ? "3 or more" : sameType.Count.ToString()) +
                 ". " + (sameType.Count == 0
                     ? "The original card may have left the run deck (including via Cheat GUI)."
                     : "Multiple card copies are present; cannot safely identify which to update."));
            return null;
        }

        private static void Info(string message)
        {
            global::HexTrolls.Plugin.Plugin.Logger.LogInfo("[TrainersEXP] " + message);
        }
        private static void Warn(string message)
        {
            global::HexTrolls.Plugin.Plugin.Logger.LogWarning("[TrainersEXP] " + message);
        }
    }
}
