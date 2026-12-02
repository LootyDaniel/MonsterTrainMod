# Trainers R08 — classified attacks and floor-entry dragon breaths

Base: TrainersClan_FullProject_Frostout_VFX_R07_DirectReferences.zip. All 68 standard units confirmed (38 melee, 30 ranged); 36 wild variants inherit their parent styles (12 melee, 24 ranged).

- 50 melee records: `attack_teleports_to_defender: true`, no projectile assignment.
- 54 ranged records: `attack_teleports_to_defender: false`, a catalog-verified native projectile reference.
- All creature and champion custom death VFX assignments removed; game defaults may still play. No selected Pyre/Hot Head prefab paths. Spike of Proscription's old Pyrespike visual also removed; gameplay unchanged.
- Seven elemental dragon floor-entry effects use a new procedural, sprite-packet sweep from the caster toward the enemy row, with fire tongues, frost shards, electric arcs, water ribbons, leaves, shadow clouds, and light stars. The source effect invokes the sweep on the existing floor-entry dispatch, not normal attacks. Normal damage and status logic is preserved. The sweep adds approximately 0.59 seconds of visual time before the existing damage; if there is no visible caster/target it skips safely. Mouth position is estimated from render bounds, not a dedicated mouth bone.
- Old native target/caster floor-entry effects removed to prevent double-playing the sweep. Water cleanse and flight VFX remain independent.
- No custom Unity prefab bundle is required; procedural sprite textures are generated in code. Native projectile appearances and world-space sorting/alignment need game testing.
- Champions' attack style was not reviewed, so non-death champion combat settings remain unchanged.
- Direct Trainworks reference registration preserved; old disabled runtime watcher removed. R06 HUD lifecycle fixes preserved.

## Validation
Confirmed 104 creature movement/projectile records, 7 dragon effects, 33 native VFX definitions, 1221 unique review field decisions. JSON and referenced IDs statically validated. Unity/Monster Train 2 and .NET build toolchain are unavailable in this environment; compilation and in-game playback are NOT verified.

For testing, build the project as before, deploy one of each dragon to a floor with enemies and then Fly to another occupied floor. Verify normal attacks remain stationary/projectile-based; inspect sweep origin, row coverage, rendering and status/damage. Verify one melee unit from each family still moves forward and does not launch a projectile.
