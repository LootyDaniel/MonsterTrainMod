// Enemy-only, invisible restriction for player-triggered Unit Abilities.
// IMPORTANT: Heroes are ENEMIES; Monsters are the player's friendly units.
// Never edit shared CharacterData (enemy PocketMons use the same definitions
// as collectible friendly PocketMons). The marker exists on live CharacterState.
using System;
using System.Collections;
using System.Runtime.CompilerServices;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace HexTrolls.Plugin.code
{
    public sealed class StatusEffectTrainersEnemyAbilityLockState : StatusEffectState { }

    internal static class TrainersEnemyAbilityLock
    {
        internal const string StatusId = "hextrolls.plugin_enemy_ability_lock";
        internal const string AvailableId = "unit_ability_available";

        internal static bool IsEnemy(CharacterState unit)
        {
            return unit != null && !unit.IsDestroyed &&
                   unit.GetTeamType() == Team.Type.Heroes;
        }

        // The native hidden availability marker is what makes an activated unit
        // ability clickable. Block the query on enemies, without mutating any of
        // their attack / Revenge / Resolve / Summon / Strike triggers.
        // Apply to ALL enemies, including newly created enemy PocketMons.
        internal static bool SuppressAvailability(CharacterState unit, string statusId)
        {
            return string.Equals(statusId, AvailableId, StringComparison.OrdinalIgnoreCase) &&
                   IsEnemy(unit);
        }

        internal static void ReconcileLiveUnit(CharacterState unit)
        {
            if (unit == null || unit.IsDestroyed) return;
            var game = AllGameManagers.Instance;
            var save = game == null ? null : game.GetSaveManager();
            if (save == null || save.PreviewMode || game.GetCombatManager() == null) return;
            if (unit.GetCurrentRoom() == null) return;

            // Bind the live ability card even if a UI path cached it before this scan.
            TrainersEnemyAbilityExecutionGuard.TrackLiveAbility(unit);
            int old = unit.GetStatusEffectStacks(StatusId);
            if (IsEnemy(unit))
            {
                if (old <= 0)
                    unit.AddStatusEffect(StatusId, 1, (CharacterState)null, false, false);
                // Keep enemy statuses intact. Availability, cooldown and actual
                // card-play checks are independently guarded.
            }
            else if (old > 0)
            {
                // An enemy that becomes allied should regain normal abilities.
                unit.RemoveStatusEffect(StatusId, old, false);
            }
        }
    }

    // Runs independently of the Wild PocketMon replacement relic. Enemy ability
    // restriction must work for vanilla enemies and spawned PocketMons alike.
    [DefaultExecutionOrder(9000)]
    public sealed class TrainersEnemyAbilityLockWatcher : MonoBehaviour
    {
        private float nextScan;
        private bool reportedError;
        private void Update()
        {
            if (Time.unscaledTime < nextScan) return;
            nextScan = Time.unscaledTime + 0.2f;
            try
            {
                foreach (var unit in UnityEngine.Object.FindObjectsOfType<CharacterState>())
                    TrainersEnemyAbilityLock.ReconcileLiveUnit(unit);
            }
            catch (Exception ex)
            {
                if (reportedError) return;
                reportedError = true;
                Plugin.Logger.LogWarning("[TrainersEnemyAbilityLock] Enemy marker scan failed: " + ex);
            }
        }
    }

    // Some game versions have additional optional arguments on these methods.
    // Target all actual string-first overloads rather than guessing a signature.
    [HarmonyPatch]
    internal static class TrainersEnemyAbilityAvailableStacksPatch
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            return typeof(CharacterState)
                .GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                .Where(m => m.Name == "GetStatusEffectStacks" && m.ReturnType == typeof(int) &&
                            m.GetParameters().Length > 0 &&
                            m.GetParameters()[0].ParameterType == typeof(string))
                .Cast<MethodBase>();
        }

        [HarmonyPostfix]
        private static void Postfix(CharacterState __instance, object[] __args, ref int __result)
        {
            if (__args != null && __args.Length > 0 &&
                TrainersEnemyAbilityLock.SuppressAvailability(__instance, __args[0] as string))
                __result = 0;
        }
    }

    // Other UI paths use the boolean HasStatusEffect convenience method.
    [HarmonyPatch]
    internal static class TrainersEnemyAbilityAvailablePresencePatch
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            return typeof(CharacterState)
                .GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                .Where(m => m.Name == "HasStatusEffect" && m.ReturnType == typeof(bool) &&
                            m.GetParameters().Length > 0 &&
                            m.GetParameters()[0].ParameterType == typeof(string))
                .Cast<MethodBase>();
        }

        [HarmonyPostfix]
        private static void Postfix(CharacterState __instance, object[] __args, ref bool __result)
        {
            if (__args != null && __args.Length > 0 &&
                TrainersEnemyAbilityLock.SuppressAvailability(__instance, __args[0] as string))
                __result = false;
        }
    }

    // The actual spell CardState is distinct from its source unit card. Track
    // identity, never the ability's shared CardData ID, because a friendly
    // PocketMon can use the very same ability definition.
    internal static class TrainersEnemyAbilityExecutionGuard
    {
        private sealed class Owner
        {
            internal WeakReference<CharacterState> Unit;
            internal bool WasEnemy;
            internal Owner(CharacterState unit, bool enemy)
            { Unit = new WeakReference<CharacterState>(unit); WasEnemy = enemy; }
        }
        private static readonly ConditionalWeakTable<CardState, Owner> Owners =
            new ConditionalWeakTable<CardState, Owner>();
        private static readonly BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private static readonly MethodInfo AbilityGetter = AccessTools.Method(typeof(CharacterState), "GetUnitAbilityCardState", Type.EmptyTypes);
        private static readonly MethodInfo UiCardGetter = AccessTools.Method(typeof(CardUI), "GetCardState", Type.EmptyTypes);
        private static readonly HashSet<string> AvailabilityNames = new HashSet<string>(StringComparer.Ordinal)
        {
            "CanPlay", "CanPlayCard", "CanBePlayed", "IsPlayable", "IsCardPlayable", "CanActivateUnitAbility", "CanUseUnitAbility",
            "IsUnitAbilityAvailable", "IsUnitAbilityReady", "CanPlayUnitAbility", "CanActivateAbility", "IsAbilityAvailable", "IsAbilityReady"
        };
        private static readonly HashSet<string> PlayNames = new HashSet<string>(StringComparer.Ordinal)
        {
            "PlayCard", "TryPlayCard", "PlayUnitAbility", "TryPlayUnitAbility", "ActivateUnitAbility", "TryActivateUnitAbility",
            "UseUnitAbility", "PlayAbility", "ActivateAbility", "TryActivateAbility"
        };
        private static bool installed, trackingWarning;
        private static int blockedLogs;

        private static void Remember(CharacterState unit, CardState card)
        {
            if (unit == null || unit.IsDestroyed || card == null) return;
            bool enemy = TrainersEnemyAbilityLock.IsEnemy(unit);
            var owner = Owners.GetValue(card, _ => new Owner(unit, enemy));
            owner.Unit.SetTarget(unit);
            owner.WasEnemy = enemy;
        }
        internal static void TrackLiveAbility(CharacterState unit)
        {
            if (unit == null || unit.IsDestroyed || AbilityGetter == null) return;
            try { Remember(unit, AbilityGetter.Invoke(unit, null) as CardState); }
            catch (Exception ex)
            {
                if (trackingWarning) return;
                trackingWarning = true;
                Plugin.Logger.LogWarning("[TrainersEnemyAbilityLock] Ability-state lookup failed: " + ex.GetBaseException().Message);
            }
        }
        private static bool EnemyCard(CardState card)
        {
            if (card == null || !Owners.TryGetValue(card, out var owner)) return false;
            if (!owner.Unit.TryGetTarget(out var unit) || unit == null || unit.IsDestroyed) return owner.WasEnemy;
            return TrainersEnemyAbilityLock.IsEnemy(unit);
        }
        private static void TrackGetterPostfix(CharacterState __instance, CardState __result)
        { Remember(__instance, __result); }

        // Do not replace the CardState with null: native cooldown/tooltip code
        // may still need it. Report at least one turn of cooldown for enemies.
        private static void CooldownPostfix(CharacterState __instance, ref int __result)
        {
            if (!TrainersEnemyAbilityLock.IsEnemy(__instance) || AbilityGetter == null) return;
            try
            {
                if (AbilityGetter.Invoke(__instance, null) is CardState card && card != null)
                    __result = Math.Max(1, __result);
            }
            catch { /* Never break native status rendering. */ }
        }
        private static bool ExplicitAbility(MethodBase method) => method.Name.IndexOf("Ability", StringComparison.OrdinalIgnoreCase) >= 0;
        private static bool IsBlocked(object instance, object[] args, MethodBase method)
        {
            if (instance is CardState ownCard && EnemyCard(ownCard)) return true;
            if (instance is CardUI ownUI && EnemyUI(ownUI)) return true;
            if (ExplicitAbility(method) && instance is CharacterState ownUnit && TrainersEnemyAbilityLock.IsEnemy(ownUnit)) return true;
            if (args == null) return false;
            foreach (object arg in args)
            {
                if (arg is CardState card && EnemyCard(card)) return true;
                if (arg is CardUI ui && EnemyUI(ui)) return true;
            }
            // CharacterState parameters on ordinary spell methods are targets,
            // not casters. Only inspect the explicitly named caster/owner on
            // native ability activation methods, never arbitrary enemy targets.
            if (ExplicitAbility(method))
            {
                var ps = method.GetParameters();
                for (int i = 0; i < Math.Min(ps.Length, args.Length); i++)
                {
                    if (!(args[i] is CharacterState unit)) continue;
                    string name = (ps[i].Name ?? "").ToLowerInvariant();
                    if ((name.Contains("caster") || name.Contains("source") || name.Contains("owner") ||
                         name == "unit" || name == "character" || name == "characterstate") &&
                         TrainersEnemyAbilityLock.IsEnemy(unit)) return true;
                }
            }
            return false;
        }
        private static bool EnemyUI(CardUI ui)
        {
            try { return UiCardGetter != null && EnemyCard(UiCardGetter.Invoke(ui, null) as CardState); }
            catch { return false; }
        }
        private static void LogBlocked(MethodBase method)
        {
            if (blockedLogs++ < 12) Plugin.Logger.LogInfo("[TrainersEnemyAbilityLock] Blocked enemy ability: " + method.DeclaringType?.Name + "." + method.Name);
        }
        private static void AvailabilityPostfix(object __instance, object[] __args, MethodBase __originalMethod, ref bool __result)
        { if (__result && IsBlocked(__instance, __args, __originalMethod)) __result = false; }
        private static bool PlayBoolPrefix(object __instance, object[] __args, MethodBase __originalMethod, ref bool __result)
        {
            if (!IsBlocked(__instance, __args, __originalMethod)) return true;
            __result = false; LogBlocked(__originalMethod); return false;
        }
        private static IEnumerator Empty() { yield break; }
        private static bool PlayRoutinePrefix(object __instance, object[] __args, MethodBase __originalMethod, ref IEnumerator __result)
        {
            if (!IsBlocked(__instance, __args, __originalMethod)) return true;
            __result = Empty(); LogBlocked(__originalMethod); return false;
        }
        private static bool PlayVoidPrefix(object __instance, object[] __args, MethodBase __originalMethod)
        {
            if (!IsBlocked(__instance, __args, __originalMethod)) return true;
            LogBlocked(__originalMethod); return false;
        }
        private static HarmonyMethod Hook(string name) => new HarmonyMethod(typeof(TrainersEnemyAbilityExecutionGuard), name);
        private static bool TryPatch(Harmony harmony, MethodInfo method, string prefix, string postfix)
        {
            try
            {
                harmony.Patch(method, prefix: prefix == null ? null : Hook(prefix), postfix: postfix == null ? null : Hook(postfix));
                Plugin.Logger.LogInfo("[TrainersEnemyAbilityLock] Installed " + method.DeclaringType?.Name + "." + method);
                return true;
            }
            catch (Exception ex)
            {
                Plugin.Logger.LogWarning("[TrainersEnemyAbilityLock] Could not patch " + method.Name + ": " + ex.GetBaseException().Message);
                return false;
            }
        }
        internal static void Install()
        {
            if (installed) return;
            installed = true;
            var harmony = new Harmony(MyPluginInfo.PLUGIN_GUID + ".EnemyAbilityExecution");
            if (AbilityGetter == null || AbilityGetter.ReturnType != typeof(CardState))
            {
                Plugin.Logger.LogWarning("[TrainersEnemyAbilityLock] Native ability-card getter not found; original availability guard remains.");
                return;
            }
            TryPatch(harmony, AbilityGetter, null, nameof(TrackGetterPostfix));
            int cooldowns = 0, checks = 0, plays = 0;
            foreach (var method in typeof(CharacterState).GetMethods(Flags))
            {
                if (method.Name == "GetUnitAbilityCooldown" && method.ReturnType == typeof(int) && !method.IsAbstract && !method.ContainsGenericParameters)
                    if (TryPatch(harmony, method, null, nameof(CooldownPostfix))) cooldowns++;
            }
            var seen = new HashSet<MethodInfo>();
            foreach (var type in new[] { typeof(CharacterState), typeof(CardState), typeof(CardManager), typeof(CardUI) })
            foreach (var method in type.GetMethods(Flags))
            {
                if (!seen.Add(method) || method.IsAbstract || method.ContainsGenericParameters || method.GetParameters().Any(p => p.ParameterType.IsByRef)) continue;
                if (AvailabilityNames.Contains(method.Name) && method.ReturnType == typeof(bool))
                {
                    if (TryPatch(harmony, method, null, nameof(AvailabilityPostfix))) checks++;
                }
                else if (PlayNames.Contains(method.Name))
                {
                    string prefix = method.ReturnType == typeof(bool) ? nameof(PlayBoolPrefix) :
                        method.ReturnType == typeof(IEnumerator) ? nameof(PlayRoutinePrefix) :
                        method.ReturnType == typeof(void) ? nameof(PlayVoidPrefix) : null;
                    if (prefix != null && TryPatch(harmony, method, prefix, null)) plays++;
                }
            }
            Plugin.Logger.LogInfo("[TrainersEnemyAbilityLock] Native ability guard installed: cooldown=" + cooldowns + "; availability=" + checks + "; execution=" + plays);
            if (plays == 0) Plugin.Logger.LogWarning("[TrainersEnemyAbilityLock] No known native execution hook matched; check native card-play signatures if enemy abilities remain clickable.");
        }
    }
}
