// Trainers / PocketMon Capture Spell v1.9 (direct selected target; fresh native despawn state).
// Adds a custom single-target spell effect. Keep the working
// TrainersWildPocketMonInvasion.cs v9.1 and TrainersRosterProtocol.cs unchanged.
// No Damage, Kill, Sacrifice, death, or Consume effects are invoked on the enemy.
// Native CardEffectDespawnCharacter performs the silent removal.
// This source deliberately resolves optional game APIs via reflection so it
// compiles without referencing internal/despawn classes directly.

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TrainworksReloaded.Core;
using TrainworksReloaded.Base;
using TrainworksReloaded.Base.Extensions;
using TrainworksReloaded.Core.Interfaces;

namespace HexTrolls.Plugin.code
{
    // Real native card trait; the displayed value and tooltip share the same
    // threshold calculation as selection and execution (including Amplifier).
    public sealed class CardTraitTrainersCapture : CardTraitState
    {
        public override PropDescriptions CreateEditorInspectorDescriptions() => new PropDescriptions();
        private int Threshold()
        {
            try { return QuantityRuntime.CaptureThreshold(AllGameManagers.Instance?.GetSaveManager(), GetParamInt()); }
            catch { return Math.Max(1, GetParamInt()); }
        }
        public override string GetCardText() => string.Format(LocalizeTraitKey("hextrolls.plugin_Capture_CardText"), Threshold());
        public override string GetCardTooltipTitle() => LocalizeTraitKey("hextrolls.plugin_Capture_TooltipTitle");
        public override string GetCardTooltipText() => string.Format("hextrolls.plugin_Capture_TooltipText".Localize(), Threshold());
    }

    // Legacy selector retained for compatibility with older data. The active
    // capsule now uses one direct drop-target effect for validation and capture.
    public sealed class CardEffectTrainersCaptureSelectTarget : CardEffectBase
    {
        public override bool CanPlayAfterBossDead => false;
        public override bool CanApplyInPreviewMode => true;
        public override PropDescriptions CreateEditorInspectorDescriptions() => new PropDescriptions();
        public override bool TestEffect(CardEffectState state, CardEffectParams args, ICoreGameManagers managers)
        {
            // The engine also tests cards before a drop target exists. Do not
            // reject those generic queries: the native enemy/subtype selector
            // supplies candidates, then the chosen target is tested here.
            if (args == null) return true;
            if (args.targets != null && args.targets.Count > 1) return false;
            CharacterState target = TrainersPocketMonCapture.ReadSelectedTarget(args);
            if (target == null) return args.targets == null || args.targets.Count == 0;
            int threshold = QuantityRuntime.CaptureThreshold(managers?.GetSaveManager(), state.GetParamInt());
            return TrainersPocketMonCapture.IsEligibleUnit(target, threshold);
        }
        public override IEnumerator ApplyEffect(CardEffectState state, CardEffectParams args,
            ICoreGameManagers managers, ISystemManagers systems) { yield break; }
    }

    public sealed class CardEffectTrainersCapturePocketMon : CardEffectBase
    {
        public override bool CanPlayAfterBossDead => false;
        public override bool CanApplyInPreviewMode => true; // Read-only aiming; ApplyEffect guards PreviewMode.

        // Required abstract member of MT2 CardEffectBase.
        public override PropDescriptions CreateEditorInspectorDescriptions()
        {
            return new PropDescriptions();
        }

        // One effect validates and applies the same native drop target.
        // Do not rely on a no-op effect forwarding LastTargetedCharacters.
        public override bool TestEffect(CardEffectState state, CardEffectParams args,
            ICoreGameManagers coreGameManagers)
        {
            return new CardEffectTrainersCaptureSelectTarget().TestEffect(state, args, coreGameManagers);
        }

