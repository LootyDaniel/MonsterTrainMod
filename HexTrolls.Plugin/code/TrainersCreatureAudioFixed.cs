using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using BepInEx.Configuration;
using HarmonyLib;
using ShinyShoe;
using UnityEngine;
using TrainworksReloaded.Core.Extensions;
using TrainworksReloaded.Base.Extensions;

namespace HexTrolls.Plugin.code
{
    // Embedded V11 audio. No dependency on a separately deployed audio directory.
    internal static class TrainersCreatureAudioFixed
    {
        private const string Tag = "[TrainersAudioFix] ";
        private static AudioSource? source;
        private static ConfigEntry<float>? volume;
        private static ConfigEntry<bool>? diagnostics;
        private static bool installed;
        private static int errors, unmatched, observed, muted, missing;
        private static readonly Dictionary<string, AudioClip> Clips = new();
        private static readonly Dictionary<string, int> Names = new(StringComparer.OrdinalIgnoreCase)
        {
            { "001 Cuttlet", 1 },
            { "002 Cthulet", 2 },
            { "003 Cthulhuttle", 3 },
            { "004 Hyana", 4 },
            { "005 Gnall", 5 },
            { "006 Bloodworm", 6 },
            { "007 Fiendworm", 7 },
            { "008 Snapdino", 8 },
            { "009 Snapasaur", 9 },
            { "010 Snaphydra", 10 },
            { "011 Teslasaurus", 11 },
            { "012 Teslasaurus 2", 12 },
            { "013 Teslasaurus 3", 13 },
            { "014 Garhound", 14 },
            { "015 Gargound", 15 },
            { "016 Gargahound", 16 },
            { "017 Firewary", 17 },
            { "018 Frostout", 18 },
            { "019 Freeztout", 19 },
            { "020 Froztout", 20 },
            { "021 Shadebeak", 21 },
            { "022 Shadowbeak", 22 },
            { "023 Umbrabeak", 23 },
            { "024 Magmath", 24 },
            { "025 Magmythic", 25 },
            { "026 Frostrog", 26 },
            { "027 Tridentworm", 27 },
            { "028 Tridentcoon", 28 },
            { "029 Yangmoth", 29 },
            { "030 Leafshrew", 30 },
            { "031 Plantgolin", 31 },
            { "032 Traininshrimp", 32 },
            { "033 Challenshrimp", 33 },
            { "034 Champishrimp", 34 },
            { "035 Vipercoil", 35 },
            { "036 Jourmancoil", 36 },
            { "037 Vampant", 37 },
            { "038 Vampirant", 38 },
            { "039 Vamprincant", 39 },
            { "040 Parriot", 40 },
            { "041 Chameleon", 41 },
            { "042 Chameleon 2", 42 },
            { "043 Chameleon 3", 43 },
            { "044 Notyeti", 44 },
            { "045 Ryeti", 45 },
            { "046 Alyeti", 46 },
            { "047 Smelt Snail", 47 },
            { "048 Temper Snail", 48 },
            { "049 Forgewhelk", 49 },
            { "050 Dragon Whelp", 50 },
            { "051 Cindarus", 51 },
            { "052 Cryomight", 52 },
            { "053 Ryujin", 53 },
            { "054 Aquarion", 54 },
            { "055 DragonPlant", 55 },
            { "056 Fellfnir", 56 },
            { "057 Lumicia", 57 },
            { "058 Shield Wisp", 58 },
            { "059 Spear Wisp", 59 },
            { "060 Sentry Wisp", 60 },
            { "061 Gassy Whelp", 61 },
            { "062 Gas Dragon", 62 },
            { "063 Blade Spider", 63 },
            { "064 Reaper Spider", 64 },
            { "065 Favored Impling", 65 },
            { "066 Royal Imp", 66 },
            { "067 Wax", 67 },
            { "068 Waxor", 68 },
        };
        private static readonly Dictionary<string, int> CharacterAssets = new(StringComparer.OrdinalIgnoreCase)
        {
            { "TrainersPocketMonBladeSpiderForm1Character", 63 },
            { "TrainersPocketMonBladeSpiderForm2Character", 64 },
            { "TrainersPocketMonBloodWormForm1Character", 6 },
            { "TrainersPocketMonBloodWormForm1CharacterWildNoAbility", 6 },
            { "TrainersPocketMonBloodWormForm2Character", 7 },
            { "TrainersPocketMonBloodWormForm2CharacterWildNoAbility", 7 },
            { "TrainersPocketMonChameleonForm1Character", 41 },
            { "TrainersPocketMonChameleonForm1CharacterWildNoAbility", 41 },
            { "TrainersPocketMonChameleonForm2Character", 42 },
            { "TrainersPocketMonChameleonForm2CharacterWildNoAbility", 42 },
            { "TrainersPocketMonChameleonForm3Character", 43 },
            { "TrainersPocketMonChameleonForm3CharacterWildNoAbility", 43 },
            { "TrainersPocketMonChilloadForm1Character", 26 },
            { "TrainersPocketMonCuttlfishForm1Character", 1 },
            { "TrainersPocketMonCuttlfishForm2Character", 2 },
            { "TrainersPocketMonCuttlfishForm3Character", 3 },
            { "TrainersPocketMonDragonElectricForm1Character", 53 },
            { "TrainersPocketMonDragonElectricForm1CharacterWildNoAbility", 53 },
            { "TrainersPocketMonDragonFireForm1Character", 51 },
            { "TrainersPocketMonDragonFireForm1CharacterWildNoAbility", 51 },
            { "TrainersPocketMonDragonIceForm1Character", 52 },
            { "TrainersPocketMonDragonIceForm1CharacterWildNoAbility", 52 },
            { "TrainersPocketMonDragonLightForm1Character", 57 },
            { "TrainersPocketMonDragonLightForm1CharacterWildNoAbility", 57 },
            { "TrainersPocketMonDragonMothForm1Character", 27 },
            { "TrainersPocketMonDragonMothForm1CharacterWildNoAbility", 27 },
            { "TrainersPocketMonDragonMothForm2Character", 28 },
            { "TrainersPocketMonDragonMothForm2CharacterWildNoAbility", 28 },
            { "TrainersPocketMonDragonMothForm3Character", 29 },
            { "TrainersPocketMonDragonMothForm3CharacterWildNoAbility", 29 },
            { "TrainersPocketMonDragonPlantForm1Character", 55 },
            { "TrainersPocketMonDragonPlantForm1CharacterWildNoAbility", 55 },
            { "TrainersPocketMonDragonShadowForm1Character", 56 },
            { "TrainersPocketMonDragonShadowForm1CharacterWildNoAbility", 56 },
            { "TrainersPocketMonDragonWaterForm1Character", 54 },
            { "TrainersPocketMonDragonWaterForm1CharacterWildNoAbility", 54 },
            { "TrainersPocketMonDragonWhelpForm1Character", 50 },
            { "TrainersPocketMonDragonWhelpForm1CharacterWildNoAbility", 50 },
            { "TrainersPocketMonFavoredImplingForm1Character", 65 },
            { "TrainersPocketMonFavoredImplingForm2Character", 66 },
            { "TrainersPocketMonFirearyForm1Character", 17 },
            { "TrainersPocketMonForgeSnailForm1Character", 47 },
            { "TrainersPocketMonForgeSnailForm1CharacterWildNoAbility", 47 },
            { "TrainersPocketMonForgeSnailForm2Character", 48 },
            { "TrainersPocketMonForgeSnailForm2CharacterWildNoAbility", 48 },
            { "TrainersPocketMonForgeSnailForm3Character", 49 },
            { "TrainersPocketMonForgeSnailForm3CharacterWildNoAbility", 49 },
            { "TrainersPocketMonFrossetForm1Character", 18 },
            { "TrainersPocketMonFrossetForm2Character", 19 },
            { "TrainersPocketMonFrossetForm3Character", 20 },
            { "TrainersPocketMonGarhoundForm1Character", 14 },
            { "TrainersPocketMonGarhoundForm1CharacterWildNoAbility", 14 },
            { "TrainersPocketMonGarhoundForm2Character", 15 },
            { "TrainersPocketMonGarhoundForm2CharacterWildNoAbility", 15 },
            { "TrainersPocketMonGarhoundForm3Character", 16 },
            { "TrainersPocketMonGarhoundForm3CharacterWildNoAbility", 16 },
            { "TrainersPocketMonGassyWhelpForm1Character", 61 },
            { "TrainersPocketMonGassyWhelpForm2Character", 62 },
            { "TrainersPocketMonHyenaForm1Character", 4 },
            { "TrainersPocketMonHyenaForm2Character", 5 },
            { "TrainersPocketMonHyenaForm2CharacterWildNoAbility", 5 },
            { "TrainersPocketMonJourmancoilForm1Character", 35 },
            { "TrainersPocketMonJourmancoilForm1CharacterWildNoAbility", 35 },
            { "TrainersPocketMonJourmancoilForm2Character", 36 },
            { "TrainersPocketMonJourmancoilForm2CharacterWildNoAbility", 36 },
            { "TrainersPocketMonLeafshrewForm1Character", 30 },
            { "TrainersPocketMonLeafshrewForm1CharacterWildNoAbility", 30 },
            { "TrainersPocketMonLeafshrewForm2Character", 31 },
            { "TrainersPocketMonLeafshrewForm2CharacterWildNoAbility", 31 },
            { "TrainersPocketMonMagmothForm1Character", 24 },
            { "TrainersPocketMonMagmothForm2Character", 25 },
            { "TrainersPocketMonManshrimpForm1Character", 32 },
            { "TrainersPocketMonManshrimpForm2Character", 33 },
            { "TrainersPocketMonManshrimpForm3Character", 34 },
            { "TrainersPocketMonParriotForm1Character", 40 },
            { "TrainersPocketMonParriotForm1CharacterWildNoAbility", 40 },
            { "TrainersPocketMonSentryWispForm1Character", 60 },
            { "TrainersPocketMonShieldWispForm1Character", 58 },
            { "TrainersPocketMonSnapsaurusForm1Character", 8 },
            { "TrainersPocketMonSnapsaurusForm2Character", 9 },
            { "TrainersPocketMonSnapsaurusForm2CharacterWildNoAbility", 9 },
            { "TrainersPocketMonSnapsaurusForm3Character", 10 },
            { "TrainersPocketMonSnapsaurusForm3CharacterWildNoAbility", 10 },
            { "TrainersPocketMonSpearWispForm1Character", 59 },
            { "TrainersPocketMonTeslasaurusForm1Character", 11 },
            { "TrainersPocketMonTeslasaurusForm2Character", 12 },
            { "TrainersPocketMonTeslasaurusForm3Character", 13 },
            { "TrainersPocketMonUmbrabeakForm1Character", 21 },
            { "TrainersPocketMonUmbrabeakForm1CharacterWildNoAbility", 21 },
            { "TrainersPocketMonUmbrabeakForm2Character", 22 },
            { "TrainersPocketMonUmbrabeakForm2CharacterWildNoAbility", 22 },
            { "TrainersPocketMonUmbrabeakForm3Character", 23 },
            { "TrainersPocketMonUmbrabeakForm3CharacterWildNoAbility", 23 },
            { "TrainersPocketMonVampirantForm1Character", 37 },
            { "TrainersPocketMonVampirantForm1CharacterWildNoAbility", 37 },
            { "TrainersPocketMonVampirantForm2Character", 38 },
            { "TrainersPocketMonVampirantForm2CharacterWildNoAbility", 38 },
            { "TrainersPocketMonVampirantForm3Character", 39 },
            { "TrainersPocketMonVampirantForm3CharacterWildNoAbility", 39 },
            { "TrainersPocketMonWaxForm1Character", 67 },
            { "TrainersPocketMonWaxForm2Character", 68 },
            { "TrainersPocketMonYetiForm1Character", 44 },
            { "TrainersPocketMonYetiForm2Character", 45 },
            { "TrainersPocketMonYetiForm3Character", 46 },
        };
        private static readonly Dictionary<string, int> RuntimeIds = new(StringComparer.OrdinalIgnoreCase);
        private sealed class OwnerLink { internal CharacterState? Owner; }
        private sealed class LastCry { internal string Key = ""; internal float At = -100f; internal bool Native; }
        private static readonly ConditionalWeakTable<CharacterUI, OwnerLink> Owners = new();
        private static readonly ConditionalWeakTable<CharacterState, LastCry> Last = new();
        private static void Log(string message) => Plugin.Logger.LogInfo(Tag + message);
        private static void Error(string where, Exception ex)
        {
            if (errors++ < 15) Plugin.Logger.LogWarning(Tag + where + ": " + ex);
        }

