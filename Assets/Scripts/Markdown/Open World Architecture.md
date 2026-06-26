---
name: Open World Architecture
overview: A phased architectural plan to transform the current scene-replacement system into an open world with seamless overworld streaming and vertically-streamed shaft systems supporting tens of thousands of z-levels, while preserving all existing gameplay (rotation, grapple, depth-snapping).
todos:
  - id: phase-1-data-model
    content: "Phase 1: Create ChunkConfig, ShaftConfig, WorldConfig ScriptableObjects and ChunkAuthoring MonoBehaviour"
    status: completed
  - id: phase-2-chunk-lifecycle
    content: "Phase 2: Build ChunkInstance and ChunkInstantiator -- the load/position/track/destroy mechanics"
    status: completed
  - id: phase-3-shaft-streaming
    content: "Phase 3: Build ShaftStreamingManager -- vertical chunk streaming around player Y position"
    status: completed
  - id: phase-4-overworld-streaming
    content: "Phase 4: Build OverworldStreamingManager and StreamingBoundary -- additive scene loading for surface areas"
    status: completed
  - id: phase-5-integration
    content: "Phase 5: Build ShaftEntrance and ShaftConnection -- connect overworld and shaft streaming systems"
    status: completed
  - id: phase-6-pcg
    content: "Phase 6 (future): IChunkGenerator interface and ProceduralChunkGenerator for seeded cave generation"
    status: completed
isProject: false
---

# Open World Shaft Streaming Architecture

## Current State

13 scripts, 3 scenes (`wastes`, `forest`, `village`). The game uses full scene replacement via `SceneTransitionManager.TransitionTo()` with fade-to-black. Persistent singletons (`Player`, `WorldRotationManager`, `ShaftCamera`, `SceneTransitionManager`) live in DontDestroyOnLoad. A `DebugShaft` generates test geometry -- no real level content exists yet, which means we can build the right foundation before content creation begins.

Key design insight from the existing code: `WallPiece` already uses a self-registering pattern (`OnEnable`/`OnDisable` adds/removes from a static list). This means walls spawned by chunk instantiation will automatically register with `ShaftWallController`. Similarly, `GrappleRope` uses `FindObjectsByType<GrapplePoint>()` at grapple time, so grapple points in active chunks are found naturally. **Most existing gameplay code does not need to change.**

---

## Architecture Overview

Two independent streaming systems, unified by a world graph:

```mermaid
graph TD
    subgraph persistent [DontDestroyOnLoad]
        Player
        WorldRotationManager
        ShaftCamera
        SceneTransitionManager
    end

    subgraph overworldStreaming [Overworld Streaming]
        OverworldStreamingManager --> WastesScene["Wastes Scene"]
        OverworldStreamingManager --> ForestScene["Forest Scene"]
        OverworldStreamingManager --> VillageScene["Village Scene"]
        OverworldStreamingManager --> MoreScenes["more scenes..."]
    end

    subgraph shaftStreaming [Shaft Streaming]
        ShaftStreamingManager --> ChunkN2["Chunk N-2 buffer"]
        ShaftStreamingManager --> ChunkN1["Chunk N-1 active"]
        ShaftStreamingManager --> ChunkN["Chunk N player here"]
        ShaftStreamingManager --> ChunkN1b["Chunk N+1 active"]
        ShaftStreamingManager --> ChunkN2b["Chunk N+2 buffer"]
    end

    WorldConfig --> OverworldStreamingManager
    WorldConfig --> ShaftStreamingManager
    ShaftEntrance -->|"surface to shaft"| ShaftStreamingManager
    VillageScene --> ShaftEntrance
```

---

## Phase 1: Chunk Data Model

**Goal**: Define what a chunk *is* before building anything that loads one. Pure data, no runtime streaming.

### New files

