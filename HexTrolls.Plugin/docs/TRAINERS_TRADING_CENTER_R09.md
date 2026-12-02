# Trading Center (R09) — source integration and game test checklist

Baseline: TrainersClan_FullProject_Frostout_VFX_R08_ElementalBreath.zip. Existing R08 VFX, artwork, cards, combat and EXP-center rewards are unchanged. This source update adds a registered `TrainersTradingCenter` map node, native-card modal, seeded inventory, trade transaction and compact purple/gold icon in four states. No extra dependencies or PowerShell scripts.

## Map placement

- Uses the existing `MapSection.GetMapNodeDataForBranch` view-level Banner substitution. When Roster Protocol is owned, about one-third of native banner groups (stable hash of run ID, map distance, and original Banner asset name) become Trading Centers; the rest remain Trainer Centers. This is a separate registered node with its own art and description, but **does not add new native route slots**. Shared Banner groups at one distance are consistently substituted across branches. Runs may have fewer or more centers than the expected fraction, including none. Runs already in progress can show different node types on unclaimed banner locations; the shared visit marker protects claimed locations.
- The node uses the existing hidden per-location claim marker on a champion card. Red and Blue act only as storage anchors and are not tradeable. There is no EXP granted on a trade. Existing Trainer Center's `50 × Ring` EXP award is unchanged (the baseline grants EXP to all permanent unit cards, including champions; it does not classify champions as PocketMon).
- Leaving without confirming does not claim the node; reopening generates the same stock. A confirmed trade is one visit, with native map completion delegated to the existing base notification. Gold is unchanged.

## Inventory

The independent cumulative trading pool is configured in `TrainersTradingCenter.cs`. All figures are initial tuning defaults, not balance-tested.

| Ring | Offers | Levels | Newly eligible families (plus earlier rings) |
|---|---:|---:|---|
| 1 | 4 | 1–4 | DragonMoth, Vampirant, Umbrabeak, Snapsaurus, Garhound, Teslasaurus, Frosset |
| 2 | 5 | 3–7 | Manshrimp, BloodWorm, Parriot |
| 3 | 6 | 5–10 | Hyena, Cuttlfish, Chameleon |
| 4 | 6 | 7–15 | Fireary, Leafshrew, Yeti, ForgeSnail |
| 5 | 7 | 10–21 | Jourmancoil, DragonWhelp, ShieldWisp, SpearWisp |
| 6 | 8 | 14–31 | Magmoth, GassyWhelp, BladeSpider |
| 7+ | 8 | 18–40 | Chilload, FavoredImpling, Wax |

One randomly shuffled family per stock slot, with a random level. Existing Celebrate level evolution routes select the appropriate evolved form at the offered level. Gem-only forms (including elemental Whelp branches) are not auto-evolved from level, so their special evolution routes remain meaningful. Sentry Wisp is not offered as stock because it is a fusion result and does not have a catalog Level bonus. Existing player-owned permanent PocketMon are filtered by actual native subtype, not by stock pool. Distinct player copies of the same species are selectable separately. Received cards use the existing current-form stat/Level upgrades, zero carried EXP, and no purchased shop upgrades or assigned roster slot. This matches the capture approach, not historical per-form EXP accumulation; total levels are conserved, not total XP or stat power.

## Interaction and transaction

Two independently scrollable grids, your cards left and trader stock right. Clicking toggles individual cards; displayed totals update immediately. Positive exact equality is required (zero/zero is invalid). Clear and Leave are available. Native deck card prefab is reused for artwork, stats, and card descriptions, with a name/level fallback if native rendering is not available. The trade uses the permanent run deck, not just the six roster slots. Selected entries are revalidated at commit by exact CardState reference, PocketMon subtype, and stored level; unselected cards and their upgrades remain unchanged. Removed roster markers leave with their card, and the HUD refreshes. Newly received cards are unassigned.

The source stages detached CardState instances and updates the permanent deck list directly in one synchronous transaction using the same construction/list approach as the existing capture fallback. It snapshots the deck and champion upgrade list, validates resulting membership and count, adds the visit marker, and saves. In-memory mutations are restored on pre-commit exception. Direct deck mutation avoids partial native add/remove events but is a runtime compatibility risk: native deck caches, event listeners, disk save failure semantics and map completion must be tested. No claim is made that a failed disk write can be undone atomically. There is no separate inspection zoom yet; card faces are visible in the grids.

## Static verification

- New node JSON parsed; registration, factory key and four texture references checked.
- All 27 configured families, their catalog forms, destination cards and Level-stat bonus keys resolve in the baseline active unit JSON. The existing 67-form catalog is preserved.
- Exact-match arithmetic checked against example 3+6+7 = 8+8, mismatch, empty and different-count cases. Stable slot/stock seed inputs and level thresholds checked by source inspection.
- No .NET compiler, game assemblies, or game runtime available in this environment. C# build, Unity UI, node generation, disk save behavior, and native reward completion are **not verified**.
- One preexisting MerchantChampion JSON file could not be parsed by the strict validation pass. It was not edited. This does not affect the new node JSON or verified PocketMon definitions.

## In-game checklist (disposable Trainers run)

1. Build project. Check logs for `TrainersTradingCenter` registration and `[TradingCenter]` lines; confirm both map icons are sized like the existing Center. Confirm vanilla non-Trainers runs are unaffected. Try multiple seeds if a run contains no Trading Centers.
2. Open a trading node. Confirm both sides show actual card faces and independent scrolling, and only PocketMon cards appear on the left (no Red, Blue or allied ordinary units). Verify the level of each displayed card, including duplicates and unslotted cards.
3. Clear selections, try unequal sums in both directions, verify Confirm stays disabled. Try exact equality with different card counts (3, 6, 7 for 8, 8 if these values appear). Confirm a trade: check deck count, the exact removed copies, offered levels, no gold change and no phantom occupied roster slots. Assign a newly received card to a freed roster slot.
4. Leave without trading, then reopen and reload; stock must be identical. After a successful exchange, reopen or reload and check that the node remains claimed and cannot award another trade. Confirm native map progression can continue and no Banner draft opens.
5. Visit later rings and inspect offered evolutions at 16/22/32 thresholds and Gem-only lines. Verify new cards have zero residual EXP and the advertised Level/stats in combat. Check normal EXP and evolution afterward, and existing Trainer Centers still grant their normal reward.
6. Check logs for `[TradingCenter] Trade failed` or native completion/HUD errors. If a compile error occurs, preserve the full compiler diagnostic; if a runtime issue occurs, capture BepInEx log around the node click/confirmation.