        public override IEnumerator ApplyEffect(CardEffectState state, CardEffectParams args,
            ICoreGameManagers coreGameManagers, ISystemManagers systemManagers)
        {
            SaveManager save = coreGameManagers == null
                ? null : coreGameManagers.GetSaveManager();
            if (save == null || save.PreviewMode)
                yield break;

            TrainersPocketMonCapture.Log("Direct capture effect invoked: " + TrainersPocketMonCapture.TargetDebug(args));
            CaptureTarget captured;
            if (!TrainersPocketMonCapture.TryResolve(args, QuantityRuntime.CaptureThreshold(save, state.GetParamInt()), out captured))
            {
                TrainersPocketMonCapture.Warn("Capture not applied: selected character must be a living enemy PocketMon below the Capture threshold. " +
                    TrainersPocketMonCapture.TargetDebug(args));
                yield break;
            }

            // Revalidate immediately before applying the effect, because card
            // targets/HP can change between TestEffect and ApplyEffect.
            if (!TrainersPocketMonCapture.StillEligible(captured))
            {
                TrainersPocketMonCapture.Warn("Capture aborted before deck addition: live target no longer eligible. " + TrainersPocketMonCapture.TargetDebug(args));
                yield break;
            }

            // Native removal must have its own effect state (paramInt=1) and
            // exact target context, not the capture threshold (10/20/30/999).
            CardEffectState silentDespawn = TrainersPocketMonCapture.MakeSilentDespawn();
            if (silentDespawn == null)
            {
                TrainersPocketMonCapture.Warn("Game's silent despawn effect not available. Nothing captured.");
                yield break;
            }

            // IMPORTANT: Grant the permanent card BEFORE despawning the enemy.
            // If saving the card fails, leave the enemy on the train untouched.
            // Do NOT infer despawn failure from Unity scene-object presence.
            // Unity can retain CharacterState instances during async clean-up,
            // even after the native effect has removed them from combat.
            CardState addedCard;
            if (!TrainersPocketMonCapture.TryAddPermanentCard(save, captured.Card, out addedCard))
            {
                TrainersPocketMonCapture.Warn("Capture aborted: " + captured.CardName +
                    " could not be added to the permanent run deck. Enemy left untouched.");
                yield break;
            }

            // Copy the enemy's LIVE Level into the new PERMANENT card before
            // removing the enemy. This uses exactly the same Level-bonus card
            // upgrades as CardEffectTrainersGainExp, so future battles keep it.
            // Do not change the enemy's EXP or apply additional combat bonuses.
            int capturedLevel;
            if (!TrainersPocketMonCapture.TryCopyEnemyLevel(captured, addedCard, out capturedLevel))
            {
                TrainersPocketMonCapture.RollbackAddedCard(save, addedCard);
                TrainersPocketMonCapture.Warn("Capture cancelled: could not persist the " +
                    "enemy's Level on " + captured.CardName + ". Enemy left untouched.");
                yield break;
            }

            if (!TrainersPocketMonCapture.StillEligible(captured))
            {
                TrainersPocketMonCapture.RollbackAddedCard(save, addedCard);
                TrainersPocketMonCapture.Warn("Capture reversed: target no longer eligible after Level copy. " + TrainersPocketMonCapture.TargetDebug(args));
                yield break;
            }

            // All four capsules share this cosmetic throw/capture effect. Only validated real captures play it.
            TrainersCustomSfx.Play(4);
            yield return TrainersCustomCombatVfx.Capture(captured.Unit, state.GetParamInt());
            if (!TrainersPocketMonCapture.StillEligible(captured))
            {
                TrainersPocketMonCapture.RollbackAddedCard(save, addedCard);
                TrainersPocketMonCapture.Warn("Capture reversed: target no longer eligible after the capsule animation.");
                yield break;
            }

            // Native despawn is a coroutine and Unity may retain its CharacterState
            // scene object until a subsequent cleanup step. v1.6 incorrectly used
            // FindObjectsOfType<CharacterState>() as its success condition: the
            // freshly added (and VERIFIED) permanent card was then rolled back.
            // Invoke native despawn ONCE. The game owns the asynchronous cleanup.
            IEnumerator action = null;
            try
            {
                var selected = new CardEffectParams {
                    selectedRoom = captured.Unit.GetCurrentRoom().GetRoomIndex(),
                    targets = new List<CharacterState> { captured.Unit }
                };
                // The same isolated native-removal context as Wisp fusion.
                if (!TrainersPocketMonCapture.SetMember(selected, "selfTarget", captured.Unit))
                    throw new InvalidOperationException("Unable to set native despawn target.");
                action = silentDespawn.GetCardEffect().ApplyEffect(silentDespawn, selected, coreGameManagers, systemManagers);
            }
            catch (Exception ex)
            {
                // The removal call could not even be started, so undo the card.
                TrainersPocketMonCapture.RollbackAddedCard(save, addedCard);
                TrainersPocketMonCapture.Warn("Native silent despawn could not start; capture reversed: " + ex);
                yield break;
            }
            if (action == null)
            {
                TrainersPocketMonCapture.RollbackAddedCard(save, addedCard);
                TrainersPocketMonCapture.Warn("Native silent despawn returned no coroutine; capture reversed.");
                yield break;
            }
            yield return action;

            // Coroutine completion is not proof of removal. Check live room
            // membership, not transient Unity scene objects. Allow cleanup frames.
            for (int frame = 0; frame < 3 && TrainersPocketMonCapture.StillPresent(captured.Unit); ++frame)
                yield return null;
            if (TrainersPocketMonCapture.StillPresent(captured.Unit))
                TrainersPocketMonCapture.Warn("DESPAWN FAILED: captured enemy still alive in its room: " + captured.CharacterName + ". Permanent card retained; no death effect invoked.");
            else
                TrainersPocketMonCapture.Log("Post-despawn live-room check: enemy no longer detected as a living room member: " + captured.CharacterName);

            // Check the *permanent SaveManager deck* (which is what the player
            // requested). Do not roll back based on transient scene objects.
            int savedCount = -1;
            bool cardStillInRunDeck = false;
            try
            {
                var runDeck = save.GetDeckState();
                if (runDeck != null)
                {
                    savedCount = runDeck.Count;
                    cardStillInRunDeck = runDeck.Contains(addedCard);
                }
            }
            catch (Exception ex)
            {
                TrainersPocketMonCapture.Warn("Post-despawn run deck check failed: " + ex);
            }
            if (!cardStillInRunDeck)
            {
                TrainersPocketMonCapture.Warn("Despawn coroutine returned for " +
                    captured.CharacterName + ", but the permanent card could not " +
                    "be confirmed afterward. runDeckCount=" + savedCount +
                    ". Check for unrelated deck-removal code.");
            }
            else
            {
                TrainersPocketMonCapture.Log("CAPTURED " + captured.CharacterName +
                    " -> permanent run-deck card " + captured.CardName +
                    "; enemyLevel=" + (capturedLevel > 0 ? capturedLevel.ToString() : "none") +
                    "; runDeckCount=" + savedCount +
                    "; native silent-despawn coroutine completed. " +
                    "Card remains in the run deck (not automatically in combat hand).");
            }
        }
    }

