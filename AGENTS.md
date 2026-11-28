# Permanent version-control rules

- Inspect the current branch and working tree before starting development.
- Never develop new features directly on `main`. Stable, verified releases only.
- Use `develop` for integration and phase-specific feature branches created from
  current `develop`; never create all future feature branches in advance.
- Preserve user changes. Never discard uncommitted changes, use destructive Git
  commands, or force-push without explicit user approval.
- Never commit credentials, secrets, generated Unity directories, or local caches.
- Always track relevant Unity `.meta` files with their associated assets.
- Verify changes before committing. Update relevant documentation and changelog
  when completing a phase, and distinguish implementation from manual verification.
- Do not merge unverified feature branches. Merge a verified feature into `develop`
  only after user approval; never merge `develop` into `main` without explicit approval.
- Never create release tags for unverified builds or push without explicit approval.
- Use descriptive conventional commits representing coherent changes.

## Branch plan for version 0.2 (upcoming; implementation paused)

Create only the phase currently authorized, from `develop`:
`feature/0.2a-nutrient-economy`, `feature/0.2b-world-coverage`,
`feature/0.2c-progression`, `feature/0.2d-evolution-system`,
`feature/0.2e-automated-propagation`, `feature/0.2f-terrain-colonization`,
`feature/0.2g-ui-balancing`. These explicit names override the generic `codex/` prefix.
Review, implement, test, document manual checks, review the diff, update docs, commit;
then seek user approval for integration. Prepare `v0.2.0` only after all phases are
integrated, tested and approved. See ROADMAP.md. Do not implement 0.2 during Git setup.

The current stable implementation is 0.1.2, including 0.1.1 and local root seeking.
Historical patch scope follows; future 0.2 requirements supersede it only when
0.2 implementation is authorized to resume.
# Kantarellworld — AGENTS.md

## Current patch scope — 0.1.2: Local Root Seeking

Following 0.1.1, the user explicitly authorized living disconnected mushrooms to grow a short root toward a sufficiently nearby existing connected node. Reuse validated, progressively animated graph edges; grant reachability only after the root completes. Default search radius is 2 world units, growth speed 0.7 units/second, and retry interval 1 second, all Inspector-configurable.

This permits a narrowly scoped automatic connection between two existing nodes. It does not permit automatic node creation or general autonomous network expansion. Respect pending manual connections, prevent duplicates, and cancel incomplete seeking roots if the mushroom dies, the terrain becomes invalid, or the target loses root reachability. Health damage continues until actual connection. Passive fruiting itself still creates no nodes or edges.

## Baseline patch scope — 0.1.1: Passive Fruiting

Version 0.1 is complete and user-playtested. Patch 0.1.1 explicitly permits passive **mushroom fruiting** from existing, fully connected, unoccupied mycelium nodes. Together with the limited root seeking above, this is an explicit exception to the original 0.1 exclusion of passive growth; general passive **mycelium expansion** remains out of scope.

- Reuse mushroom rendering, animation, health and graph reachability. Do not create nodes or graph connections during passive fruiting.
- Default final passive size is 40–60% of a manually planted offspring, with independently varied growth durations of 90–180 seconds. Expose balancing in the Inspector.
- Allow limited configurable cap overlap, reserve mature footprints, respect surface obstacles and accepted manual/spore placement reservations, and periodically retry blocked nodes.
- A node already associated with a mushroom is occupied. Existing marked-dead mushrooms retain their association and reservation until reset, as in 0.1.
- Preserve manual planting, spores, camera controls and existing lifecycle rules. Add no new UI beyond the version label, resources, enemies or progression systems.

The original sections below describe the 0.1 design baseline and remain applicable except for this explicitly authorized patch scope.

## 1. Project vision

Kantarellworld is a 2D side-view strategy/growth game inspired by classic Flash games. The player controls a stationary chanterelle on planet Earth. A mushroom picker has harvested its family, and the surviving chanterelle seeks revenge by covering the planet with its offspring.

The colony is a hive mind originating from the original chanterelle (OG chanterelle). The long-term game may progress from peaceful forest growth to mutations, defensive mechanisms, passive expansion and global domination. Intended eventual session lengths range from minutes to several hours.

