# Custom keyword inventory — 2026-11-30

Source: the uploaded Garhound Integrated full project. Status categories and tooltips below are extracted from the archive JSON. No gameplay changes are implied by this document.

## Buffs (6)

- **Bloodstore** — At the end of each turn, restore 5 Health to this unit if it has Bloodstore, then lose 1 stack. Bloodbag consumes all stacks to heal a selected ally 3 Health per stack. (`json/status_effects/TrainersBloodstore.json`)
- **Electric Charge** — Stored electrical energy. While Stealthed, gain 1 at Resolve. Charged Sap spends 1 Electric Charge to apply Sap 2 to a selected enemy on this floor. (`json/status_effects/TrainersElectricCharge.json`)
- **Payback** — Next normal attack gains 50% damage per stack, then consumes all Payback stacks. (`json/status_effects/TrainersFinalizedMechanics.json`)
- **Snap** — Spend one stack when a successful Snap kills an attacker. An attacker with maximum HP below this unit’s current HP is killed, and this unit heals for that attacker’s maximum HP. (`json/status_effects/TrainersFinalizedMechanics.json`)
- **Swift** — Grants Quick while any stacks remain. Lose one stack each turn. (`json/status_effects/TrainersFinalizedMechanics.json`)
- **Tesla Charge** — Resolve: Deal 1 damage per Tesla Charge to all enemies on this floor. Charges are not consumed and reset between battles. (`json/status_effects/TrainersFinalizedMechanics.json`)

## Debuffs (4)

- **Freeze** — Each stack increases incoming direct Attack and Spell damage by 20%. Lose one stack after direct damage and one at end of turn; status damage does not consume stacks. (`json/status_effects/TrainersFinalizedMechanics.json`)
- **Leech** — At end of turn, lose HP equal to stacks, bypassing Armor. The most recent applier heals for actual HP lost; Leech does not decay. (`json/status_effects/TrainersFinalizedMechanics.json`)
- **Mark** — When a unit with mark dies gain 1 [gold] for every stack of mark. Attacker gains 1 [attack] for every stack of mark. (`json/status_effects/Mark.json`)
- **Web** — Reduces Attack by 20% per stack (max 5), Roots the unit, and loses 1 stack after direct Attack/Spell damage and at the end of each turn. (`json/status_effects/TrainersWeb.json`)

## Permanent (28)

