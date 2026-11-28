# Changelog

## Unreleased — Version-control setup — 2026-11-28

- Established a local Git repository with stable `main` and integration `develop`.
- Added Unity ignore rules, LF text normalization and binary attributes. Relevant
  assets and `.meta` files stay tracked; caches, builds, logs and secrets stay out.
- Added permanent Git/approval rules and the upcoming 0.2 phase roadmap.
- Configured `origin` to the user-supplied GitHub repository; no push performed.
- Preserved the actual 0.1.2 implementation, including 0.1.1 passive fruiting and
  0.1.2 local root seeking. User selected `v0.1.2` instead of mislabeling it 0.1.1.
- Deferred unverified early 0.2A work to an ignored local backup; no 0.2 gameplay
  implementation is included in the stable baseline.
- Fresh Unity 6000.3.11f1 verification: all 288 baseline checks passed, exit code 0.
  No new manual playtest was performed; see Verification/VERSION-CONTROL-BASELINE.md.

## Upcoming — 0.2: Growth & Evolution

Planned only: nutrients, horizontal current/discovered coverage, geographical
regions, XP/levels/Skill Points, data-driven evolutions, independently controlled
automatic spores/mycelium, terrain permissions, HUD and balancing. Follow phases
0.2A–0.2G in ROADMAP.md after development resumes. No enemies, combat, additional
biomes, separate levels or full save/load are included in this plan.

## 0.1.2 — Local Root Seeking — 2026-11-26

### Added

- Living disconnected mushrooms periodically look for the nearest connected node within a configurable local radius. A validated root visibly grows from the mushroom's existing node toward that target. Graph reachability and isolation-damage cessation occur only when the edge finishes.
- Inspector defaults: 2-unit search radius, 0.7-unit/second growth speed, 1-second scan interval, enabled by default. Multiple mushrooms can seek while the player continues manual growth.
- Duplicate prevention and coordination with manual rescue. Pending manual connections are respected; an incomplete automatic root is cancelled if another path connects the mushroom first, the mushroom dies, the path becomes invalid or the target loses root reachability.
- Applies to both spore-born and passive mushrooms. Seeking never creates new nodes, changes player selection or heals/resurrects mushrooms. Reset clears all seeking state.

### Scope

- This is the user-requested exception allowing short automatic connections between existing nodes. Passive fruiting remains topology-neutral; general automatic mycelium expansion is still outside scope.
- Original manual-only regression scenarios temporarily disable seeking so their isolation rules remain testable. New integration scenarios verify seeking alongside manual rescue, passive fruiting, health decay and reset.

### Verification

- All 288 automated checks pass in Unity 6000.3.11f1: 214 baseline checks and 74 root-seeking checks. No compilation errors or runtime exceptions in the final run; exit code 0.
- Growing-root and connected-mushroom camera captures inspected visually. Manual playtesting of the new root-seeking behaviour remains outstanding.

## 0.1.1 — Passive Fruiting — 2026-11-26

### Added

- Existing fully connected, unoccupied mycelium nodes passively produce a chanterelle when the surface directly above is available. No graph nodes or connections are created.
- Passive mushrooms reuse the existing appearance, growth animation, node association, connectivity, isolation damage and lifecycle. One associated mushroom occupies each node.
- Independently sampled mature size of 40–60% of a manual offspring and growth duration of 90–180 seconds, with staggered initial checks and 5–12-second retries for blocked nodes.
- Inspector controls for enabling fruiting, size and duration ranges, retry intervals and placement tolerance. The default overlap allowance is 15% of the smaller cap's mature width, capped at 25% to prevent excessive clustering.
- Mature-footprint validation against neighbouring mushrooms, surface rocks and pending manual/spore reservations. Existing manual and spore placement rules remain unchanged.
- Play Mode checks and rendered comparisons for passive fruiting, including regression verification of the 0.1 camera, network, manual planting, spores, health and reset behaviour.

### Changed

- Project and existing UI version label updated to 0.1.1. No new UI controls or gameplay systems added.
- Passive fruiting does not change the selected node, tool or inspected mushroom. Reset clears all pending fruiting checks alongside the existing colony state.
- Added a current-patch scope note to AGENTS.md; automatic mycelium expansion remains outside the approved scope.

### Verification

- Unity 6000.3.11f1 compilation and automated Play Mode verification passed: 214 checks, including all 130 baseline checks and 84 passive-fruiting checks. Final run exited with code 0 without compilation errors or runtime exceptions.
- Rendered growing/mature colonies and a manual-versus-passive size comparison inspected visually. A manual real-time playtest of the new 90–180-second fruiting remains outstanding.

## 0.1 — Gameplay-feel prototype — 2026-11-26

- Forest cross-section scene, stationary original chanterelle, surface obstacles, decorative tree roots and bounded orthographic camera.
- Node-based mycelium, progressive organic connection growth, branching and manual mushroom emergence.
- Targeted spores, disconnected offspring, isolation health decay, death and explicit reconnection.
- Three mushroom appearances, minimal tools/status UI, reset and camera refinements.
- Automated verification and user playtests completed for phases A–D.