**Version 0.1 is a gameplay-feel prototype, not a complete game.** Its purpose is to evaluate camera interaction, underground growth, the visual satisfaction of expansion and the difference between connected and disconnected offspring.

## 2. Confirmed design decisions

- Unity is the game engine; gameplay code is written in C#.
- The game remains 2D side-view throughout its development.
- The original chanterelle is stationary.
- Underground mycelium is both a core gameplay mechanic and a visible, real-time growth effect.
- Use a node-based network for 0.1.
- Two expansion methods: connected mycelium growth and spore propagation.
- Disconnected spore-born mushrooms are generally smaller and take damage while disconnected from the original chanterelle.
- Space recenters the camera on the original chanterelle.
- No resource economy or enemies in 0.1.

## 3. MVP scope — version 0.1

### 3.1 Forest scene

Create a single 2D forest test scene based on the supplied concept mockup. Show both the surface and an underground cross-section at the same time.

| Element | Purpose |
| --- | --- |
| Original chanterelle | Stationary origin of the colony; visually larger than ordinary offspring |
| Offspring | Visible mushrooms growing above ground |
| Soil | Underground space through which mycelium can expand |
| Moss | Visible surface layer |
| Stone | Surface obstacle on which mushrooms cannot initially grow |
| Tree and roots | Environmental objects demonstrating above- and below-ground scale |

Use simple placeholder sprites and shapes where necessary. A stone must block mushroom emergence on its occupied surface. Underground rock obstruction may be supported by the same validation system if underground rocks are placed in the scene. The behaviour of tree roots as blockers, nutrients or symbiotic partners is not established; keep them decorative for 0.1 unless instructed otherwise.

Do not interpret the horizontal screen boundary as the playable world boundary. The test scene must extend beyond the initial camera view so panning and zooming can be evaluated.

### 3.2 Camera

Use an orthographic 2D camera.

- Allow horizontal panning to inspect the forest independently of the original chanterelle.
- Allow zooming in and substantially out to understand the colony's scale relative to its surroundings.
- Pressing Space recenters the camera on the original chanterelle and restores a configurable comfortable inspection zoom.
- Camera movement never moves the original chanterelle or alters the simulation.
- Use configurable zoom limits and pan speed; prevent unreasonable views outside the playable scene.

Suggested prototype inputs: A/D or arrow keys for panning, mouse wheel for zooming, Space for focus. Only Space is a confirmed binding; the others are provisional defaults.

### 3.3 Node-based mycelium network

Represent the underground colony as a graph of nodes and connections (edges). The original chanterelle has a designated root node. Do not require a fixed tile grid or make the visible network look like a grid.

Each node should have a stable identifier and a world-space position. Connections link existing nodes and have a growth state. Mushroom entities reference their associated node. Determine connected status by graph reachability from the original root through completed, valid connections, not by proximity or by an arbitrary per-mushroom flag.

Provisional prototype interaction:

1. Select the mycelium growth tool.
2. Select a connected node as the source, or use the root if no source has been selected.
3. Choose a valid target in soil within a configurable growth distance.
4. Preview the intended connection and reject invalid targets.
5. Animate growth from the source toward the target.
6. Activate the connection once growth completes; allow additional growth from the new connected node.

Allow underground-only nodes as well as nodes associated with surface mushrooms. Provide a simple interaction for emerging at valid surface positions from the connected network. A connected offspring must have a continuous path back to the original chanterelle.

Use the simplest workable implementation for the prototype. Manual intermediate nodes are acceptable for navigating obstacles; automatic pathfinding is not required. Do not create a completed connection through invalid terrain.

### 3.4 Visual growth — primary evaluation target

The player must be able to watch the mycelium grow underground in real time. An instantaneous line appearing between two nodes is not sufficient.

- Reveal each connection progressively from its source to its destination.
- Support branching from existing connected nodes.
- Render organic-looking, slightly curved or irregular paths instead of relying exclusively on straight debug lines.
- Keep mycelium readable against soil and distinguish it from tree roots.
- Make emerging mushrooms visibly grow from small to mature size.
- Keep growth duration, line width, colour and visual variation configurable.
- Ensure the rendered path and the logical connection agree; cosmetic curves must not visibly pass through blocked terrain.