    internal sealed class CaptureTarget
    {
        public int Threshold;
        internal CharacterState Unit;
        internal CharacterData Character;
        internal CardData Card;
        internal string CharacterName;
        internal string CardName;
        internal string LevelUpgradeName;
    }

    internal static class TrainersPocketMonCapture
    {
        private const string Prefix = "TrainersPocketMon";

        private const string LevelStatusId = "hextrolls.plugin_level";
        // Safety limit: do not create unbounded card-upgrade lists from a bad stack value.
        private const int MaxCapturedLevel = 1000;
        private static readonly BindingFlags Flags = BindingFlags.Public |
            BindingFlags.NonPublic | BindingFlags.Instance;
        private static readonly string[] Lines = TrainersPocketMonCatalog.CreatureLines;
        private static readonly Dictionary<string, CardData> CardByCharacterId =
            new Dictionary<string, CardData>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, string> NameByCharacterId =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, string> LevelUpgradeByCharacterId =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private static bool catalogComplete;
        private static bool loggedCatalog;
        private static readonly HashSet<string> Once = new HashSet<string>();

        internal static void Log(string message) =>
            HexTrolls.Plugin.Plugin.Logger.LogInfo("[TrainersCapture] " + message);
        internal static void Warn(string message) =>
            HexTrolls.Plugin.Plugin.Logger.LogWarning("[TrainersCapture] " + message);
        internal static void WarnOnce(string label, Exception ex)
        {
            if (Once.Add(label)) Warn(label + ": " + ex);
        }

