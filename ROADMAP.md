# Version 0.2 — Growth & Evolution

## Architecture review and implementation order

Baseline inspected: Unity 6000.3.11f1, built-in rendering, legacy input, IMGUI,
`ColonyGraph` simulation, `MyceliumGrowthController` event-split simulation clock,
`MushroomEntity` growth/health, `ForestTerrain` explicit geometry, one reserved spore
flight, and progressive `MyceliumGrowthRenderer`. Preserve the saved forest scene
and its art. Preserve 0.1.2 local root seeking as well as 0.1/0.1.1 functionality.

Version 0.2 is upcoming and implementation is paused for Git baseline setup.
Existing generated/local directories remain excluded. `main` is stable releases;
`develop` is integration; create one `feature/0.2x-...` branch at a time from
`develop`. Test and commit each coherent phase; integration requires user approval.
Do not merge into `main`, create release tags or push without the required approval.

## Phase gates

Each phase progresses through planned → implemented → automated verification;
manual Editor verification is recorded separately. Never equate implementation
with verified completion. Run meaningful domain and integration checks before
the next phase; retain the existing regression suite with explicit adaptations
for intentional economy/terrain/camera changes.

| Phase | Smallest implementation and affected systems | Verification gate | Status |
| --- | --- | --- | --- |
| 0.2A | Central balance/settings and nutrient ledger; mushroom origin identity; charge accepted growth/spores/seeking, refund cancelled propagation; free passive fruiting | Income by origin/connectivity/death; insufficient funds; invalid targets; reservations/refunds; reset and baseline regression | Planned |
| 0.2B | World extent from terrain, logical forest region, independent horizontal coverage cells; footprint changes on a scheduled simulation tick | Growth/overlap/death/discovery; inaccessible denominator; regional weighting; camera independence | Planned |
| 0.2C | Colony XP/level/SP ledger fed only by first discovery events | Duplicate/reclaimed coverage; excess and multi-level XP; configurable curve; finite-world budget | Planned |
| 0.2D | ScriptableObject evolution definitions/catalog; centralized purchase validation and effect aggregation | Independent automation unlocks; prerequisites; duplicate/invalid/unaffordable purchases; every effect | Planned |
| 0.2E | Central bounded scheduler; reuse existing spore flight and graph/path/renderer; independently toggled automation | Resource starvation/retry; terrain and destination reservations; concurrency; mature connected sources; selection preservation | Planned |
| 0.2F | Central evolution-aware surface sampling; explicit stone profile and tree shelf surface; soil network remains underground | Before/after permissions for manual/passive/automatic propagation; physical landing heights; no unlock-only coverage or duplicate surface XP | Planned |
| 0.2G | Minimal HUD, scrollable evolution panel, toggles, isolated debug grants/coverage overlay; full-world zoom | UI blocks world input/zoom; accurate values; reset; full regression and camera/UI captures | Planned |

## Design requirements and proposed implementation choices

The items below are planning proposals for future implementation, not features
present in the stable baseline. Resolve concrete details during the affected phase.

- One global economy, XP pool, and evolution state per session. No save/load.
- Inspector-editable settings asset holds costs, production, coverage resolution,
  progression curve, and automation timing/profiles. Evolutions are editable assets.
- Existing manual mushroom request costs 10 plus 5 when it also creates a root;
  planting on its existing connected node costs 10. Local seeking costs 5.
- Accepted actions pay/reserve immediately; cancellation or failed completion
  refunds their cost exactly once. Passive fruiting costs zero.
- Mushroom origin persists through reconnection. Automated spores use spore income.
- Coverage uses unique horizontal cells, with a single terrain identity per x;
  obstacles stay in the denominator. Partial world-end cells use their real width.
- Living rendered cap footprint contributes only where its occupied surface is
  colonizable. Dead mushrooms retain placement reservations but lose coverage.
- World/region/coverage/node are separate concepts. Chunks remain future work.
- Tree colonization initially uses an explicit reachable horizontal shelf at the
  trunk base; no vertical canopy traversal or new graph/pathfinding infrastructure.
- Automation starts disabled on purchase, allowing the player to choose spending.
- No enemies, combat, extra biomes/resources, prestige, or planetary simulation.

## Manual Unity Editor checklist (pending)

- Play from the saved scene; inspect HUD and evolution text at normal/small sizes.
- Pan/zoom/Space, grow branches, plant manually, launch and rescue spores.
- Observe passive fruiting and organic root growth during economy operation.
- Purchase each branch, toggle automation independently, watch offscreen expansion.
- Colonize actual stone/tree surfaces after unlock; inspect anchors and footprints.
- Lose a mushroom: current coverage falls, discovered/XP remain; reset while busy.
- Evaluate early pacing, finite-terrain XP budget, clustering and 90–180s growth.