- **EXP** — Accumulated EXP. Enemy deaths on this floor grant (Max HP + Attack), shared among living allies. At Level N, spend 10 x N EXP to level up. (`json/status_effects/TrainersEXP.json`)
- **Electric Damage** — Basic attacks from this unit deal Electric Damage. (`json/status_effects/TrainersElementalTypes.json`)
- **Electric Type** — Takes double damage from Shadow Damage. Basic attacks gain Electric Damage. (`json/status_effects/TrainersElementalTypes.json`)
- **Evolve** — Evolves at the end of combat into a great form when Level Stacks are equal to or greater than Evolve Stacks. (`json/status_effects/TrainersEvolve.json`)
- **Fire Damage** — Basic attacks from this unit deal Fire Damage. (`json/status_effects/TrainersElementalTypes.json`)
- **Fire Type** — Takes double damage from Water and Shadow Damage. Basic attacks gain Fire Damage. (`json/status_effects/TrainersElementalTypes.json`)
- **Freeze Breaker** — This unit gets twice the normal bonus from Freeze when it attacks: 40% extra damage per Freeze stack. (`json/status_effects/TrainersFinalizedMechanics.json`)
- **Frost Skin** — Revenge: Apply Frostbite 1 to the attacker. Strike: Apply Frostbite 1 to the attacked enemy. Resolve: Gain Armor 5, then apply Frostbite to all enemies on this floor equal to current Armor divided by 5 (rounded down). (`json/status_effects/TrainersFrostSkin.json`)
- **Ice Damage** — Basic attacks from this unit deal Ice Damage. (`json/status_effects/TrainersElementalTypes.json`)
- **Ice Type** — Takes double damage from Fire and Light Damage. Basic attacks gain Ice Damage. (`json/status_effects/TrainersElementalTypes.json`)
- **Level** — Unit gains a 100% Stat Increase with each stack of Level.  Consumes EXP equal to 10 x Level, to increase Level by 1 permanently. Siphon: Gain shared EXP when an enemy dies on this floor. (`json/status_effects/TrainersLevel.json`)
- **Light Damage** — Basic attacks from this unit deal Light Damage. (`json/status_effects/TrainersElementalTypes.json`)
- **Light Type** — Takes double damage from Plant and Normal Damage. Basic attacks gain Light Damage. (`json/status_effects/TrainersElementalTypes.json`)
- **Mercenary** — Hired mercenary. Cannot receive shop upgrades. (`json/status_effects/Mercenary.json`)
- **Moonrend** — During New Moon, Strike: Deal additional damage equal to Moonrend to a Marked enemy. (`json/clan/LunarmancerKeywords.json`)
- **Moonshock** — During Full Moon, gain Shockwave. Strike: Apply Pyregel equal to Moonshock. (`json/clan/LunarmancerKeywords.json`)
- **Normal Damage** — Basic attacks from this unit deal Normal Damage. (`json/status_effects/TrainersElementalTypes.json`)
- **Normal Type** — Takes double damage from Electric Damage. Basic attacks gain Normal Damage. (`json/status_effects/TrainersElementalTypes.json`)
- **Plant Damage** — Basic attacks from this unit deal Plant Damage. (`json/status_effects/TrainersElementalTypes.json`)
- **Plant Type** — Takes double damage from Fire and Ice Damage. Basic attacks gain Plant Damage. (`json/status_effects/TrainersElementalTypes.json`)
- **Roster Slot** — This PocketMon is assigned to a Trainers roster slot. The stack count is its slot number. (`json/status_effects/TrainersRosterSlot.json`)
- **Shadow Damage** — Basic attacks from this unit deal Shadow Damage. (`json/status_effects/TrainersElementalTypes.json`)
- **Shadow Type** — Takes double damage from Water and Light Damage. Basic attacks gain Shadow Damage. (`json/status_effects/TrainersElementalTypes.json`)
- **Shadow Walker** — While Stealthed, this unit deals 20% more direct damage with its attacks and Burst. (`json/status_effects/TrainersFinalizedMechanics.json`)
- **Shockwave** — When this unit deals combat damage to a unit, deal 50% of that damage to the unit behind it, repeating and halving down the line. (`json/status_effects/Shockwave.json`)
- **Stoneform** — Once per deployment, after surviving damage below 20% maximum HP, gain Armor 5 per current Level and Root for the rest of this deployment. (`json/status_effects/TrainersFinalizedMechanics.json`)
- **Water Damage** — Basic attacks from this unit deal Water Damage. (`json/status_effects/TrainersElementalTypes.json`)
- **Water Type** — Takes double damage from Ice, Electric, and Plant Damage. Basic attacks gain Water Damage. (`json/status_effects/TrainersElementalTypes.json`)

## Hidden status (1)

- **Enemy Ability Guard** — Internal status. (`json/status_effects/TrainersEnemyAbilityLock.json`)

## Registered triggers (2)

- **Marked** — Triggers when a unit recieves Mark. (`json/triggers/MarkedTrigger.json`)
- **Profit** — Triggers when you gain gold. (`json/triggers/ProfitTrigger.json`)

## Additional mechanics discussed in this chat

These are not separate registered statuses or character trigger types in the extracted JSON.

- Quantity — native card trait with a tooltip and live remaining-use count; limited card uses across the run. Only Health Potion (3), Greater Health Potion (2), and Elite Health Potion (1) have it; traps do not. Runtime: `code/QuantityRuntime.cs`; registration: `json/spells/HealingPotion.json`.
- Capture — capture card effect (`code/CardEffectTrainersCapturePocketMon.cs`).
- Adaptive Element — elemental adaptation mechanic.
- Fly — activated movement ability.
- Floor Entry — effects on entering a floor.
- Siphon — shared EXP on enemy death, documented in the Level tooltip.

Burning Fly was discussed as a legacy mechanic; this inventory does not classify it as an active standalone registered keyword.

## Packaging note

All original archive entries are preserved. Only this reference document has been added. No graphics, animation sheets, data, or code were changed.
