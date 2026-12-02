# Trainers R09 — Shadow Ball, Capture Capsule and custom SFX

Base: TrainersClan_FullProject_Frostout_VFX_R08_ElementalBreath.zip.

## VFX
- Vampant, Vampirant, Vamprincant, Shadebeak, Shadowbeak and Umbrabeak (12 character records with wild variants): replace the native Echowright projectile and Ethereal Seelie impact with the same custom Shadow Ball. Dark core, violet plasma shell, wispy trail and violet impact ring. The existing direct-attack damage coroutine invokes the cosmetic effect before normal damage; stationary ranged movement is unchanged. The trajectory uses world renderer bounds, not an exact mouth attachment. The animation lasts about 0.38 seconds. A native default effect, if the game supplies one for an empty slot, is not explicitly suppressed.
- All four Capture Capsule cards: a spinning gold/steel capsule travels toward the selected enemy, then gold concentric capture rings and motes collapse inward. The Master version has a slightly larger ring. The existing permanent-deck insertion, Level copy and silent despawn remain in place; after the approximately 0.67-second animation, target eligibility is rechecked before removal. A failed validation rolls back the added card using existing logic. No preview/invalid-target playback.
- DragonMoth and Wisp VFX/animation references remain exactly as R08. Existing elemental dragon entry sweeps remain unchanged (only a shared bounds helper's visibility changed). No custom death VFX added.

## SFX
13 original synthesized mono 32-kHz PCM16 WAV files are embedded as resources by the existing project build. Runtime loads and caches clips, plays them through transient nonspatial Unity AudioSources. No external asset bundle or external audio loader. These use Unity AudioSource volume, so the game-specific SFX slider integration is not verified.
- Shield Wisp: guarded metallic resonance; Spear Wisp: bright spear-ring and swish; Sentry Wisp: larger bass impact and layered metallic chord. Shield/Spear native spawn triggers. Sentry has a spawn fallback and an explicit success cue after both fusion component removals, deduplicated per character.
- Gassy Whelp (061) and Gas Dragon (062): separate summon, attack, death cues (higher raspy sputters versus lower heavy exhaust). Native on_spawn/on_attacking/on_death triggers; no added damage or status effects.
- Shadebeak, Shadowbeak, Umbrabeak: wing rustle and increasingly deeper shadow calls on summon, including wild forms.
- Capture Capsule: throw swish, metallic latch, rising capture chime. One shared clip for all four variants.

## Validation and test priorities
- Static comparison: all original character properties preserved except two native effect slots removed on 12 shadow records and new cosmetic trigger references. All original non-character JSON lists preserved. 12 unique native sound effect/trigger definitions, 15 character trigger references, 13 validated WAV files.
- Original registered attack/cast art, approved native VFX, and previous R08 behavior are retained. No PowerShell scripts.
- No Unity/Monster Train 2 runtime or .NET compiler is installed here. Build and in-game testing are still required. In particular confirm the game's direct-attack coroutine is invoked before visual hit resolution, world-space sorting and mouth alignment, that native fallback projectiles do not appear, and that audio plays through the current Unity audio configuration. Confirm native death trigger playback even for status or sacrifice deaths. Test shield + spear -> sentry fusion and all four capture variants.