        internal static void Install(Plugin plugin)
        {
            if (installed) return;
            installed = true;
            try
            {
                volume = plugin.Config.Bind("Trainers Audio", "CreatureCryVolume", 0.50f,
                    new ConfigDescription("Custom creature cry volume; 0 disables playback.", new AcceptableValueRange<float>(0f, 1f)));
                diagnostics = plugin.Config.Bind("Trainers Audio", "CreatureCryDiagnostics", true,
                    "Log initial animation events, resolved creature IDs and playback attempts.");
                source = plugin.gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 0f;
                source.volume = 1f;
                source.mute = false;
                source.priority = 32;
                var assembly = typeof(Plugin).Assembly;
                foreach (var resource in assembly.GetManifestResourceNames())
                {
                    const string prefix = "TrainersAudio/";
                    if (!resource.StartsWith(prefix, StringComparison.Ordinal) || !resource.EndsWith(".wav", StringComparison.OrdinalIgnoreCase)) continue;
                    string key = resource.Substring(prefix.Length, resource.Length - prefix.Length - 4);
                    try
                    {
                        using var stream = assembly.GetManifestResourceStream(resource);
                        if (stream == null) throw new InvalidDataException("Missing embedded stream");
                        using var buffer = new MemoryStream();
                        stream.CopyTo(buffer);
                        Clips[key] = DecodeWav(key, buffer.ToArray());
                    }
                    catch (Exception ex) { Error("Load " + key, ex); }
                }
                // Resolve actual Trainworks runtime GUIDs, not guessed asset names.
                foreach (var pair in CharacterAssets)
                {
                    try { RuntimeIds[MyPluginInfo.PLUGIN_GUID.GetId("CharacterData", pair.Key)] = pair.Value; }
                    catch (Exception ex) { Error("Registry ID " + pair.Key, ex); }
                }
                Log("Loaded " + Clips.Count + "/126 embedded V11 WAVs; volume=" + volume.Value + "; no separate audio folder required.");
                if (Clips.Count != 126) Plugin.Logger.LogWarning(Tag + "Expected 126 embedded WAVs. Check the project was rebuilt from the updated csproj.");
                var harmony = new Harmony("hextrolls.plugin.trainers.audiofix.v12");
                var getter = AccessTools.Method(typeof(CharacterState), "GetCharacterUI", Type.EmptyTypes);
                if (getter != null) TryPatch(harmony, getter, nameof(BindOwner));
                else Plugin.Logger.LogWarning(Tag + "GetCharacterUI getter not found; using hierarchy/scene lookup.");
                var renderer = AccessTools.TypeByName("TrainworksReloaded.Base.Prefab.CharacterUIMeshAnimatedSprite");
                int rendererHooks = 0, nativeHooks = 0;
                if (renderer != null)
                    foreach (var method in renderer.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                        if (method.Name == "PlayAnimInternal" && HasAnim(method) && TryPatch(harmony, method, nameof(RendererAnim))) rendererHooks++;
                // Native CharacterUI path catches static art and renderer lookup failures.
                foreach (var method in typeof(CharacterUI).GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                    if ((method.Name.StartsWith("PlayAnim", StringComparison.OrdinalIgnoreCase) || method.Name == "SetAnimation") && HasAnim(method) && TryPatch(harmony, method, nameof(NativeAnim))) nativeHooks++;
                Log("Hooks installed: sprite=" + rendererHooks + ", native UI=" + nativeHooks + "; animation enum=" + string.Join(",", Enum.GetNames(typeof(CharacterUI.Anim))));
                if (rendererHooks + nativeHooks == 0) Plugin.Logger.LogError(Tag + "No animation hooks installed. Send this log to diagnose the installed game API.");
            }
            catch (Exception ex) { Error("Install failed", ex); }
        }
        private static bool HasAnim(MethodInfo method) => !method.IsAbstract && !method.ContainsGenericParameters && method.GetParameters().Any(p => p.ParameterType == typeof(CharacterUI.Anim));
        private static bool TryPatch(Harmony harmony, MethodBase method, string handler)
        {
            try
            {
                harmony.Patch(method, postfix: new HarmonyMethod(typeof(TrainersCreatureAudioFixed), handler));
                Log("Patched " + method.DeclaringType?.FullName + "." + method);
                return true;
            }
            catch (Exception ex) { Error("Hook " + method, ex); return false; }
        }
        private static AudioClip DecodeWav(string key, byte[] bytes)
        {
            if (bytes.Length < 44 || System.Text.Encoding.ASCII.GetString(bytes, 0, 4) != "RIFF" || System.Text.Encoding.ASCII.GetString(bytes, 8, 4) != "WAVE") throw new InvalidDataException("Invalid WAV header");
            int rate = 0, channels = 0, bits = 0, format = 0, start = -1, count = 0;
            for (int pos = 12; pos + 8 <= bytes.Length; )
            {
                string chunk = System.Text.Encoding.ASCII.GetString(bytes, pos, 4);
                int len = BitConverter.ToInt32(bytes, pos + 4), at = pos + 8;
                if (len < 0 || len > bytes.Length - at) throw new InvalidDataException("Invalid WAV chunk");
                if (chunk == "fmt " && len >= 16)
                {
                    format = BitConverter.ToUInt16(bytes, at); channels = BitConverter.ToUInt16(bytes, at+2);
                    rate = BitConverter.ToInt32(bytes, at+4); bits = BitConverter.ToUInt16(bytes, at+14);
                }
                else if (chunk == "data") { start = at; count = len/2; }
                pos = at + len + (len & 1);
            }
            if (format != 1 || channels != 1 || bits != 16 || rate <= 0 || start < 0 || count <= 0) throw new InvalidDataException("Expected mono PCM16 WAV");
            float[] samples = new float[count];
            for (int i = 0; i < count; i++) samples[i] = BitConverter.ToInt16(bytes, start+i*2)/32768f;
            var clip = AudioClip.Create("TrainersV11_" + key, count, 1, rate, false);
            if (!clip.SetData(samples, 0)) throw new InvalidDataException("AudioClip.SetData failed");
            return clip;
        }
        private static void BindOwner(CharacterState __instance, CharacterUI __result)
        {
            try { if (__instance != null && __result != null) Owners.GetValue(__result, _ => new OwnerLink()).Owner = __instance; }
            catch (Exception ex) { Error("Bind owner", ex); }
        }
        private static CharacterState? ResolveOwner(Component visual)
        {
            var ui = visual as CharacterUI ?? visual.GetComponentInParent<CharacterUI>();
            if (ui != null && Owners.TryGetValue(ui, out var link) && link.Owner != null) return link.Owner;
            var parent = visual.GetComponentInParent<CharacterState>();
            if (parent != null) return parent;
            // The live CharacterState and its UI may be on different objects.
            foreach (var unit in UnityEngine.Object.FindObjectsOfType<CharacterState>())
            {
                if (unit == null || unit.PreviewMode) continue;
                var candidate = unit.GetCharacterUI();
                if (candidate == null) continue;
                if (candidate == ui || visual.transform == candidate.transform || visual.transform.IsChildOf(candidate.transform))
                {
                    BindOwner(unit, candidate);
                    return unit;
                }
            }
            return null;
        }
        private static int ResolveId(CharacterState owner)
        {
            var data = owner.GetSourceCharacterData();
            if (data == null) return 0;
            if (RuntimeIds.TryGetValue(data.GetID(), out int id)) return id;
            if (Names.TryGetValue(data.GetName() ?? "", out id)) return id;
            // Only exact registered asset tokens, including explicitly registered wild clones.
            string asset = data.name ?? "";
            foreach (var pair in CharacterAssets.OrderByDescending(p => p.Key.Length))
                if (asset.IndexOf(pair.Key, StringComparison.OrdinalIgnoreCase) >= 0) return pair.Value;
            return 0;
        }
        private static void RendererAnim(object __instance, object[] __args) => OnAnimation(__instance, __args, false);
        private static void NativeAnim(object __instance, object[] __args) => OnAnimation(__instance, __args, true);
        private static void OnAnimation(object instance, object[] args, bool native)
        {
            try
            {
                if (instance is not Component visual) return;
                var boxed = args.FirstOrDefault(a => a is CharacterUI.Anim);
                if (boxed == null) return;
                string anim = boxed.ToString() ?? "";
                string normalized = anim.Replace("_", "").ToLowerInvariant();
                string action = normalized == "attack" || normalized == "attackspell" || normalized == "spell" ? "attack" :
                    normalized == "hitreact" || normalized == "hurt" || normalized == "hit" ? "hurt" :
                    normalized == "death" || normalized == "die" || normalized == "dead" ? "death" : "";
                if (action.Length == 0) return;
                var game = AllGameManagers.Instance;
                var save = game?.GetSaveManager();
                if (save == null || save.PreviewMode || game?.GetCombatManager() == null) return;
                var owner = ResolveOwner(visual);
                if (owner == null || owner.PreviewMode || owner.GetCurrentRoom() == null)
                {
                    if (diagnostics?.Value == true && unmatched++ < 12) Log("No live room owner for " + anim + " on " + visual.name + " (" + (native ? "native" : "sprite") + ")");
                    return;
                }
                int id = ResolveId(owner);
                if (id == 0) return;
                string key = id.ToString("D3") + "/" + action;
                if (!Clips.TryGetValue(key, out var clip))
                {
                    if (diagnostics?.Value == true && missing++ < 12) Log("No V11 clip for " + key + "; native behavior unchanged.");
                    return;
                }
                if (source == null || volume == null || volume.Value <= 0f)
                {
                    if (muted++ < 3) Log("Playback disabled: missing source or zero volume.");
                    return;
                }
                // Native and sprite callbacks for one action can both fire. Suppress near-identical
                // callbacks on the same live unit, but allow real multi-strikes and new events.
                var last = Last.GetValue(owner, _ => new LastCry());
                float now = Time.unscaledTime;
                if (last.Key == key && now - last.At < (last.Native != native ? 0.12f : 0.035f)) return;
                last.Key = key; last.At = now; last.Native = native;
                source.PlayOneShot(clip, Mathf.Clamp01(volume.Value));
                if (diagnostics?.Value == true && observed++ < 80)
                    Log("PLAY " + key + " (" + owner.GetSourceCharacterData()?.GetName() + ") via " + (native ? "native UI" : "sprite") + "; samples=" + clip.samples + "; volume=" + volume.Value + "; listenerVolume=" + AudioListener.volume + "; listenerPaused=" + AudioListener.pause);
            }
            catch (Exception ex) { Error("Playback", ex); }
        }
    }
}
