using System;
using System.Collections;
using System.Collections.Generic;
using TrainworksReloaded.Core.Interfaces;

namespace HexTrolls.Plugin.code
{
    // Use the same room rearrangement API already used by evolution and fusion.
    // No direct damage or synthetic Shift notification: the native move owns it.
    public sealed class CardEffectTrainersForgeSnailAdvance : CardEffectBase
    {
        public override bool CanApplyInPreviewMode => false;
        public override PropDescriptions CreateEditorInspectorDescriptions() => new PropDescriptions();

        private static bool FindMove(CardEffectParams args, ICoreGameManagers core,
            out RoomState room, out int from, out int to)
        {
            room = null; from = -1; to = -1;
            var unit = args?.selfTarget;
            var save = core?.GetSaveManager();
            if (save == null || save.PreviewMode || unit == null || !unit.IsAlive ||
                unit.IsDestroyed || unit.PreviewMode || unit.GetStatusEffectStacks("rooted") > 0)
                return false;
            room = unit.GetCurrentRoom();
            if (room == null) return false;
            var allies = new List<CharacterState>();
            room.AddCharactersToList(allies, Team.Type.Monsters);
            CharacterState previous = null;
            // The ordered ally list is front-to-back, as used by OverflowClause.
            foreach (var ally in allies)
            {
                if (ally == null || !ally.IsAlive || ally.IsDestroyed) continue;
                if (ReferenceEquals(ally, unit))
                {
                    // Do not displace a rooted ally either.
                    if (previous == null || previous.GetStatusEffectStacks("rooted") > 0) return false;
                    var currentPoint = unit.GetSpawnPoint(false);
                    var nextPoint = previous.GetSpawnPoint(false);
                    if (currentPoint == null || nextPoint == null) return false;
                    from = currentPoint.GetIndexInRoom();
                    to = nextPoint.GetIndexInRoom();
                    return from >= 0 && to >= 0 && Math.Abs(from - to) == 1;
                }
                previous = ally;
            }
            return false;
        }

        public override bool TestEffect(CardEffectState state, CardEffectParams args, ICoreGameManagers core)
            => FindMove(args, core, out _, out _, out _);

        public override IEnumerator ApplyEffect(CardEffectState state, CardEffectParams args,
            ICoreGameManagers core, ISystemManagers systems)
        {
            if (!FindMove(args, core, out var room, out int from, out int to)) yield break;
            try
            {
                room.RearrangeCharacter(Team.Type.Monsters, from, to);
                var point = args.selfTarget.GetSpawnPoint(false);
                Plugin.Logger.LogInfo("[ForgeSnail R18] Resolve move " + from + " -> " + to +
                    "; observed slot=" + (point == null ? -1 : point.GetIndexInRoom()));
            }
            catch (Exception ex)
            {
                Plugin.Logger.LogWarning("[ForgeSnail R18] Resolve movement failed: " + ex);
            }
            yield break;
        }
    }
}