        private static bool EnsureCatalog()
        {
            if (catalogComplete) return true;
            try
            {
                var container = Railend.GetContainer();
                if (container == null) return false;
                var characters = container.GetInstance<IRegister<CharacterData>>();
                var cards = container.GetInstance<IRegister<CardData>>();
                if (characters == null || cards == null) return false;
                CardByCharacterId.Clear();
                NameByCharacterId.Clear();
                LevelUpgradeByCharacterId.Clear();
                int found = 0;
                foreach (string line in Lines)
                {
                    var parts = line.Split(':');
                    string family = parts[0];
                    int total = int.Parse(parts[1]);
                    for (int form = 1; form <= total; ++form)
                    {
                        string charKey = Prefix + family + "Form" + form + "Character";
                        string cardKey = Prefix + family + "Form" + form + "Card";
                        CharacterData character = FindCharacter(characters, charKey);
                        CardData card = FindCard(cards, cardKey);
                        if (character == null || card == null) continue;
                        string id = character.GetID(); // Trainworks' actual GUID, not asset name.
                        if (String.IsNullOrEmpty(id)) continue;
                        CardByCharacterId[id] = card;
                        NameByCharacterId[id] = character.GetName();
                        LevelUpgradeByCharacterId[id] = Prefix + family +
                            "Form" + form + "LevelStatBonus";
                        // Capturing the spell-free wild version yields the original
                        // collectible card, including its friendly activated spell.
                        CharacterData wild = FindCharacter(characters, charKey + "WildNoAbility");
                        if (wild != null && !String.IsNullOrEmpty(wild.GetID()))
                        {
                            string wildId = wild.GetID();
                            CardByCharacterId[wildId] = card;
                            NameByCharacterId[wildId] = character.GetName();
                            LevelUpgradeByCharacterId[wildId] = LevelUpgradeByCharacterId[id];
                        }
                        ++found;
                    }
                }
                // Never capture a lookalike or an unregistered character.
                catalogComplete = found == TrainersPocketMonCatalog.AllForms.Count;
                if (!loggedCatalog)
                {
                    loggedCatalog = true;
                    Log("Resolved " + found + "/" + TrainersPocketMonCatalog.AllForms.Count + " PocketMon character-to-card pairs." +
                        (catalogComplete ? "" : " Retrying when missing registrations become available."));
                }
                return CardByCharacterId.Count > 0;
            }
            catch (Exception ex)
            {
                WarnOnce("Catalog resolution", ex);
                return false;
            }
        }

        private static CharacterData FindCharacter(IRegister<CharacterData> registry, string key)
        {
            CharacterData result;
            foreach (var name in Keys("Character", key))
                if (registry.TryGetValue(name, out result) && result != null) return result;
            return null;
        }

        private static CardData FindCard(IRegister<CardData> registry, string key)
        {
            CardData result;
            foreach (var name in Keys("Card", key))
                if (registry.TryGetValue(name, out result) && result != null) return result;
            return null;
        }

        private static IEnumerable<string> Keys(string kind, string key)
        {
            yield return MyPluginInfo.PLUGIN_GUID + "-" + kind + "-" + key;
            yield return MyPluginInfo.PLUGIN_GUID + "-" + kind + "Data-" + key;
            yield return MyPluginInfo.PLUGIN_GUID + "-" + key;
            yield return key;
        }

        // Only read this when the card was actually cast. Target lists are often
        // empty before drop-target selection has completed.
        internal static string TargetDebug(CardEffectParams args)
        {
            if (args == null) return "CardEffectParams=null";
            if (args.targets == null) return "targets=null";
            if (args.targets.Count == 0) return "targets=0 (drop target not forwarded)";
            var target = args.targets[0];
            if (target == null) return "targets=" + args.targets.Count + ", first=null";
            string desc = "targets=" + args.targets.Count;
            try { desc += ", team=" + target.GetTeamType(); } catch { }
            try { desc += ", source=" + (target.GetSourceCharacterData()?.GetName() ?? "none"); } catch { }
            int hp;
            if (ReadCurrentHP(target, out hp)) desc += ", hp=" + hp;
            else desc += ", hp=unknown";
            return desc;
        }

        internal static bool TryResolve(CardEffectParams args, int threshold, out CaptureTarget result)
        {
            result = null;
            CharacterState unit = ReadSelectedTarget(args);
            if (!IsEligibleUnit(unit, threshold)) return false;

            CharacterData character = unit.GetSourceCharacterData();
            if (character == null) return false;
            string id = character.GetID();
            CardData card;
            if (String.IsNullOrEmpty(id) || !CardByCharacterId.TryGetValue(id, out card) || card == null)
                return false;

            result = new CaptureTarget {
                Threshold = threshold,
                Unit = unit,
                Character = character,
                Card = card,
                CharacterName = character.GetName(),
                CardName = card.GetName(),
                LevelUpgradeName = LevelUpgradeByCharacterId[id]
            };
            return true;
        }

