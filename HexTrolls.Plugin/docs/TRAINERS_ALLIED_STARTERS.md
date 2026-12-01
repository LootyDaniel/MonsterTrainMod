# Allied starter PocketMon

The Trainer's Roster Protocol converts permanent deck copies of the four matching vanilla starter cards outside combat, independently of the already working Wisp watcher. The initial copy is Level 1 unless it already carries saved progression. The four lines use the same permanent level/EXP storage as other PocketMon, including Trainer Center EXP. They do not enter existing wild encounter/banner pools.

| Native starter | New card | Evolution | Cost/size | F1 base ATK/HP | F2 base ATK/HP |
| --- | --- | --- | --- | --- | --- |
| Bloated Whelp | 061 Gassy Whelp | 062 Gas Dragon | 1/1 | 4/1 | 8/1 |
| Erratic Assistant | 063 Blade Spider | 064 Reaper Spider | 0/1 | 0/1 | 0/1 |
| Queen's Impling | 065 Favored Impling | 066 Royal Imp | 1/1 | 1/1 | 1/1 |
| Dreg | 067 Wax | 068 Waxor | 0/1 | 12/3 | 12/3 |

Each evolves at Level 32. Saved level and shop upgrades, roster marker and EXP markers are retained. Per-level stat growth uses each form's base ATK/HP (Blade/Reaper's Graft is separate from their level bonus). Each replacement has its own Trainers card/character identity and PocketMon subtype. Native subtype keys are copied from the resolved original data into the new character definitions when available. The original vanilla definitions are not altered.

* Gassy Whelp: Indigestion, CD 1; native Sacrifice then 1 damage to enemy units on its floor.
* Gas Dragon: Fire Aura, dynamic +10 Attack per living aura source for friendly Fire Types on the same floor, including itself. No persistent attack upgrades from the aura.
* Blade Spider: native Graft, Scissor Hands, +9 Attack. Reaper Spider: Reaper Blades, +16 Attack/+1 Health and Multistrike 1.
* Favored Impling: Summon, 16 damage to the front enemy. Royal Imp: Summon, two separate room-targeted 16 damage effects.
* Wax: Burnout 2 (native status ID `ephemeral`). Waxor: Burnout 2, Wax Burst, grant Burst 1 for each observed decrease in Burnout while alive; two mechanisms observe actual changes and share a last-count marker to avoid duplicate awards. Does not prevent death at zero Burnout.

Gassy, Gas Dragon, Favored Impling, Royal Imp, Wax and Waxor have Fire Type and matching Damage; both spiders are Plant Type/Damage. All art is a temporary Fire or Plant icon pending original artwork.

## Testing required (no game assemblies available in development environment)

1. Start four runs with Trainer's Roster Protocol and the corresponding allied champion starter cards; verify replacements, levels, subtype interactions, no replacement without the relic, correct count of permanent cards, and preserved card modifications.
2. Test EXP on each form and at a Trainer Center; confirm Level 31 does not evolve, Level 32 evolves once, including units that died/sacrificed in combat. Verify permanent deck and roster ownership after save/load.
3. Verify Indigestion kills the caster and still deals damage, Graft creates correct equipment on death, Royal Imp hits every living enemy in two separate passes (including Damage Shield), and Waxor gains Burst exactly once on each observed Burnout decrease.
4. Check aura with multiple Fire and non-Fire units, multiple Gas Dragons, floor movement, deaths, and forecast/display updates. Check normal attacks and status multipliers.
5. Check Wisp Fuse, other unit evolution, and existing wild spawns for regressions. Roster rewind/reload issue from earlier remains unresolved.

Native starter asset lookup uses actual registered CardData IDs selected from exact English display names or exact normalized asset aliases. Alternate languages or differently named assets may need additional mappings; a diagnostic warning reports unresolved originals. No compilation or in-game verification has been performed.
