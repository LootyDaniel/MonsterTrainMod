// Trainers PocketMon card-description icons (presentation only).
// The native card/status description and tooltip data remain unchanged.
// Visible order: Element Type, Element Damage, Level, EXP, Evolve, other text.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using HarmonyLib;
using TMPro;
using TrainworksReloaded.Base;
using TrainworksReloaded.Core;
using TrainworksReloaded.Core.Interfaces;
using UnityEngine;
using UnityEngine.TextCore;

namespace HexTrolls.Plugin.code
{
    [HarmonyPatch]
    internal static class TrainersElementCardIconDisplay
    {
        private const string AtlasFile = "TrainersElementInlineAtlas.png";
        private const int SpriteSize = 64;
        private const int Columns = 4;
        private const int Rows = 5;
        private const int SpriteCount = 19;
        private static readonly string[] Elements =
        {
            "Normal", "Fire", "Ice", "Electric", "Water", "Plant", "Shadow", "Light"
        };
        private const string ElementChoices = "(?:Normal|Fire|Ice|Electric|Water|Plant|Shadow|Light)";
        private static readonly Regex TypeKeyword = new Regex(
            @"(?:<b>)?(?<element>" + ElementChoices + @")\s+Type(?:</b>)?(?:\s*\.)*\s*",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex DamageKeyword = new Regex(
            @"(?:<b>)?(?<element>" + ElementChoices + @")\s+Damage(?:</b>)?(?:\s*\.)*\s*",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex LevelKeyword = new Regex(
            @"(?<![\w])(?:<b>)?Level(?:</b>)?\s*:?\s*(?<value>[0-9]+)(?:\s*\.)*\s*",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex ExpKeyword = new Regex(
            @"(?<![\w])(?:<b>)?EXP(?:</b>)?\s*:?\s*(?<value>[0-9]+)(?:\s*\.)*\s*",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex EvolveKeyword = new Regex(
            @"(?<![\w])(?:<b>)?Evolve(?:</b>)?\s*:?\s*(?<value>[0-9]+)(?:\s*\.)*\s*",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static TMP_SpriteAsset? inlineAsset;
        private static bool loggedAtlasFailure;
        private static bool atlasInitializationFailed;
        private static bool loggedFirstConversion;
        private static bool loggedFailure;
        private static Dictionary<string, int>? expUpgradeIds;
        private static readonly MethodInfo? CardStateAccessor =
            AccessTools.Method(typeof(CardUI), "GetCardState");

        // The first implementation patched ApplyStateToUI only. Monster Train 2
        // can fill its description *after* that call during UpdateCardLayout,
        // overwriting the visual replacement. These two hooks attach an
        // unobtrusive view helper; its LateUpdate checks the final visible text.
        // This affects card UI only and never the underlying card description.
        private static IEnumerable<MethodBase> TargetMethods()
        {
            return typeof(CardUI).GetMethods(BindingFlags.Instance |
                BindingFlags.Public | BindingFlags.NonPublic)
                .Where(method => !method.IsAbstract && !method.IsGenericMethod &&
                    (method.Name == "ApplyStateToUI" || method.Name == "UpdateCardLayout"))
                .Cast<MethodBase>();
        }

        private static void Postfix(CardUI __instance)
        {
            if (__instance == null) return;
            try
            {
                var refresh = __instance.GetComponent<TrainersElementCardIconRefresh>();
                if (refresh == null)
                    refresh = __instance.gameObject.AddComponent<TrainersElementCardIconRefresh>();
                refresh.Bind(__instance);
                // Also try immediately; LateUpdate catches text assigned later.
                refresh.Refresh();
            }
            catch (Exception ex)
            {
                WarnOnce("Failed to attach card-description icon view: " + ex);
            }
        }

        // Called from a top-level MonoBehaviour because Unity does not reliably
        // attach nested MonoBehaviour types from compiled plugin assemblies.
        internal static void RefreshCard(CardUI? card,
            ref TMP_Text? lastLabel, ref string? lastRenderedText)
        {
            if (card == null || !card.gameObject.activeInHierarchy) return;
            try
            {
                var state = CardStateAccessor?.Invoke(card, null) as CardState;
                if (state == null) return;
                foreach (var label in card.GetComponentsInChildren<TMP_Text>(true))
                {
                    if (label == null || !label.gameObject.activeInHierarchy) continue;
                    string source = label.text;
                    if (string.IsNullOrWhiteSpace(source)) continue;
                    // The same card can re-render many times while hovered.
                    if (ReferenceEquals(label, lastLabel) &&
                        string.Equals(source, lastRenderedText, StringComparison.Ordinal))
                        continue;
                    if (source.IndexOf("<sprite name=\"TrainersType", StringComparison.Ordinal) >= 0)
                    {
                        string cleaned = CleanDescriptionPunctuation(source, true);
                        if (cleaned != source)
                        {
                            label.text = cleaned;
                            lastLabel = label;
                            lastRenderedText = cleaned;
                            label.SetVerticesDirty();
                            label.SetLayoutDirty();
                        }
                        continue;
                    }
                    var typeMatch = TypeKeyword.Match(source);
                    var damageMatch = DamageKeyword.Match(source);
                    if (!typeMatch.Success || !damageMatch.Success) continue;
                    if (!IsPocketMon(state)) continue;
                    if (!EnsureAsset()) return;

                    string display = BuildDescription(source, state, typeMatch, damageMatch);
                    if (string.IsNullOrEmpty(display) || display == source) return;
                    var originalAsset = label.spriteAsset ?? TMP_Settings.defaultSpriteAsset;
                    if (originalAsset != null && originalAsset != inlineAsset &&
                        !inlineAsset!.fallbackSpriteAssets.Contains(originalAsset))
                        inlineAsset.fallbackSpriteAssets.Add(originalAsset);
                    label.spriteAsset = inlineAsset;
                    lastRenderedText = display;
                    lastLabel = label;
                    label.text = display;
                    label.SetVerticesDirty();
                    label.SetLayoutDirty();
                    if (!loggedFirstConversion)
                    {
                        loggedFirstConversion = true;
                        HexTrolls.Plugin.Plugin.Logger.LogInfo(
                            "[TrainersElementCardIcons] Converted visible PocketMon card description to icons.");
                    }
                    return;
                }
            }
            catch (Exception ex)
            {
                WarnOnce("Card-description icon rendering failed; native text retained: " + ex);
            }
        }

        private static bool IsPocketMon(CardState state)
        {
            var creature = state.GetSpawnCharacterData();
            if (creature == null) return false;
            var subtypes = creature.GetSubtypes();
            if (subtypes == null) return false;
            return subtypes.Any(subtype => subtype != null &&
                ((!string.IsNullOrEmpty(subtype.Key) &&
                  (subtype.Key.Equals("TrainersPocketMon", StringComparison.OrdinalIgnoreCase) ||
                   subtype.Key.EndsWith("-Subtype-TrainersPocketMon", StringComparison.OrdinalIgnoreCase))) ||
                 string.Equals(subtype.LocalizedName, "PocketMon", StringComparison.OrdinalIgnoreCase)));
        }

        private static string BuildDescription(string source, CardState state,
            Match typeMatch, Match damageMatch)
        {
            string type = Canonical(typeMatch.Groups["element"].Value);
            string damage = Canonical(damageMatch.Groups["element"].Value);
            if (string.IsNullOrEmpty(type) || string.IsNullOrEmpty(damage)) return source;
            var levelMatch = LevelKeyword.Match(source);
            var expMatch = ExpKeyword.Match(source);
            var evolveMatch = EvolveKeyword.Match(source);

            string remaining = TypeKeyword.Replace(source, "", 1);
            remaining = DamageKeyword.Replace(remaining, "", 1);
            if (levelMatch.Success) remaining = LevelKeyword.Replace(remaining, "", 1);
            if (expMatch.Success) remaining = ExpKeyword.Replace(remaining, "", 1);
            if (evolveMatch.Success) remaining = EvolveKeyword.Replace(remaining, "", 1);
            remaining = CleanDescriptionPunctuation(remaining, false);

            string level = levelMatch.Success
                ? levelMatch.Groups["value"].Value : "1";
            // Unlike the tooltip text, the card-description generator can omit
            // zero-stack EXP altogether. Read the *permanent card upgrades*
            // for the correct value, rather than assuming zero after earning EXP.
            long savedExp;
            string exp = TryGetStoredExp(state, out savedExp)
                ? savedExp.ToString()
                : expMatch.Success ? expMatch.Groups["value"].Value : "0";
            string evolve = evolveMatch.Success
                ? " <nobr><sprite name=\"TrainersEvolve\"> " +
                    evolveMatch.Groups["value"].Value + "</nobr>"
                : string.Empty;

            string header = "<nobr><sprite name=\"TrainersType" + type + "\"> " +
                "<sprite name=\"TrainersDamage" + damage + "\"></nobr>" +
                " <nobr><sprite name=\"TrainersLevel\"> " + level + "</nobr>" +
                " <nobr><sprite name=\"TrainersEXP\"> " + exp + "</nobr>" +
                evolve;
            return JoinProgressionHeader(header, remaining);
        }

        // TMP descriptions can contain actual newlines, escaped newlines, and
        // rich-text break tags. Formatting tags before those breaks must not
        // prevent trimming, and must remain intact for the native tooltips.
        private static readonly Regex HeaderBoundaryToken = new Regex(
            @"\G(?:(?:[\s\u200B\uFEFF]+|<br\s*/?>|\\[rn])|(?<format></?(?:b|i|u|s|color|alpha|size|font|font-weight|mark|link|style|nobr|align|voffset|cspace|mspace|sub|sup|material|gradient|indent|line-indent|line-height|margin|margin-left|margin-right|width|rotate|lowercase|uppercase|smallcaps)(?=[\s=>/])[^>]*>))",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static string JoinProgressionHeader(string header, string body)
        {
            // Normalize only the header/body boundary, not the native layout
            // of later ability/trigger lines. Keep exactly one visible break.
            int position = 0;
            var formatting = new System.Text.StringBuilder();
            while (position < body.Length)
            {
                var token = HeaderBoundaryToken.Match(body, position);
                if (!token.Success || token.Index != position || token.Length == 0) break;
                if (token.Groups["format"].Success)
                    formatting.Append(token.Value);
                position += token.Length;
            }
            // Nothing visible follows the header: do not add a trailing line.
            if (position == body.Length) return header;
            return header + "\n" + formatting.ToString() + body.Substring(position);
        }

        // Treat rich-text tags as zero-width when examining punctuation.
        private static string CleanDescriptionPunctuation(string value, bool hasIconHeader)
        {
            var output = new System.Text.StringBuilder(value.Length);
            bool atStart = true;
            bool afterPeriod = false;
            int headerEnd = -1;
            string iconHeader = string.Empty;
            if (hasIconHeader)
            {
                var header = Regex.Match(value, @"^<nobr><sprite name=""TrainersType[^""]+"">.*?</nobr>\s*<nobr><sprite name=""TrainersLevel"">.*?</nobr>\s*<nobr><sprite name=""TrainersEXP"">.*?</nobr>(?:\s*<nobr><sprite name=""TrainersEvolve"">.*?</nobr>)?");
                if (header.Success) { headerEnd = header.Length; iconHeader = header.Value; }
                else return value;
            }
            for (int i = Math.Max(0, headerEnd); i < value.Length; i++)
            {
                char c = value[i];
                if (c == '<')
                {
                    int end = value.IndexOf('>', i);
                    if (end >= 0)
                    {
                        string tag = value.Substring(i, end - i + 1);
                        if (Regex.IsMatch(tag, @"^<br\s*/?>$", RegexOptions.IgnoreCase))
                            atStart = true;
                        output.Append(tag); i = end; continue;
                    }
                }
                if (c == '.' || c == ';')
                {
                    if (atStart || (c == '.' && afterPeriod)) continue;
                    output.Append(c); afterPeriod = c == '.'; continue;
                }
                if (c == '\n' || c == '\r') { atStart = true; output.Append(c); continue; }
                if (char.IsWhiteSpace(c)) { output.Append(c); continue; }
                atStart = false; afterPeriod = false; output.Append(c);
            }
            string cleanedBody = output.ToString();
            if (!hasIconHeader) return cleanedBody;
            // Also normalize text that was already iconized or re-used by CardUI.
            // Avoid blank lines when a unit has no additional description.
            return JoinProgressionHeader(iconHeader, cleanedBody);
        }

        private static string Canonical(string raw)
        {
            foreach (var candidate in Elements)
                if (candidate.Equals(raw, StringComparison.OrdinalIgnoreCase))
                    return candidate;
            return string.Empty;
        }

        private static bool TryGetStoredExp(CardState state, out long value)
        {
            value = 0;
            try
            {
                if (expUpgradeIds == null)
                {
                    var registry = Railend.GetContainer().GetInstance<IRegister<CardUpgradeData>>();
                    if (registry == null) return false;
                    var map = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                    for (int bit = 0; bit < 20; ++bit)
                    {
                        string key = MyPluginInfo.PLUGIN_GUID + "-Upgrade-TrainersEXPBit" + bit.ToString("D2");
                        CardUpgradeData template;
                        if (!registry.TryGetValue(key, out template) || template == null) return false;
                        var probe = new CardUpgradeState();
                        probe.Setup(template, false, false);
                        string id = probe.GetCardUpgradeDataId();
                        if (string.IsNullOrEmpty(id)) return false;
                        map[id] = bit;
                    }
                    expUpgradeIds = map;
                }
                var mods = state.GetCardStateModifiers();
                var upgrades = mods?.GetCardUpgrades();
                if (upgrades == null) return false;
                foreach (var upgrade in upgrades)
                {
                    if (upgrade == null) continue;
                    int bit;
                    if (expUpgradeIds.TryGetValue(upgrade.GetCardUpgradeDataId(), out bit))
                        value += 1L << bit;
                }
                return true;
            }
            catch { return false; }
        }

        private static bool EnsureAsset()
        {
            if (inlineAsset != null) return true;
            // A failed initialization must never be retried every frame:
            // Unity 2022 otherwise repeatedly runs TMP's legacy asset migration
            // and floods BepInEx with thousands of "Upgrading sprite asset" lines.
            if (atlasInitializationFailed) return false;
            try
            {
                string modFolder = Path.GetDirectoryName(typeof(HexTrolls.Plugin.Plugin).Assembly.Location)
                    ?? string.Empty;
                string path = Path.Combine(modFolder, "textures", "icons", AtlasFile);
                if (!File.Exists(path))
                {
                    WarnAtlasOnce("Missing inline icon atlas: " + path);
                    return false;
                }
                var texture = new Texture2D(Columns * SpriteSize, Rows * SpriteSize,
                    TextureFormat.RGBA32, false)
                {
                    name = "TrainersElementInlineAtlasTexture",
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp
                };
                if (!ImageConversion.LoadImage(texture, File.ReadAllBytes(path), false))
                {
                    WarnAtlasOnce("Failed to decode inline atlas: " + path);
                    return false;
                }
                Shader shader = Shader.Find("TextMeshPro/Sprite");
                if (shader == null && TMP_Settings.defaultSpriteAsset != null)
                    shader = TMP_Settings.defaultSpriteAsset.material.shader;
                if (shader == null)
                {
                    WarnAtlasOnce("TextMeshPro sprite shader unavailable.");
                    return false;
                }
                var asset = ScriptableObject.CreateInstance<TMP_SpriteAsset>();
                asset.name = "TrainersElementInlineAtlas";
                asset.hashCode = TMP_TextUtilities.GetSimpleHashCode(asset.name);
                // TMP_SpriteAsset.version and both table setters are internal.
                // Set the version through reflection BEFORE touching the tables:
                // an unversioned asset triggers a legacy UpgradeSpriteAsset()
                // migration that can fail or erase the sprite entries.
                SetAtlasVersion(asset);
                var glyphTable = asset.spriteGlyphTable;
                var characterTable = asset.spriteCharacterTable;
                if (glyphTable == null || characterTable == null)
                    throw new InvalidOperationException("TMP sprite tables were not initialized.");
                glyphTable.Clear();
                characterTable.Clear();
                asset.fallbackSpriteAssets = new List<TMP_SpriteAsset>();
                asset.spriteSheet = texture;
                asset.material = new Material(shader) { name = asset.name + " Material" };
                // Use the name, not ID_MainTex, which can be unset until TMP init.
                asset.material.SetTexture("_MainTex", texture);

                for (int i = 0; i < SpriteCount; ++i)
                {
                    int col = i % Columns, row = i / Columns;
                    string name = i < 8 ? "TrainersType" + Elements[i] :
                        i < 16 ? "TrainersDamage" + Elements[i - 8] :
                        i == 16 ? "TrainersLevel" :
                        i == 17 ? "TrainersEXP" : "TrainersEvolve";
                    var glyph = new TMP_SpriteGlyph((uint)i,
                        new GlyphMetrics(SpriteSize, SpriteSize, 0f, 56f, SpriteSize),
                        new GlyphRect(col * SpriteSize, (Rows - 1 - row) * SpriteSize,
                            SpriteSize, SpriteSize), 1f, 0);
                    var character = new TMP_SpriteCharacter((uint)(0xE100 + i), asset, glyph)
                    {
                        name = name
                    };
                    glyphTable.Add(glyph);
                    characterTable.Add(character);
                }
                asset.UpdateLookupTables();
                inlineAsset = asset;
                HexTrolls.Plugin.Plugin.Logger.LogInfo(
                    "[TrainersElementCardIcons] Loaded all 19 description icons.");
                return true;
            }
            catch (Exception ex)
            {
                WarnAtlasOnce("Unable to initialize inline icon atlas: " + ex);
                return false;
            }
        }

        private static void SetAtlasVersion(TMP_SpriteAsset asset)
        {
            // The public `version` getter has an internal setter in TMP 3.x,
            // so an assignment here produces CS0200/CS0272 in a plugin DLL.
            // Reflection uses the setter without requiring an editor assembly.
            var property = typeof(TMP_SpriteAsset).GetProperty("version",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            var setter = property?.GetSetMethod(true);
            if (setter != null)
            {
                setter.Invoke(asset, new object[] { "1.1.0" });
                return;
            }
            // Compatibility fallback for builds exposing only the field.
            var field = typeof(TMP_SpriteAsset).GetField("m_Version",
                BindingFlags.Instance | BindingFlags.NonPublic);
            if (field == null)
                throw new MissingFieldException("TMPro.TMP_SpriteAsset", "m_Version");
            field.SetValue(asset, "1.1.0");
        }

        private static void WarnAtlasOnce(string message)
        {
            atlasInitializationFailed = true;
            if (loggedAtlasFailure) return;
            loggedAtlasFailure = true;
            HexTrolls.Plugin.Plugin.Logger.LogWarning("[TrainersElementCardIcons] " + message);
        }

        private static void WarnOnce(string message)
        {
            if (loggedFailure) return;
            loggedFailure = true;
            HexTrolls.Plugin.Plugin.Logger.LogWarning("[TrainersElementCardIcons] " + message);
        }
    }

    // Per-card UI refresh. Never changes CardState or native tooltip data.
    // A top-level class is required for reliable Unity AddComponent behaviour.
    public sealed class TrainersElementCardIconRefresh : MonoBehaviour
    {
        private CardUI? card;
        private TMP_Text? lastLabel;
        private string? lastRenderedText;

        internal void Bind(CardUI target)
        {
            if (card == target) return;
            card = target;
            lastLabel = null;
            lastRenderedText = null;
        }

        private void LateUpdate() { Refresh(); }

        internal void Refresh()
        {
            TrainersElementCardIconDisplay.RefreshCard(card, ref lastLabel, ref lastRenderedText);
        }
    }
}