        // Shared rule for aiming, testing and the actual capture. Preview
        // characters are accepted for read-only tests; execution remains gated
        // by SaveManager.PreviewMode and the live target presence check.
        internal static bool IsEligibleUnit(CharacterState unit, int threshold)
        {
            if (unit == null || !unit.IsAlive || unit.IsDestroyed || unit.GetTeamType() != Team.Type.Heroes || !EnsureCatalog()) return false;
            CharacterData source = unit.GetSourceCharacterData();
            if (source == null || String.IsNullOrEmpty(source.GetID())) return false;
            CardData card;
            int hp;
            return CardByCharacterId.TryGetValue(source.GetID(), out card) && card != null &&
                ReadCurrentHP(unit, out hp) && hp > 0 && hp < threshold;
        }

        internal static bool StillEligible(CaptureTarget target)
        {
            if (target == null || !IsEligibleUnit(target.Unit, target.Threshold) || !StillPresent(target.Unit))
                return false;
            var source = target.Unit.GetSourceCharacterData();
            if (source == null || source.GetID() != target.Character.GetID()) return false;
            int hp;
            return ReadCurrentHP(target.Unit, out hp) && hp > 0 && hp < target.Threshold;
        }

        // Do not capture an arbitrary occupant: use the exact drop-selected target.
        // MT2 exposes the resolved characters as CardEffectParams.targets.
        internal static CharacterState ReadSelectedTarget(CardEffectParams args)
        {
            if (args == null) return null;
            if (args.targets != null)
            {
                if (args.targets.Count != 1) return null;
                return args.targets[0];
            }
            object boxed = (object)args;
            foreach (string name in new[] {
                "targets", "targetCharacters", "targetCharacterStates",
                "targetCharacter", "dropTargetCharacter", "selectedTargetCharacter"
            })
            {
                object data = GetMember(boxed, name);
                CharacterState found = FirstCharacter(data);
                if (found != null) return found;
            }
            // On some game builds the field is called "targets" with a prefix.
            // Accept only a single filtered target; do not guess from the room.
            foreach (var field in boxed.GetType().GetFields(Flags))
            {
                if (field.Name.IndexOf("target", StringComparison.OrdinalIgnoreCase) < 0)
                    continue;
                var target = FirstCharacter(field.GetValue(boxed));
                if (target != null) return target;
            }
            return null;
        }

        private static CharacterState FirstCharacter(object data)
        {
            if (data is CharacterState) return (CharacterState)data;
            if (data is IEnumerable && !(data is string))
            {
                foreach (var element in (IEnumerable)data)
                    if (element is CharacterState) return (CharacterState)element;
            }
            return null;
        }

        private static object GetMember(object obj, string name)
        {
            if (obj == null) return null;
            var t = obj.GetType();
            try
            {
                var field = t.GetField(name, Flags);
                if (field != null) return field.GetValue(obj);
                var property = t.GetProperty(name, Flags);
                if (property != null && property.GetIndexParameters().Length == 0)
                    return property.GetValue(obj, null);
            }
            catch { }
            return null;
        }

        private static bool ReadCurrentHP(CharacterState target, out int hp)
        {
            hp = -1;
            foreach (string name in new[] {
                "GetHP", "GetCurrentHP", "GetCurrentHealth", "GetHealth", "HP"
            })
            {
                try
                {
                    MethodInfo method = target.GetType().GetMethod(name, Flags,
                        null, Type.EmptyTypes, null);
                    object value = method != null ? method.Invoke(target, null) : GetMember(target, name);
                    if (value is int) { hp = (int)value; return true; }
                    if (value is float) { hp = (int)Math.Ceiling((float)value); return true; }
                }
                catch { }
            }
            return false; // Fail closed: do not capture if current HP is unknown.
        }

