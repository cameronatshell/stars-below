# Runtime Flow — 2026-07-15

Snapshot of the **actual** runtime flow as currently implemented (not the aspirational
plan in `Open World Architecture.md`). Captured during an architecture review before
starting content design.

```mermaid
graph TD
    Input["PlayerInput (Send Messages)"] -->|"OnMove / OnJump / OnGrapple / OnRotateL-R"| Player

    subgraph persistent ["Persistent singletons (DontDestroyOnLoad)"]
        Player
        WRM["WorldRotationManager"]
        Cam["ShaftCamera"]
        STM["SceneTransitionManager"]
        SSM["ShaftStreamingManager"]
        OSM["OverworldStreamingManager"]
    end

    Player -->|"Rotate(+/-1)"| WRM
    WRM -.->|"OnRotationStarted / Completed (events)"| Player
    WRM -.->|"polled each frame: GetMovementRight / GetViewForward / GetSmoothRotation / FacingIndex"| Consumers

    subgraph Consumers ["Rotation consumers (poll WRM)"]
        Cam
        Billboard["SpriteBillboard"]
        Grapple["GrappleRope"]
        Walls["ShaftWallController"]
        LCT["LevelChangeTrigger"]
    end

    %% Hard scene transitions
    LCT -->|"EnterDoor -> TransitionTo(scene, spawnId)"| STM
    STM -->|"LoadSceneAsync + fade"| Scenes["Gameplay scene"]
    STM -->|"ResetFacing()"| WRM
    STM -->|"find SpawnPoint, reposition Player"| Player

    %% Overworld streaming
    SB["StreamingBoundary (trigger)"] -->|"PreloadScene(name)"| OSM
    WC["WorldConfig (SO)"] -->|"overworldScenes + bounds"| OSM
    OSM -->|"additive Load/Unload by XZ distance"| Scenes

    %% Shaft streaming
    SE["ShaftEntrance (trigger)"] -->|"EnterShaft(shaftConfig)"| SSM
    SC["ShaftConnection (trigger)"] -->|"EnterShaft(targetShaft)"| SSM
    SSM -->|"per-depth window: Load / Activate / Deactivate / Unload"| CI["ChunkInstantiator"]
    Shaft["ShaftConfig (SO)"] --> SSM
    CI -->|"Authored: Instantiate(prefab)"| Chunk["ChunkInstance root"]
    CI -->|"Procedural: IChunkGenerator.Generate"| Chunk

    %% What chunks provide back to gameplay
    Chunk -->|"Ground-layer colliders"| PD["Player.ProjectDepth (BoxCast)"]
    Chunk -->|"WallPiece self-registers OnEnable"| Walls
    Chunk -->|"GrapplePoint (found via FindObjectsByType)"| Grapple

    PD --- Player
```

## Notes

- **`WorldRotationManager` is the hub** — one write path in (`Player.Rotate`), events +
  per-frame polling out to five consumers.
- **Two independent streaming systems** (`SSM` vertical, `OSM` horizontal) that never talk
  to each other; only `OSM` reads `WorldConfig`.
- **Shafts are activated ad hoc** — `ShaftEntrance` / `ShaftConnection` hand a `ShaftConfig`
  straight to `SSM` (the "direct reference vs. central registry" decision still open).
- **Chunks feed gameplay implicitly** via layer / self-registration / `FindObjectsByType`,
  not via direct wiring — which is why streamed content "just works" without the managers
  knowing about `Player` / `Walls` / `Grapple`.
- Dotted lines = events / polling; solid = direct calls / instantiation.

## Open decisions (see review discussion)

1. Connection model: direct references vs. central `WorldConfig` registry vs. hybrid.
2. Bootstrap scene (or `RuntimeInitializeOnLoadMethod`) to own persistent singletons and
   register the PCG generator, removing the duplicate-cleanup hacks in `SceneTransitionManager`.
3. Author a real vertical slice (`WorldConfig` + one `ShaftConfig` + a couple of chunk
   prefabs) to prove the non-debug path end-to-end.
4. Retire `DebugShaft.cs` (superseded by world streaming).