A LineRenderer with progressively revealed polyline points is a suitable initial implementation. The graph remains the source of truth; rendering must not determine connectivity. More sophisticated shaders, procedural branching and animation can be evaluated later, but do not build a rendering framework before the basic interaction feels good.

### 3.5 Spore propagation

Spores provide an alternative expansion mechanism that does not require an already completed underground connection to the target.

Provisional prototype interaction:

1. Select the spore tool.
2. Choose a valid surface target within a configurable range from the original or selected connected mushroom.
3. Display a visible spore travel effect and establish a new mushroom at the target.
4. The new mushroom starts disconnected unless it is explicitly attached to a valid connected network node.
5. While disconnected, the mushroom is generally smaller and gradually loses health.
6. The player may grow the underground network to the spore-born mushroom's node to reconnect it.
7. Once connected, disconnected damage stops and normal growth may resume.

Do not automatically connect mushrooms simply because they are nearby. A completed network connection is required. Spores must not create mushrooms on stones or other invalid surface locations.

Suggested temporary defaults: targeted spores rather than wind simulation; deterministic spawning for valid targets; configurable spore travel speed and disconnected health decay. No resource costs, random failure or complex weather simulation are needed.

### 3.6 Connectivity and health

- The original chanterelle is the root of the network.
- A mushroom is connected if its associated node is reachable from the root via completed connections.
- Disconnected offspring lose health over time; connected offspring do not take disconnection damage.
- At zero health, remove or mark the offspring dead and prevent it from being used as an active propagation source. Preserve the consistency of the underlying graph.
- Reconnection stops disconnection damage. Automatic health recovery is not required for 0.1.
- Display disconnected status clearly through a lightweight visual indicator and/or an inspection panel.

Health exists only to test the consequences of isolation. Do not expand it into a combat or resource system. The original chanterelle is not subject to disconnection damage. Its eventual death rules are not decided.

### 3.7 Minimal UI

Provide only enough UI to test the mechanics:

- Mycelium growth tool selection.
- Spore tool selection.
- Optional selected-mushroom status, health and connection indicator.
- Optional debug counts for connected/disconnected mushrooms and nodes.
- A simple reset/restart mechanism for repeated testing.

No resource bars, currency, skill tree, upgrade shop or production counters are required. If a debug panel is included, keep it separate from eventual player-facing UI.

## 4. Explicitly out of scope for 0.1

- Resource generation, consumption, costs and economy balancing.
- Enemies, wildlife attacks, mushroom pickers and combat.
- Skill trees, perks, mutations, poison and spikes.
- Passive/autonomous spread and idle progression.
- Global maps, continents, procedural world generation and planetary simulation.
- Narrative cutscenes, including the opening mushroom-picking incident.
- Win/loss conditions, campaign progression, save/load and multiplayer.
- Final art, audio and extensive polishing unrelated to visual growth or camera feel.

The prototype should remain freely playable until the player chooses to reset or quit. Do not implement future features merely because they are mentioned in the project vision.

## 5. Technical approach

Follow the existing Unity project structure and installed package versions. If the project is empty, prefer a straightforward structure under `Assets/_Project/`:

```text
Assets/_Project/
  Scenes/
  Scripts/
    Camera/
    Colony/
    Growth/
    Terrain/
    UI/
  Prefabs/
  Art/
  Materials/
  Tests/
```

Suggested responsibilities (names are illustrative, not mandatory):

| Component | Responsibility |
| --- | --- |
| ColonyGraph | Node/edge data and graph operations |
| ColonyConnectivity | Reachability from the original root |
| MyceliumGrowthController | Validate and execute growth requests |
| MyceliumGrowthRenderer | Animate the visible underground network |
| SporePropagationController | Target validation, travel and offspring creation |
| MushroomEntity | Mushroom identity, node reference, health and lifecycle |
| TerrainValidator | Soil and surface placement checks, obstacle validation |
| CameraController2D | Pan, zoom and original-chanterelle focus |
| PrototypeUI | Tool selection and minimal inspection/debug UI |

Engineering rules:

