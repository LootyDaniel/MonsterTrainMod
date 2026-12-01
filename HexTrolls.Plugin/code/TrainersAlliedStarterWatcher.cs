using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using TrainworksReloaded.Base;
using TrainworksReloaded.Core;
using TrainworksReloaded.Core.Interfaces;

namespace HexTrolls.Plugin.code
{
    // Companion to the existing Wisp watcher; the working Wisp logic is untouched.
    public sealed class TrainersAlliedStarterWatcher : MonoBehaviour
    {
        private static readonly string[] Lines = { "GassyWhelp", "BladeSpider", "FavoredImpling", "Wax" };
        private static readonly string[] NativeNames = { "Bloated Whelp", "Erratic Assistant", "Queen's Impling", "Dreg" };
        private static readonly string[][] NativeAliases = {
            new[] { "bloatedwhelp", "bloatwhelp" }, new[] { "erraticassistant" },
            new[] { "queensimpling", "queenimpling" }, new[] { "dreg" }
        };
        private float next;
        private bool warned;
        private readonly HashSet<string> subtypeWarnings = new HashSet<string>();
        private readonly HashSet<string> nativeWarnings = new HashSet<string>();
        internal static bool IsStarterLine(string line) => Lines.Contains(line);
        private static string Normalize(string value) => new string((value ?? "").Where(Char.IsLetterOrDigit).Select(Char.ToLowerInvariant).ToArray());
        private static string Key(string line, int form) => "TrainersPocketMon" + line + "Form" + form;
        private static string Registered(string kind, string shortId) => MyPluginInfo.PLUGIN_GUID + "-" + kind + "-" + shortId;
        private static void Info(string message) => global::HexTrolls.Plugin.Plugin.Logger.LogInfo("[TrainersAlliedStarters] " + message);
        private static void Warn(string message) => global::HexTrolls.Plugin.Plugin.Logger.LogWarning("[TrainersAlliedStarters] " + message);
        private static bool IsNativeMatch(CardData data, int index)
        {
            if (data == null || data.GetCardType() != CardType.Monster || data.IsUnitAbility()) return false;
            string asset = data.name ?? "";
            if (asset.StartsWith(MyPluginInfo.PLUGIN_GUID + "-", StringComparison.OrdinalIgnoreCase)) return false;
            return Normalize(data.GetName()) == Normalize(NativeNames[index]) || NativeAliases[index].Contains(Normalize(asset));
        }
        private void PreserveNativeSubtypes(CardData original, CardData replacement)
        {
            // Trainworks' CharacterDataFinalizer stores resolved subtype keys in
            // CharacterData.subtypeKeys. Add the original keys without replacing PocketMon.
            if (original == null || replacement == null) return;
            var source = original.GetSpawnCharacterData();
            var target = replacement.GetSpawnCharacterData();
            if (source == null || target == null) return;
            try
            {
                var field = AccessTools.Field(typeof(CharacterData), "subtypeKeys");
                var native = field?.GetValue(source) as IEnumerable<string>;
                var dest = field?.GetValue(target) as IList<string>;
                if (native == null || dest == null || dest.IsReadOnly)
                {
                    if (subtypeWarnings.Add(target.name)) Warn("Native subtype copy unavailable for " + target.name + "; PocketMon subtype retained.");
                    return;
                }
                foreach (string key in native.ToArray())
                    if (!String.IsNullOrEmpty(key) && !dest.Contains(key)) dest.Add(key);
            }
            catch (Exception ex) { if (subtypeWarnings.Add(target.name)) Warn("Subtype copy: " + ex.Message); }
        }
        private static CardState BuildReplacement(CardState old, CardData data, CardUpgradeData marker, SaveManager save)
        {
            var replacement = new CardState(data, save, false, false);
            replacement.RefetchAssets(data);
            var mods = replacement.GetCardStateModifiers();
            var list = mods?.GetCardUpgrades() as IList<CardUpgradeState>;
            var previous = old.GetCardStateModifiers()?.GetCardUpgrades();
            if (list == null || list.IsReadOnly || previous == null) return null;
            var baseState = new CardUpgradeState(); baseState.Setup(marker, false, false);
            string baseId = baseState.GetCardUpgradeDataId();
            if (String.IsNullOrEmpty(baseId)) return null;
            // Preserve all prior permanent upgrades, including roster assignment,
            // shop upgrades, level bonuses inherited from F1, and stored EXP.
            // The new definition may already have a Level 1 marker.
            var expected = previous.Where(u => u != null).ToList();
            foreach (var upgrade in expected)
                if (upgrade.GetCardUpgradeDataId() != baseId) mods.AddUpgrade(upgrade);
            if (!list.Any(u => u != null && u.GetCardUpgradeDataId() == baseId)) mods.AddUpgrade(baseState);
            if (list.Count(u => u != null && u.GetCardUpgradeDataId() == baseId) != 1) return null;
            foreach (var group in expected.Where(u => u.GetCardUpgradeDataId() != baseId).GroupBy(u => u.GetCardUpgradeDataId()))
                if (list.Count(u => u != null && u.GetCardUpgradeDataId() == group.Key) != group.Count()) return null;
            if (!CardEffectTrainersGainExp.TryReadSavedLevel(replacement, out int after) ||
                !CardEffectTrainersGainExp.TryReadSavedLevel(old, out int before) || after != before) return null;
            replacement.UpdateCardBodyText();
            return replacement;
        }
        private void Update()
        {
            if (Time.unscaledTime < next) return;
            next = Time.unscaledTime + .5f;
            try
            {
                var game = AllGameManagers.Instance;
                var save = game?.GetSaveManager();
                if (save == null || save.PreviewMode || game.GetCombatManager()?.GetIsRunningCombat() == true) return;
                var deck = save.GetDeckState();
                if (deck == null || deck.Count == 0) return;
                var c = Railend.GetContainer();
                if (c == null) return;
                var cards = c.GetInstance<IRegister<CardData>>();
                var upgrades = c.GetInstance<IRegister<CardUpgradeData>>();
                if (cards == null || upgrades == null || !upgrades.TryGetValue(Registered("Upgrade", "TrainersLevelBaseMarker"), out var marker) || marker == null) return;
                bool owns = TrainersRosterProtocol.OwnsArtifact(save, out bool inspected) && inspected;
                var allData = save.GetAllGameData()?.GetAllCardData();
                if (allData == null) return;
                for (int j = 0; j < Lines.Length; ++j)
                {
                    var line = Lines[j];
                    if (!cards.TryGetValue(Registered("Card", Key(line, 1) + "Card"), out var first) || first == null ||
                        !cards.TryGetValue(Registered("Card", Key(line, 2) + "Card"), out var second) || second == null) continue;
                    // Match the actual native CardData ID, not a substring of a modded card name.
                    var nativeMatches = allData.Where(d => IsNativeMatch(d, j)).ToList();
                    var nativeIds = new HashSet<string>(nativeMatches.Select(d => d.GetID()), StringComparer.Ordinal);
                    if (owns && nativeMatches.Count == 0 && nativeWarnings.Add(line))
                        Warn("No native CardData match for " + NativeNames[j] + "; verify internal asset name for this game version/language.");
                    if (nativeMatches.Count == 1)
                    {
                        PreserveNativeSubtypes(nativeMatches[0], first);
                        PreserveNativeSubtypes(nativeMatches[0], second);
                    }
                    for (int i = 0; i < deck.Count; ++i)
                    {
                        var old = deck[i];
                        if (old == null || old.IsChampionCard()) continue;
                        if (owns && nativeIds.Contains(old.GetCardDataID()))
                        {
                            var original = nativeMatches.FirstOrDefault(d => d.GetID() == old.GetCardDataID());
                            PreserveNativeSubtypes(original, first);
                            PreserveNativeSubtypes(original, second);
                            var replacement = BuildReplacement(old, first, marker, save);
                            if (replacement == null) continue;
                            deck[i] = replacement;
                            Info("Replaced " + old.GetAssetName() + " with " + first.GetName() + ".");
                            old = replacement;
                        }
                        // Sacrificial and Burnout units may not survive Celebrate.
                        // Resolve these four routes outside combat as well, including
                        // EXP from Trainer Centers. The ordinary Celebrate route remains.
                        if (old.GetCardDataID() == first.GetID() &&
                            CardEffectTrainersGainExp.TryReadSavedLevel(old, out int level) && level >= 32)
                        {
                            var evolved = BuildReplacement(old, second, marker, save);
                            if (evolved == null) continue;
                            deck[i] = evolved;
                            Info(first.GetName() + " -> " + second.GetName() + " at Level " + level + " outside combat.");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                if (!warned) { warned = true; Warn("Starter replacement/evolution not ready: " + ex); }
            }
        }
    }
}