- `**Data/ChunkConfig.cs`** -- ScriptableObject. One per chunk. Holds:
  - `string chunkId` (unique within a shaft)
  - `int depthStart`, `int depthEnd` (vertical range in world units)
  - `ChunkType type` enum: `Authored`, `Procedural`
  - `GameObject prefab` (for authored chunks -- the prefab containing platforms, walls, grapple points)
  - `int seed` (for procedural chunks, future use)
  - `string[] connections` (IDs of shafts this chunk connects to, with the depth at which the connection occurs)
- `**Data/ShaftConfig.cs`** -- ScriptableObject. One per shaft. Holds:
  - `string shaftId` (e.g. `"village_main"`, `"wastes_cave_01"`)
  - `float shaftWidth` (half-extent, currently 15 from DebugShaft)
  - `Vector3 worldOrigin` (where depth 0 of this shaft sits in world space)
  - `List<ChunkConfig> chunks` (ordered by depth)
  - `string biome` / visual theme metadata
- `**Data/WorldConfig.cs**` -- ScriptableObject. Singleton. The graph:
  - `List<ShaftConfig> shafts`
  - `List<OverworldSceneEntry> overworldScenes` (scene name, world-space bounds, neighbor list)
  - `List<ShaftConnection> connections` (shaft A at depth X connects to shaft B at depth Y)
- `**ChunkAuthoring.cs**` -- MonoBehaviour placed on chunk prefab roots. Mirrors `ChunkConfig` metadata so designers can set chunk bounds, connections, etc. directly on the prefab. An editor script can sync this to the ScriptableObject.

### Chunk prefab conventions

A chunk prefab is a normal GameObject hierarchy containing:

- Cubes/meshes on the `Ground` layer (for `Player.ProjectDepth()` BoxCasts)
- `WallPiece` components with `Direction` set (for `ShaftWallController`)
- `GrapplePoint` components on grapple targets
- `LevelChangeTrigger` if the chunk has a door to an overworld scene or another shaft
- The prefab's local origin is its top -- depth 0 of the chunk. The `ChunkInstantiator` offsets it by `depthStart` from the shaft's world origin.

### What this replaces

- Nothing yet. This is additive. `DebugShaft` continues to work for testing.

---

## Phase 2: Chunk Lifecycle

**Goal**: Build the bridge between data and live GameObjects. Load a chunk, position it, track it, destroy it. No streaming intelligence yet -- just the mechanics.

### New files

- `**Runtime/ChunkInstance.cs`** -- Lightweight runtime handle:
  - Ref to the source `ChunkConfig`
  - Ref to the instantiated root `GameObject`
  - `ChunkState` enum: `Unloaded`, `Loading`, `Ready`, `Active`, `Unloading`
  - `Activate()` / `Deactivate()` / `Destroy()`
- `**Runtime/ChunkInstantiator.cs`** -- Static utility:
  - `ChunkInstance Load(ChunkConfig config, ShaftConfig shaft)`: Instantiates the prefab, positions it at `shaft.worldOrigin + Vector3.down * config.depthStart`, returns a `ChunkInstance`
  - Handles authored (prefab) chunks. Procedural chunks will add an `IChunkGenerator` path later.

### Testing milestone

Create 3-4 small chunk prefabs by hand (platforms, walls, grapple points). Write a test MonoBehaviour that calls `ChunkInstantiator.Load()` for several chunks at staggered depths. Verify:

- Platforms appear at correct depths
- `WallPiece` registration works (walls hide/show on rotation)
- `GrapplePoint` targeting works
- `Player.ProjectDepth()` snaps to chunk platforms
- Walking/falling between chunks is seamless (no physics gaps)

---

## Phase 3: Shaft Streaming Manager

**Goal**: The core vertical streaming loop. The player descends, chunks load ahead of them, chunks behind them unload.

### New files

- `**Runtime/ShaftStreamingManager.cs`** -- MonoBehaviour, singleton (DontDestroyOnLoad):
  - Holds ref to the active `ShaftConfig`
  - Configurable `activeRadius` (how many chunks above/below player are fully active) and `bufferRadius` (how many extra are loaded but inactive)
  - Every N frames, compares player Y to chunk depth ranges
  - Moves chunks through the state machine:

```mermaid
graph LR
    Unloaded -->|"player approaches"| Loading
    Loading -->|"prefab instantiated"| Ready
    Ready -->|"within activeRadius"| Active
    Active -->|"outside activeRadius"| Ready
    Ready -->|"outside bufferRadius"| Unloading
    Unloading -->|"destroyed"| Unloaded
```

- Uses `ChunkInstantiator` to load, `ChunkInstance` to track state
- Async-friendly: `Instantiate` can be spread across frames if needed (but Unity prefab instantiation is synchronous, so the real async gain comes in Phase 6 with PCG)

### Interaction with existing systems

- `ShaftWallController`: No changes needed. `WallPiece.OnEnable/OnDisable` handles registration as chunks activate/deactivate.
- `Player.ProjectDepth()`: No changes. BoxCasts hit whatever colliders are active.
- `GrappleRope`: No changes. `FindObjectsByType<GrapplePoint>()` finds points in active chunks. (May optimize to spatial query later if perf is an issue with many active points.)
- `ShaftCamera`: No changes. Follows player.

### What this replaces

- `DebugShaft.cs` becomes obsolete. The streaming manager with real chunk prefabs replaces the debug cube.

---

## Phase 4: Overworld Scene Streaming

**Goal**: Replace scene-swapping for overworld transitions with additive scene loading. Walking from Wastes to Forest is seamless.

### New files

- `**Runtime/OverworldStreamingManager.cs`** -- MonoBehaviour, singleton (DontDestroyOnLoad):
  - Reads `WorldConfig.overworldScenes` for scene names and their world-space bounds
  - Tracks player XZ position
  - Loads scenes additively via `SceneManager.LoadSceneAsync(name, LoadSceneMode.Additive)` when player is within load radius
  - Unloads via `SceneManager.UnloadSceneAsync(name)` when player is outside unload radius
  - Each scene must be authored at its correct world-space position (e.g., Village at origin, Wastes at X=200, Forest at X=-150) rather than all starting at local origin
- `**StreamingBoundary.cs`** -- MonoBehaviour, placed at scene edges:
  - Trigger collider that notifies `OverworldStreamingManager` to preload a specific neighboring scene
  - Provides early loading so the scene is ready before the player crosses the boundary

### Changes to existing files

- `**SceneTransitionManager.cs**`: Preserved as-is for **hard transitions** (entering a building, cutscene teleport, game over → respawn). The fade-to-black flow remains valuable for non-seamless transitions.
- `**LevelChangeTrigger.cs`**: Still used for doors and building entrances. Its `EnterDoor()` method still calls `SceneTransitionManager.TransitionTo()`. No changes needed.
- Overworld scenes (`wastes.unity`, `forest.unity`, `village.unity`): Need to be re-authored so their geometry is placed at world-space coordinates rather than local origin. This is a content task, not a code task.

---

## Phase 5: Shaft-Overworld Integration

**Goal**: Connect the two streaming systems. The player walks on the surface, reaches a shaft entrance, descends into the vertically-streamed shaft, and can eventually emerge from a different shaft in a different overworld scene.

### New files

- `**ShaftEntrance.cs`** -- MonoBehaviour placed in overworld scenes at the mouth of a shaft:
  - References a `ShaftConfig`
  - When the player enters (trigger collider or walk-over), tells `ShaftStreamingManager` to activate with that shaft config
  - Handles the transition: optionally fades, loads initial chunks, positions player at depth 0 of the shaft
  - Reverse: when the player ascends past depth 0, deactivates shaft streaming and returns them to the overworld
- `**ShaftConnection.cs`** -- Data + runtime for inter-shaft tunnels:
  - A connection is a pair: (shaftA, depthA) <-> (shaftB, depthB)
  - When the player reaches a connection point in shaft A, `ShaftStreamingManager` swaps to shaft B's config and repositions to depthB
  - Can be a hard transition (fade) or seamless depending on whether the shafts share geometry at the junction