        internal static bool StillPresent(CharacterState unit)
        {
            if (unit == null || !unit.IsAlive || unit.IsDestroyed) return false;
            try
            {
                var room = unit.GetCurrentRoom();
                if (room == null) return false;
                var enemies = new List<CharacterState>();
                room.AddCharactersToList(enemies, Team.Type.Heroes);
                return enemies.Contains(unit);
            }
            catch (Exception ex) { Warn("Could not verify live room target: " + ex); return false; }
        }

        // Match the existing native removal state construction in Wisp fusion.
        internal static bool SetMember(object obj, string name, object value)
        {
            if (obj == null) return false;
            string wanted = name.Replace("_", "");
            for (var type = obj.GetType(); type != null; type = type.BaseType)
            {
                foreach (var f in type.GetFields(Flags | BindingFlags.DeclaredOnly))
                    if (f.Name.Replace("_", "").Equals(wanted, StringComparison.OrdinalIgnoreCase) &&
                        (value == null || f.FieldType.IsInstanceOfType(value)))
                    { f.SetValue(obj, value); return true; }
                foreach (var p in type.GetProperties(Flags | BindingFlags.DeclaredOnly))
                    if (p.Name.Replace("_", "").Equals(wanted, StringComparison.OrdinalIgnoreCase) && p.CanWrite &&
                        p.GetIndexParameters().Length == 0 && (value == null || p.PropertyType.IsInstanceOfType(value)))
                    { p.SetValue(obj, value, null); return true; }
            }
            return false;
        }

        internal static CardEffectState MakeSilentDespawn()
        {
            try
            {
                var data = Activator.CreateInstance(typeof(CardEffectData), true) as CardEffectData;
                if (data == null || !SetMember(data, "effectStateName", "CardEffectDespawnCharacter") ||
                    !SetMember(data, "paramInt", 1)) return null;
                var native = new CardEffectState();
                native.Setup(data, null);
                return native.GetCardEffect() == null ? null : native;
            }
            catch (Exception ex) { Warn("Cannot initialize native despawn: " + ex); return null; }
        }

        // SaveManager's native deck method is used directly (same signature as
        // MT2StartingDraft / Dual Champions 2). Avoid the old 9-parameter
        // reflection lookup which failed without a clear reason after despawn.
        // Fallback creates a real CardState in the live permanent SaveManager
        // deck in case the native method is disabled during active combat.
        internal static bool TryAddPermanentCard(SaveManager save, CardData card,
            out CardState addedCard)
        {
            addedCard = null;
            if (save == null || card == null || save.PreviewMode)
                return false;

            List<CardState> existingDeck;
            try { existingDeck = save.GetDeckState(); }
            catch (Exception ex)
            {
                Warn("Could not read permanent run deck: " + ex);
                return false;
            }
            if (existingDeck == null)
            {
                Warn("SaveManager.GetDeckState() returned null; capture blocked.");
                return false;
            }

            var before = new HashSet<CardState>(existingDeck);
            string wantedId = card.GetID();
            Log("Attempting permanent addition: " + card.GetName() +
                " (cardDataId=" + wantedId + ", runDeckBefore=" + before.Count + ").");

            try
            {
                // extraCopies = 0 means exactly one new copy.
                save.AddCardToDeck(card, (CardStateModifiers)null,
                    false, 0, false, false, true, false, true);
            }
            catch (Exception ex)
            {
                Warn("Native AddCardToDeck threw (will inspect deck before fallback): " + ex);
            }

            try
            {
                // Validate an actual NEW CardState with the expected CardData,
                // not merely a deck-count change caused by an unrelated effect.
                List<CardState> deck = save.GetDeckState();
                if (deck == null)
                    return false;
                addedCard = deck.FirstOrDefault(state =>
                    state != null && !before.Contains(state) &&
                    String.Equals(state.GetCardDataID(), wantedId,
                        StringComparison.OrdinalIgnoreCase));
                if (addedCard != null)
                {
                    Log("Native permanent deck add VERIFIED: " + card.GetName() +
                        "; runDeckAfter=" + deck.Count + ".");
                    return true;
                }

                // Defensive fallback. SaveManager.GetDeckState() is the live
                // run-deck list, used by other MT2 mods for permanent deck ops.
                Warn("Native AddCardToDeck created no visible " + card.GetName() +
                    " CardState (runDeckAfter=" + deck.Count +
                    "). Trying persistent-deck CardState fallback.");
                var stateToAdd = new CardState(card, save, false, false);
                stateToAdd.RefetchAssets(card);
                if (!String.Equals(stateToAdd.GetCardDataID(), wantedId,
                    StringComparison.OrdinalIgnoreCase))
                {
                    Warn("Fallback CardState did not match " + wantedId +
                        "; leaving enemy untouched.");
                    return false;
                }
                deck.Add(stateToAdd);
                if (!deck.Contains(stateToAdd) ||
                    !save.GetDeckState().Contains(stateToAdd))
                {
                    Warn("Fallback deck insertion not reflected in saved deck.");
                    return false;
                }
                addedCard = stateToAdd;
                Log("Fallback permanent deck add VERIFIED: " + card.GetName() +
                    "; runDeckAfter=" + deck.Count + ".");
                return true;
            }
            catch (Exception ex)
            {
                Warn("Saving captured unit card failed; target remains untouched: " + ex);
                return false;
            }
        }

