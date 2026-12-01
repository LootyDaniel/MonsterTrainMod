using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using TrainworksReloaded.Base;
using TrainworksReloaded.Base.Extensions;
using TrainworksReloaded.Core;
using TrainworksReloaded.Core.Interfaces;

namespace HexTrolls.Plugin.code
{
    // A native card keyword, not a status or a second independent card effect.
    public sealed class CardTraitTrainersCascade : CardTraitState
    {
        public override PropDescriptions CreateEditorInspectorDescriptions() => new PropDescriptions();
        public override string GetCardText() => LocalizeTraitKey("hextrolls.plugin_Cascade_CardText");
        public override string GetCardTooltipTitle() => LocalizeTraitKey("hextrolls.plugin_Cascade_TooltipTitle");
        public override string GetCardTooltipText() => LocalizeTraitKey("hextrolls.plugin_Cascade_TooltipText");
    }

    internal static class TrainersCascade
    {
        private static bool installed;
        private static bool warned;
        // Only suppress the creation of our own secondary damage calls. Do not
        // keep global combat state set across coroutine yields or card plays.
        [ThreadStatic] private static bool secondaryCall;

        private sealed class Hit
        {
            internal CharacterState Target;
            internal int Damage;
        }
        private sealed class Chain
        {
            internal RoomState Room;
            internal bool Preview;
            internal readonly List<Hit> Hits = new List<Hit>();
        }

        internal static void Install()
        {
            if (installed) return;
            installed = true;
            try
            {
                const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
                var damage = typeof(CombatManager).GetMethods(flags).FirstOrDefault(m =>
                    m.Name == "ApplyDamageToTarget" && typeof(IEnumerator).IsAssignableFrom(m.ReturnType) &&
                    m.GetParameters().Length >= 3 &&
                    m.GetParameters()[0].ParameterType == typeof(int) &&
                    m.GetParameters()[1].ParameterType == typeof(CharacterState) &&
                    m.GetParameters()[2].ParameterType == typeof(CombatManager.ApplyDamageToTargetParameters));
                if (damage == null)
                    throw new MissingMethodException("CombatManager.ApplyDamageToTarget");
                new Harmony("HexTrolls.Plugin.TrainersCascade.v1").Patch(damage,
                    prefix: new HarmonyMethod(typeof(TrainersCascade), nameof(BeforeDamage)) { priority = Priority.First },
                    postfix: new HarmonyMethod(typeof(TrainersCascade), nameof(AfterDamage)) { priority = Priority.Last });
                Plugin.Logger.LogInfo("[TrainersCascade] Spell damage hook installed.");
            }
            catch (Exception e) { Plugin.Logger.LogError("[TrainersCascade] Install failed: " + e); }
        }

        private static bool Eligible(CharacterState unit, bool preview) =>
            unit != null && unit.IsAlive && !unit.IsDestroyed && unit.PreviewMode == preview &&
            unit.GetTeamType() == Team.Type.Heroes;

        private static void BeforeDamage(int __0, CharacterState __1,
            CombatManager.ApplyDamageToTargetParameters __2, out Chain __state)
        {
            __state = null;
            if (secondaryCall || __0 < 2 || __1 == null || !Eligible(__1, __1.PreviewMode)) return;
            try
            {
                var card = __2.playedCard;
                if (card == null || card.GetCardType() != CardType.Spell ||
                    !card.GetTraitStates().Any(t => t is CardTraitTrainersCascade)) return;
                // Ignore poison, melee, and other non-spell damage even if a
                // source card was passed along by an unrelated trigger.
                if (__2.damageType != Damage.Type.Default &&
                    __2.damageType.ToString().IndexOf("Spell", StringComparison.OrdinalIgnoreCase) < 0) return;
                var room = __1.GetCurrentRoom();
                if (room == null) return;
                var enemies = new List<CharacterState>();
                room.AddCharactersToList(enemies, Team.Type.Heroes);
                enemies = enemies.Where(e => Eligible(e, __1.PreviewMode)).Distinct().ToList();
                int origin = enemies.IndexOf(__1);
                if (origin < 0) return; // Never guess the origin after a death.
                var chain = new Chain { Room = room, Preview = __1.PreviewMode };
                // Independent outward paths, interleaved by distance. Integer
                // division matches Shockwave's floor rounding. No bounce back.
                int amount = __0;
                for (int distance = 1; distance < enemies.Count; ++distance)
                {
                    amount /= 2;
                    if (amount == 0) break;
                    int left = origin - distance, right = origin + distance;
                    if (left < 0 && right >= enemies.Count) break;
                    if (left >= 0) chain.Hits.Add(new Hit { Target = enemies[left], Damage = amount });
                    if (right < enemies.Count) chain.Hits.Add(new Hit { Target = enemies[right], Damage = amount });
                }
                if (chain.Hits.Count > 0) __state = chain;
            }
            catch (Exception e)
            {
                if (!warned) { warned = true; Plugin.Logger.LogWarning("[TrainersCascade] Unable to plan chain: " + e); }
            }
        }

        private static void AfterDamage(CombatManager __instance,
            CombatManager.ApplyDamageToTargetParameters __2, Chain __state, ref IEnumerator __result)
        {
            if (__state != null && __result != null)
                __result = Resolve(__result, __instance, __2, __state);
        }

        private static IEnumerator Resolve(IEnumerator original, CombatManager combat,
            CombatManager.ApplyDamageToTargetParameters parameters, Chain chain)
        {
            // Resolve the original hit normally before any side damage.
            try { while (original.MoveNext()) yield return original.Current; }
            finally { (original as IDisposable)?.Dispose(); }
            foreach (var hit in chain.Hits)
            {
                // Do not hit a dead unit, a moved unit or a unit on another floor.
                if (!Eligible(hit.Target, chain.Preview) || hit.Target.GetCurrentRoom() != chain.Room) continue;
                IEnumerator damage;
                bool previous = secondaryCall;
                try
                {
                    secondaryCall = true;
                    // Preserve native spell attribution, piercing, VFX and damage handling.
                    damage = combat.ApplyDamageToTarget(hit.Damage, hit.Target, parameters);
                }
                finally { secondaryCall = previous; }
                if (damage != null) yield return damage;
            }
        }
    }
}
