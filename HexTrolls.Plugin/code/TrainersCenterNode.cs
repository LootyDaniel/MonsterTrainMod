using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using ShinyShoe;
using TrainworksReloaded.Core;
using TrainworksReloaded.Core.Interfaces;
using UnityEngine;
using UnityEngine.UI;

namespace HexTrolls.Plugin.code
{
    // A view-level substitution: the original map selection, branch, and Location
    // are untouched. A separate node per original Banner preserves node identity
    // for the native shared-node extraction step.
    public sealed class TrainersCenterNode : MapNodeData
    {
        public sealed class Factory : IFactory<MapNodeData>
        {
            public string FactoryKey => "trainers_center";
            public MapNodeData GetValue() => ScriptableObject.CreateInstance<TrainersCenterNode>();
        }

        public sealed class TradingFactory : IFactory<MapNodeData>
        {
            public string FactoryKey => "trainers_trading_center";
            public MapNodeData GetValue()
            {
                var node = ScriptableObject.CreateInstance<TrainersCenterNode>();
                node.trading = true;
                return node;
            }
        }
        internal static TrainersCenterNode Template;
        internal static TrainersCenterNode TradingTemplate;
        private bool trading;
        private static readonly Dictionary<MapNodeData, TrainersCenterNode> tradingCopies = new();
        private static Sprite[] tradingSprites;
        private static bool tradingIconConfigured;
        private MapNodeData originalBanner;
        private static readonly Dictionary<MapNodeData, TrainersCenterNode> copies = new();
        private static readonly HashSet<string> warnings = new();
        private static bool awarding;
        private static Sprite[] centerSprites;
        private static bool iconConfigured;

        // The native banner material uses layered textures/masks, not ordinary
        // RGBA sprites. Render the Center's padded artwork with the standard UI
        // material so the white silhouette/mask cannot fill the entire node.
        internal static void SetCenterSprites(Sprite enabled, Sprite disabled, Sprite frozen, Sprite visited)
        {
            centerSprites = new[] { enabled, disabled, frozen, visited };
            EnsureMapIcon();
        }
        internal static void SetTradingSprites(Sprite enabled, Sprite disabled, Sprite frozen, Sprite visited)
        {
            tradingSprites = new[] { enabled, disabled, frozen, visited };
            EnsureMapIcon(true);
        }

        private static void EnsureMapIcon(bool trade = false)
        {
            var template = trade ? TradingTemplate : Template;
            var sprites = trade ? tradingSprites : centerSprites;
            if ((trade ? tradingIconConfigured : iconConfigured) || template == null || sprites == null || sprites.Length != 4) return;
            for (int i = 0; i < sprites.Length; i++)
                if (sprites[i] == null) return;
            try
            {
                var prefab = template.GetMapIconPrefab();
                if (prefab == null) return;
                string[] paths = { "Art root/IconSprite_Enabled", "Art root/IconSprite_Disabled",
                    "Art root/IconSprite_Frozen", "Art root/IconSprite_Visited_Disabled" };
                // Avoid LINQ extension overload resolution here: the game exposes
                // extension methods referencing optional Steamworks types.
                var images = new UnityEngine.UI.Image[paths.Length];
                for (int i = 0; i < paths.Length; i++)
                {
                    Transform layer = prefab.transform.Find(paths[i]);
                    if (layer != null)
                        images[i] = layer.GetComponent<UnityEngine.UI.Image>();
                    if (images[i] == null)
                    {
                        WarnOnce("Center prefab art layers not found; using padded sprite fallback.");
                        return;
                    }
                }
                for (int i = 0; i < images.Length; i++)
                {
                    var image = images[i];
                    image.material = null;
                    image.sprite = sprites[i];
                    image.overrideSprite = null;
                    image.type = Image.Type.Simple;
                    image.preserveAspect = true;
                    image.color = Color.white;
                }
                if (trade) tradingIconConfigured = true; else iconConfigured = true;
                Plugin.Logger.LogInfo("[TrainerCenter] Compact RGBA map icon configured.");
            }
            catch (Exception ex) { WarnOnce("Center icon configuration failed: " + ex); }
        }

        internal static bool IsTrainerSlot(MapNodeData data) => data != null && !(data is TrainersCenterNode) &&
            (data.name ?? "").IndexOf("RewardNodeUnitPackTrainers", StringComparison.OrdinalIgnoreCase) >= 0;
        private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        internal static void WarnOnce(string message)
        {
            if (warnings.Add(message)) Plugin.Logger.LogWarning("[TrainerCenter] " + message);
        }