### The shaft graph at runtime

```mermaid
graph LR
    VillageOverworld["Village overworld"] -->|"ShaftEntrance"| VillageShaft["Village Main Shaft, depth 0-99999"]
    WastesOverworld["Wastes overworld"] -->|"ShaftEntrance"| WastesCave["Wastes Cave, depth 0-500"]
    ForestOverworld["Forest overworld"] -->|"ShaftEntrance"| ForestCave["Forest Cave, depth 0-800"]
    WastesCave -->|"ShaftConnection, depth 500 to 200"| VillageShaft
    ForestCave -->|"ShaftConnection, depth 800 to 450"| VillageShaft
```

---

## Phase 6: PCG Chunk Generation (Future)

**Goal**: Not implemented now, but the architecture must support it. The seam where PCG plugs in is the `ChunkConfig.type == Procedural` path in `ChunkInstantiator`.

- `**IChunkGenerator`** interface: `GameObject Generate(ChunkConfig config, ShaftConfig shaft)`
- Implementations take a seed + depth + shaft parameters and produce a GameObject hierarchy matching the chunk prefab conventions (Ground layer, WallPieces, GrapplePoints, etc.)
- `ChunkInstantiator` calls the generator instead of `Instantiate(prefab)` for procedural chunks
- Generation can be spread across frames (coroutine or Job System) since the buffer radius gives us lead time

---

## Implementation Order and Dependencies

```mermaid
graph TD
    P1["Phase 1: Data Model"] --> P2["Phase 2: Chunk Lifecycle"]
    P2 --> P3["Phase 3: Shaft Streaming"]
    P1 --> P4["Phase 4: Overworld Streaming"]
    P3 --> P5["Phase 5: Integration"]
    P4 --> P5
    P5 --> P6["Phase 6: PCG"]
```

Phases 3 and 4 are **independent** -- they can be built in either order or in parallel. Phase 5 requires both. Phase 6 is purely additive and can happen anytime after Phase 2.

---

## What Does NOT Change

These files require no modifications across any phase:

- [Player.cs](c:\projects\devolve\Assets\Scripts\Player.cs) -- depth-snapping, rotation, grapple all work against whatever colliders are present
- [WorldRotationManager.cs](c:\projects\devolve\Assets\Scripts\WorldRotationManager.cs) -- pure angle math, globally applicable
- [ShaftCamera.cs](c:\projects\devolve\Assets\Scripts\ShaftCamera.cs) -- follows the player, scale-independent
- [GrappleRope.cs](c:\projects\devolve\Assets\Scripts\GrappleRope.cs) -- finds targets dynamically, rotation-aware
- [GrapplePoint.cs](c:\projects\devolve\Assets\Scripts\GrapplePoint.cs) -- passive marker
- [WallPiece.cs](c:\projects\devolve\Assets\Scripts\WallPiece.cs) -- self-registering, chunk-friendly by design
- [ShaftWallController.cs](c:\projects\devolve\Assets\Scripts\ShaftWallController.cs) -- reads `WallPiece.All`, works regardless of how walls are spawned
- [SpriteBillboard.cs](c:\projects\devolve\Assets\Scripts\SpriteBillboard.cs) -- rotation-relative
- [TileGround.cs](c:\projects\devolve\Assets\Scripts\TileGround.cs) -- local utility

## Estimated New File Count

- Phase 1: 4 files (ChunkConfig, ShaftConfig, WorldConfig, ChunkAuthoring)
- Phase 2: 2 files (ChunkInstance, ChunkInstantiator)
- Phase 3: 1 file (ShaftStreamingManager)
- Phase 4: 2 files (OverworldStreamingManager, StreamingBoundary)
- Phase 5: 2 files (ShaftEntrance, ShaftConnection)
- Phase 6: 2 files (IChunkGenerator, ProceduralChunkGenerator)

Total: ~13 new files across all phases. The codebase roughly doubles from 13 to 26 files.