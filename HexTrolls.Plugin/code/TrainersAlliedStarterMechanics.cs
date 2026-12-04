using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;

namespace HexTrolls.Plugin.code
{
    public static class TrainersAlliedStarterMechanics
    {
        private const string Fire = "hextrolls.plugin_trainer_type_fire";
        private const string Aura = "hextrolls.plugin_gas_dragon_aura";
        private const string WaxBurst = "hextrolls.plugin_waxor_burst";
        private const string Burnout = "ephemeral";
        private static bool installed;
        private static bool auraWarning;
        private sealed class WaxState { public int Last; public bool Initialized; }
        private static ConditionalWeakTable<CharacterState, WaxState> waxStates = new ConditionalWeakTable<CharacterState, WaxState>();
        public static void Install()
        {
            if (installed) return;
            installed = true;
            var harmony = new Harmony("HexTrolls.Plugin.TrainersAlliedStarterMechanics.v1");
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            try
            {
                var attack = typeof(CharacterState).GetMethods(flags).FirstOrDefault(m => m.Name == "GetAttackDamage" && m.ReturnType == typeof(int) && m.GetParameters().Length == 0);
                if (attack != null)
                    harmony.Patch(attack, postfix: new HarmonyMethod(typeof(TrainersAlliedStarterMechanics), nameof(AddFireAura)) { priority = Priority.First });
                else global::HexTrolls.Plugin.Plugin.Logger.LogWarning("[TrainersAlliedStarters] Fire Aura attack hook missing.");
                int hooks = 0;
                foreach (var method in typeof(CharacterState).GetMethods(flags).Where(m =>
                    (m.Name == "RemoveStatusEffect" || m.Name == "RemoveStatusEffectStacks" || m.Name == "AdjustStatusEffectStacks" || m.Name == "AddStatusEffect" || m.Name == "SetStatusEffectStacks") &&
                    m.GetParameters().Length > 0 && m.GetParameters()[0].ParameterType == typeof(string)))
                {
                    harmony.Patch(method, prefix: new HarmonyMethod(typeof(TrainersAlliedStarterMechanics), nameof(BeforeStatusChange)),
                        postfix: new HarmonyMethod(typeof(TrainersAlliedStarterMechanics), nameof(AfterStatusChange)));
                    ++hooks;
                }
                global::HexTrolls.Plugin.Plugin.Logger.LogInfo("[TrainersAlliedStarters] Fire Aura hook=" + (attack != null) + "; Wax Burst status hooks=" + hooks + ".");
            }
            catch (Exception ex) { global::HexTrolls.Plugin.Plugin.Logger.LogWarning("[TrainersAlliedStarters] Mechanics hook failed: " + ex); }
        }
        private static void AddFireAura(CharacterState __instance, ref int __result)
        {
            try
            {
                if (__instance == null || !__instance.IsAlive || __instance.IsDestroyed || __instance.GetStatusEffectStacks(Fire) <= 0) return;
                var floor = __instance.GetCurrentRoom();
                if (floor == null) return;
                var allies = new List<CharacterState>();
                floor.AddCharactersToList(allies, __instance.GetTeamType());
                int sources = allies.Count(c => c != null && c.IsAlive && !c.IsDestroyed && c.GetStatusEffectStacks(Aura) > 0);
                // This is an aura, not a permanent upgrade. Movement or death immediately removes it.
                if (sources > 0) __result = (int)Math.Min(Int32.MaxValue, (long)__result + 10L * sources);
            }
            catch (Exception ex)
            {
                if (!auraWarning) { auraWarning = true; global::HexTrolls.Plugin.Plugin.Logger.LogWarning("[TrainersAlliedStarters] Fire Aura read: " + ex.Message); }
            }
        }
        private static bool IsWaxor(CharacterState unit) => unit != null && unit.IsAlive && !unit.IsDestroyed && !unit.PreviewMode &&
            unit.GetTeamType() == Team.Type.Monsters && unit.GetStatusEffectStacks(WaxBurst) > 0;
        private static void ObserveWax(CharacterState unit, bool grant)
        {
            if (!IsWaxor(unit) || unit.GetCurrentRoom() == null) return;
            var game = AllGameManagers.Instance;
            var save = game?.GetSaveManager();
            if (save == null || save.PreviewMode || game.GetCombatManager()?.GetIsRunningCombat() != true) return;
            int count = Math.Max(0, unit.GetStatusEffectStacks(Burnout));
            var state = waxStates.GetOrCreateValue(unit);
            bool decreased = state.Initialized && count < state.Last;
            // Update before AddStatusEffect; nested hooks cannot double-award.
            state.Last = count;
            state.Initialized = true;
            if (grant && decreased)
            {
                unit.AddStatusEffect("burst", 1);
                TrainersCustomSfx.Play(43);
                global::HexTrolls.Plugin.Plugin.Logger.LogInfo("[TrainersAlliedStarters] Waxor lost Burnout; gained Burst 1.");
            }
        }
        private static void BeforeStatusChange(CharacterState __instance, object[] __args)
        {
            if (__args != null && __args.Length > 0 && String.Equals(__args[0] as string, Burnout, StringComparison.Ordinal)) ObserveWax(__instance, true);
        }
        private static void AfterStatusChange(CharacterState __instance, object[] __args)
        {
            if (__args != null && __args.Length > 0 && String.Equals(__args[0] as string, Burnout, StringComparison.Ordinal)) ObserveWax(__instance, true);
        }
        internal static void ResetWax() => waxStates = new ConditionalWeakTable<CharacterState, WaxState>();
        // Covers native status ticks that bypass CharacterState's string-based removal APIs.
        internal static void ObserveFloorWax(RoomState floor)
        {
            if (floor == null) return;
            var allies = new List<CharacterState>();
            floor.AddCharactersToList(allies, Team.Type.Monsters);
            foreach (var unit in allies) ObserveWax(unit, true);
        }
    }
    public sealed class TrainersAlliedWaxWatcher : MonoBehaviour
    {
        private bool wasActive;
        private bool warned;
        private void LateUpdate()
        {
            try
            {
                var all = AllGameManagers.Instance;
                var save = all?.GetSaveManager();
                bool active = save != null && !save.PreviewMode && all.GetCombatManager()?.GetIsRunningCombat() == true;
                if (!active)
                {
                    if (wasActive) TrainersAlliedStarterMechanics.ResetWax();
                    wasActive = false; return;
                }
                if (!wasActive) TrainersAlliedStarterMechanics.ResetWax();
                wasActive = true;
                var rooms = all.GetRoomManager();
                if (rooms == null) return;
                for (int i = 0; i < 3; ++i) TrainersAlliedStarterMechanics.ObserveFloorWax(rooms.GetRoom(i));
            }
            catch (Exception ex)
            {
                if (!warned) { warned = true; global::HexTrolls.Plugin.Plugin.Logger.LogWarning("[TrainersAlliedStarters] Wax observer: " + ex); }
            }
        }
    }
}