        // Read the actual enemy's *current* Level, not its species default,
        // form number, enemy HP, or the newly-created player's card level.
        // Enemy-replacement characters can have no Level status at all. In
        // that case preserve the new card's own baseline, and log the fact.
        private static int ReadEnemyLevel(CharacterState enemy)
        {
            if (enemy == null) return 0;
            try
            {
                int stacks = enemy.GetStatusEffectStacks(LevelStatusId);
                if (stacks > 0) return stacks;
                var statuses = new List<CharacterState.StatusEffectStack>();
                enemy.GetStatusEffects(ref statuses);
                foreach (CharacterState.StatusEffectStack entry in statuses)
                {
                    if (entry.State == null) continue;
                    string id = entry.State.GetStatusId();
                    if (String.Equals(id, LevelStatusId, StringComparison.OrdinalIgnoreCase) ||
                        (id != null && id.StartsWith("hextrolls.plugin", StringComparison.OrdinalIgnoreCase) &&
                         (id.EndsWith("_level", StringComparison.OrdinalIgnoreCase) ||
                          id.EndsWith("-level", StringComparison.OrdinalIgnoreCase))))
                    {
                        int alternate = enemy.GetStatusEffectStacks(id);
                        if (alternate > 0) return alternate;
                    }
                }
            }
            catch (Exception ex)
            {
                WarnOnce("Reading enemy's current Level", ex);
            }
            return 0;
        }

        private static bool TryGetLevelUpgrade(string name,
            IRegister<CardUpgradeData> registry,
            out CardUpgradeData template, out string runtimeId)
        {
            template = null;
            runtimeId = null;
            if (!registry.TryGetValue(MyPluginInfo.PLUGIN_GUID + "-Upgrade-" + name,
                out template) || template == null)
            {
                Warn("Cannot find registered Level upgrade " + name);
                return false;
            }
            var probe = new CardUpgradeState();
            probe.Setup(template, false, false);
            runtimeId = probe.GetCardUpgradeDataId();
            if (String.IsNullOrEmpty(runtimeId))
            {
                Warn("No persisted ID for Level upgrade " + name);
                return false;
            }
            return true;
        }

        private static int CountUpgrade(IList<CardUpgradeState> upgrades, string runtimeId)
        {
            return upgrades.Count(upgrade => upgrade != null &&
                String.Equals(upgrade.GetCardUpgradeDataId(), runtimeId,
                    StringComparison.OrdinalIgnoreCase));
        }