        internal static bool OwnsProtocol(SaveManager save) => save != null &&
            !save.PreviewMode && TrainersRosterProtocol.OwnsArtifact(save, out _);

        internal static TrainersCenterNode ForBanner(MapNodeData original, bool trade)
        {
            trade = trade && TradingTemplate != null;
            var template = trade ? TradingTemplate : Template;
            var cache = trade ? tradingCopies : copies;
            if (template == null || original == null) return null;
            EnsureMapIcon(trade);
            if (!cache.TryGetValue(original, out var node) || node == null)
            {
                node = UnityEngine.Object.Instantiate(template);
                node.trading = trade;
                node.name = template.name + "_" + original.name;
                node.originalBanner = original;
                cache[original] = node;
            }
            return node;
        }

        internal static bool IsBanner(MapNodeData data)
        {
            if (data == null || data is TrainersCenterNode) return false;
            if (IsTrainerSlot(data)) return true;
            // Prefer the actual native flag rather than titles (which can be localized).
            if (TryMember(data, new[] { "GetIsBannerNode", "IsBannerNode", "isBannerNode", "_isBannerNode", "GetIsBanner", "IsBanner" }, out var flag) && flag is bool value)
                return value;
            // Fallback for vanilla and registered banner asset names only.
            return (data.name ?? "").IndexOf("RewardNodeUnitPack", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static bool TryMember(object obj, string[] names, out object value)
        {
            value = null;
            if (obj == null) return false;
            for (Type t = obj.GetType(); t != null; t = t.BaseType)
            foreach (string name in names)
            {
                try
                {
                    var p = t.GetProperty(name, Flags | BindingFlags.DeclaredOnly);
                    if (p != null && p.GetIndexParameters().Length == 0) { value = p.GetValue(obj); return true; }
                    var f = t.GetField(name, Flags | BindingFlags.DeclaredOnly);
                    if (f != null) { value = f.GetValue(obj); return true; }
                    var m = t.GetMethod(name, Flags | BindingFlags.DeclaredOnly, null, Type.EmptyTypes, null);
                    if (m != null) { value = m.Invoke(obj, null); return true; }
                }
                catch { }
            }
            return false;
        }

        private static bool TryInt(object obj, string[] names, out int n)
        {
            n = 0;
            if (!TryMember(obj, names, out var raw) || raw == null) return false;
            if (!(raw is int) && !raw.GetType().IsEnum) return false;
            n = Convert.ToInt32(raw);
            return true;
        }

        // Native Location consists of distance, branch, and node index. Use
        // stable coordinates, not a process-specific hash or display title.
        internal static string VisitKey(RewardState.Location location)
        {
            if (ReferenceEquals(location, null) || location.Distance < 0 || location.Distance >= 16) return null;
            bool haveBranch = TryInt(location, new[] { "Branch", "GetBranch", "BranchIndex", "GetBranchIndex", "BranchSelection", "branch", "_branch", "branchIndex", "_branchIndex", "branchSelection" }, out int branch);
            bool haveIndex = TryInt(location, new[] { "Index", "GetIndex", "NodeIndex", "GetNodeIndex", "LocationIndex", "RewardIndex", "IndexInBranch", "NodeIndexOnBranch", "Position", "index", "_index", "nodeIndex", "_nodeIndex", "locationIndex", "_locationIndex", "rewardIndex", "_rewardIndex", "position", "_position" }, out int index);
            if (!haveBranch || !haveIndex)
            {
                // Some game versions expose only equality and the constructor.
                for (int b = -1; b <= 1; b++)
                for (int i = 0; i < 8; i++)
                    if (location.Equals(new RewardState.Location(location.Distance, b, i)))
                        return $"TrainersCenterVisit_{location.Distance:D2}_{b + 1}_{i}";
                WarnOnce("Cannot resolve Location branch/index; leaving that Banner untouched.");
                return null;
            }
            if (branch < -1 || branch > 1 || index < 0 || index >= 8)
            {
                WarnOnce("Unsupported map location; leaving that Banner untouched.");
                return null;
            }
            return $"TrainersCenterVisit_{location.Distance:D2}_{branch + 1}_{index}";
        }

        internal static CardState Anchor(SaveManager save) => save?.GetDeckState()?.FirstOrDefault(c => c != null && c.IsChampionCard());
        internal static bool HasVisitStorage(RewardState.Location location, SaveManager save)
        {
            string key = VisitKey(location);
            var anchor = Anchor(save);
            return key != null && anchor?.GetCardStateModifiers()?.GetCardUpgrades() is IList<CardUpgradeState> &&
                QuantityRuntime.Marker(key) != null;
        }

        private static bool Claimed(RewardState.Location location, SaveManager save)
        {
            string key = VisitKey(location);
            var anchor = Anchor(save);
            return key != null && anchor != null && QuantityRuntime.Count(anchor, key) > 0;
        }

        public override bool HasBeenVisited(RewardState.Location location, SaveManager saveManager) =>
            Claimed(location, saveManager) || (originalBanner != null && originalBanner.HasBeenVisited(location, saveManager));

        public override bool CanBeTriggered(RewardState.Location location, SaveManager saveManager) =>
            !awarding && OwnsProtocol(saveManager) && HasVisitStorage(location, saveManager) &&
            !HasBeenVisited(location, saveManager) && originalBanner != null &&
            originalBanner.CanBeTriggered(location, saveManager);

        public override void TriggerNode(RewardState.Location location, SaveManager saveManager, ScreenManager screenManager, Action callback = null)
        {
            if (!CanBeTriggered(location, saveManager)) { callback?.Invoke(); return; }
            awarding = true;
            if (trading)
            {
                try
                {
                    if (TrainersTradingCenter.Open(location, saveManager, committed =>
                    {
                        try { if (committed) base.TriggerNode(location, saveManager, screenManager, null); }
                        catch (Exception ex) { Plugin.Logger.LogError("[TradingCenter] Native completion: " + ex); }
                        finally { awarding = false; callback?.Invoke(); }
                    })) return;
                }
                catch (Exception ex) { Plugin.Logger.LogError("[TradingCenter] Open failed: " + ex); }
                awarding = false;
                callback?.Invoke();
                return;
            }
            try
            {
                int ring = location.Distance + 1; // Game map distance is zero-based.
                int amount = checked(50 * ring);
                var anchor = Anchor(saveManager);
                string key = VisitKey(location);
                var marker = QuantityRuntime.Marker(key);
                if (!CardEffectTrainersGainExp.TryAwardDeckExp(saveManager, amount, anchor, marker, out int count))
                {
                    WarnOnce("Deck EXP transaction failed; Trainer Center remains unclaimed.");
                    return;
                }
                // Native base notification only; never invoke the Banner's draft.
                base.TriggerNode(location, saveManager, screenManager, null);
                Plugin.Logger.LogInfo($"[TrainerCenter] Ring {ring}: {amount} EXP awarded to each of {count} unit cards.");
            }
            catch (Exception ex) { Plugin.Logger.LogError("[TrainerCenter] Visit failed: " + ex); }
            finally { awarding = false; callback?.Invoke(); }
        }
    }

    [HarmonyPatch(typeof(MapSection), "GetMapNodeDataForBranch")]
    internal static class TrainersCenterBannerSwap
    {
        private static void Postfix(int mapDistance, MapScreen.BranchSelection branchSelection, SaveManager saveManager, List<MapSection.NodeDataAtLocation> __result)
        {
            try
            {
                if (__result == null) return;
                bool owns = TrainersCenterNode.OwnsProtocol(saveManager);
                for (int i = __result.Count - 1; i >= 0; i--)
                {
                    var entry = __result[i];
                    bool ownSlot = TrainersCenterNode.IsTrainerSlot(entry.data);
                    if (!owns || TrainersCenterNode.Template == null ||
                        !TrainersCenterNode.IsBanner(entry.data) || !TrainersCenterNode.HasVisitStorage(entry.location, saveManager))
                    {
                        // The Trainers banner exists only to let native generation
                        // reserve the route slot. Never expose its placeholder draft.
                        if (ownSlot) __result.RemoveAt(i);
                        continue;
                    }
                    var replacement = TrainersCenterNode.ForBanner(entry.data, TrainersTradingCenter.IsTradingSlot(entry.location, saveManager, entry.data));
                    if (replacement == null)
                    {
                        if (ownSlot) __result.RemoveAt(i);
                        continue;
                    }
                    __result[i] = new MapSection.NodeDataAtLocation { data = replacement, location = entry.location };
                }
            }
            catch (Exception ex) { TrainersCenterNode.WarnOnce("Banner substitution failed: " + ex); }
        }
    }
}