- Separate simulation state from its visual representation.
- Keep domain rules testable independently of MonoBehaviour rendering and input code where practical.
- Recalculate graph connectivity when relevant topology changes, rather than traversing the entire graph every frame.
- Use elapsed time for growth and damage so behaviour is not dependent on frame rate.
- Keep tuning values serialized/configurable; avoid scattered magic numbers.
- Respect the project's existing input system and render pipeline; do not migrate them without a clear need.
- Use 2D physics or explicit terrain queries as appropriate; no 3D gameplay infrastructure is needed.
- Avoid unnecessary dependencies, DOTS/ECS migrations, service layers and speculative abstractions.
- Individual sprites/objects are acceptable at MVP scale. Do not treat them as the future representation of billions of mushrooms.
- Prevent orphaned references, invalid connections, duplicate placement and uncontrolled repeated input.

## 6. Implementation order

### Phase A — Scene and camera

Create the forest test scene, original mushroom, moss/soil cross-section, surface rock and tree with visible roots. Implement horizontal panning, zoom and Space focus.

### Phase B — Network and visual growth

Implement the root, node/edge graph, target validation, animated connected growth, branching and above-ground mushroom emergence. Prioritize a satisfying visual result before adding more systems.

### Phase C — Spores and disconnection

Add spore travel, smaller disconnected offspring, timed health decay, explicit reconnection and lifecycle handling.

### Phase D — Playtest and refinement

Add minimal tool selection/status UI, reset, tune growth/zoom/damage defaults and fix interaction issues. Verify the acceptance criteria. Do not advance to future features without user direction.

Each phase should produce a playable or verifiable increment. Do not change unrelated systems while implementing a phase.

## 7. Acceptance criteria

- [ ] Launch the forest scene with one stationary original chanterelle.
- [ ] The player can simultaneously see the surface and underground cross-section.
- [ ] The player can pan horizontally beyond the starting view and zoom in/out.
- [ ] Space returns the camera to the original chanterelle at a useful inspection zoom.
- [ ] The player can create an underground connection and see it grow progressively.
- [ ] The network can branch and extend through multiple nodes.
- [ ] A new mushroom can emerge from a valid connected network location.
- [ ] The player can use spores to establish a smaller, disconnected mushroom.
- [ ] A disconnected mushroom takes damage over time and dies if left disconnected long enough.
- [ ] Completing a path to the original root reconnects the mushroom and stops disconnection damage.
- [ ] In-progress or invalid edges do not count as completed connectivity.
- [ ] Mushrooms cannot emerge on the surface rock.
- [ ] Mycelium and tree roots are visually distinguishable.
- [ ] Multiple expansion attempts do not consume resources or trigger an economy system.
- [ ] No enemies, combat or skill tree are present.
- [ ] The prototype can be reset and replayed without stale graph or visual state.

Where practical, add Edit Mode tests for graph reachability, incomplete edges, reconnection, terrain validation and health decay. Add Play Mode tests or manual verification for camera and visual growth. Report tests that could not be executed; do not claim a visual playtest or successful Unity run without performing one.

## 8. Agent workflow

1. Inspect the repository, project settings, existing scripts and scene assets before editing.
2. Keep changes scoped to the requested phase and confirmed MVP requirements.
3. Preserve existing user work and unrelated changes. Do not perform destructive Git operations or overwrite user changes.
4. Follow Unity asset conventions; retain `.meta` files and never commit generated folders such as `Library/`, `Temp/`, `Obj/` or local build output.
5. Prefer small, reviewable changes and use existing conventions before introducing new ones.
6. Run available compilation/tests after relevant changes. Clearly report limitations when Unity cannot be executed.
7. Report implemented behaviour, modified files, verification results and remaining issues. Include any deviations or assumptions requiring user approval.
8. Treat provisional controls, tuning values and implementation suggestions as adjustable. Do not turn them into permanent design decisions without approval.

## 9. Definition of success

Version 0.1 succeeds if expanding the colony feels intuitive and visually satisfying, the player can understand the growing network at different zoom levels, and the distinction between safe connected growth and vulnerable spore expansion creates an interesting interaction.

The objective is to find out whether growing a spiteful mushroom colony is enjoyable before building the rest of the game around it.