        // Make the captured card's permanent progression exactly match the
        // enemy's observable Level. Uses existing per-form stat+Level upgrades;
        // no new status definitions, extra stats, or changes to EXP are needed.
        // Does not touch any other card or card upgrades.
        internal static bool TryCopyEnemyLevel(CaptureTarget target,
            CardState newCard, out int storedLevel)
        {
            storedLevel = 0;
            if (target == null || target.Unit == null || newCard == null ||
                String.IsNullOrEmpty(target.LevelUpgradeName))
                return false;
            try
            {
                var modifiers = newCard.GetCardStateModifiers();
                if (modifiers == null) { Warn("Captured card has no modifiers."); return false; }
                var upgrades = modifiers.GetCardUpgrades() as IList<CardUpgradeState>;
                if (upgrades == null) { Warn("Captured card upgrade list is not writable."); return false; }

                int enemyLevel = ReadEnemyLevel(target.Unit);
                if (enemyLevel == 0)
                {
                    // Some invasion-generated enemy forms have no Level
                    // status. Do not assign an invented Level or remove the
                    // pre-existing initial upgrades on their captured card.
                    storedLevel = 0; // Unknown; not a claim that the card is Level 0.
                    Log("Enemy " + target.CharacterName + " has no Level status; " +
                        "preserving the captured card's configured starting Level " +
                        "and stat upgrades without modification.");
                    return true;
                }
                if (enemyLevel > MaxCapturedLevel)
                {
                    Warn("Refusing invalid enemy Level " + enemyLevel +
                        " (max supported " + MaxCapturedLevel + ").");
                    return false;
                }

                var container = Railend.GetContainer();
                var registry = container == null ? null :
                    container.GetInstance<IRegister<CardUpgradeData>>();
                if (registry == null) { Warn("Level upgrade registry is unavailable."); return false; }

                CardUpgradeData baseTemplate, formTemplate;
                string baseId, formId;
                if (!TryGetLevelUpgrade("TrainersLevelBaseMarker", registry,
                        out baseTemplate, out baseId) ||
                    !TryGetLevelUpgrade(target.LevelUpgradeName, registry,
                        out formTemplate, out formId))
                    return false;

                int oldLevel = 1 + CountUpgrade(upgrades, formId);

                // Base marker = Level 1 (no stats). Each of the same form's
                // stat-bonus upgrades contributes one additional Level.
                // Remove surplus initial bonuses for lower-level captures and
                // add missing bonuses for higher-level captures. These are
                // permanent modifiers, like Multistrike, not temporary stacks.
                for (int index = upgrades.Count - 1;
                     index >= 0 && CountUpgrade(upgrades, baseId) > 1; --index)
                {
                    if (upgrades[index] != null && String.Equals(
                        upgrades[index].GetCardUpgradeDataId(), baseId,
                        StringComparison.OrdinalIgnoreCase))
                        upgrades.RemoveAt(index);
                }
                if (CountUpgrade(upgrades, baseId) == 0)
                {
                    var marker = new CardUpgradeState();
                    marker.Setup(baseTemplate, false, false);
                    modifiers.AddUpgrade(marker);
                }

                upgrades = modifiers.GetCardUpgrades() as IList<CardUpgradeState>;
                int desiredBonuses = enemyLevel - 1;
                int existingBonuses = CountUpgrade(upgrades, formId);
                for (int index = upgrades.Count - 1;
                     index >= 0 && existingBonuses > desiredBonuses; --index)
                {
                    if (upgrades[index] != null && String.Equals(
                        upgrades[index].GetCardUpgradeDataId(), formId,
                        StringComparison.OrdinalIgnoreCase))
                    {
                        upgrades.RemoveAt(index);
                        --existingBonuses;
                    }
                }
                for (int i = existingBonuses; i < desiredBonuses; ++i)
                {
                    var bonus = new CardUpgradeState();
                    bonus.Setup(formTemplate, false, false);
                    modifiers.AddUpgrade(bonus);
                }
                upgrades = modifiers.GetCardUpgrades() as IList<CardUpgradeState>;
                if (upgrades == null || CountUpgrade(upgrades, baseId) != 1 ||
                    CountUpgrade(upgrades, formId) != desiredBonuses)
                {
                    Warn("Permanent Level upgrades did not commit for " +
                        target.CardName + "; capture cancelled.");
                    return false;
                }
                storedLevel = 1 + CountUpgrade(upgrades, formId);
                newCard.UpdateCardBodyText();
                Log("Copied enemy Level " + enemyLevel + " to " + target.CardName +
                    " permanent card (previous starting Level " + oldLevel +
                    ", saved Level " + storedLevel + ").");
                return true;
            }
            catch (Exception ex)
            {
                Warn("Saving captured Level failed: " + ex);
                return false;
            }
        }

        internal static void RollbackAddedCard(SaveManager save, CardState addedCard)
        {
            if (save == null || addedCard == null) return;
            try
            {
                var deck = save.GetDeckState();
                if (deck != null && deck.Contains(addedCard))
                {
                    save.RemoveCardFromDeck(addedCard);
                    Log("Rolled back only the pending capture's newly-added card.");
                }
            }
            catch (Exception ex)
            {
                Warn("Could not rollback the pending capture card: " + ex);
            }
        }
    }
}
