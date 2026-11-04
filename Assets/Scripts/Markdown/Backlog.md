# Stars Below — Backlog / To-Do

Playstyle refactor (2.5D Fez-style, 3D pipeline) + level tooling.

_Last updated: 2026-07-26 (cleanup & hardening pass)_

---

## 🧹 Cleanup & hardening pass — 2026-07-26

Full read-only inspection of all 121 scripts (3 parallel explore passes). Key finding:
most "unused" POC systems are **intentional placeholders not yet wired to scenes**, NOT
dead code — so the plan is: fix real bugs, delete true dead code, add the missing
rehydration/bootstrap plumbing so the systems actually run. Statuses updated live.

### A. In-editor / decisions needed (USER)
- [x] **Missing `ShaftGenerator` script** (RESOLVED, decision 3): `ShaftGenerator.cs` was deleted, so these are just missing-script components. Cleanup path added — run **`Devolve/Cleanup/Remove Missing Scripts (All Scenes)`** to strip them from all 5 scenes (keeps the GameObjects, just removes the dead component).
- [x] **`DayNightVisuals.cs`** (DONE, decision 4): rewritten for a **3D directional `Light`** (sun color/intensity/arc driven by `TimeService.TimeOfDay01`); no more `Light2D`/URP-2D. Assign a directional light to its `sun` field on a per-scene rig.
- [x] **`SpriteBillboard`** (DONE, decision 5): script deleted; its 6 `village.unity` components become missing → removed by the same **`Remove Missing Scripts (All Scenes)`** menu, leaving the grapple props with a static 3D orientation. (Their sprite visuals → 3D models is later art work.)
- [ ] **USER ACTION:** run `Devolve/Cleanup/Remove Missing Scripts (All Scenes)` once (cleans both ShaftGenerator + SpriteBillboard leftovers).
- [ ] **Wire mannequin onto Player** (decision 1 — you'll do this) + **verify graybox materials** render (decision 2; harden generator to `.mat` assets if magenta).
- [ ] Run `Devolve/Create Gameplay Bootstrap` in a scene so the singletons exist; run `Devolve/Setup Player Combat` (now also adds Inventory/Equipment/Interactor).

### B. Coding — in this pass
- [x] **Save rehydration** (Task 1 — DONE): `Inventory.Clear`; `Vital.SetCurrent`; `CharacterStats` base-attr getters + `SetBaseAttributes`/`SetProgression`; `Equipment.Clear`+`Equipped`; `QuestLog` all-state + objective export/restore; rewrote Stats/Inventory/QuestLog adapters for exact round-trip; added `EquipmentSaveable`; fixed `StatsSaveable` XP bug + `QuestLogSaveable` dead branch; `QuestLog.CompleteObjective` now requires Active.
- [x] **Bug/dead-code batch** (Task 2 — DONE): deleted `DummyTickEnemy`; removed `GrappleRope.wrapCheckRadius`; `Health` unsubscribes in `OnDisable` + broadcasts `PlayerDiedEvent`; `TickEnemy` spends energy only on a landed swing; `DialogueRunner.CurrentLine` guarded; `ShaftConnection` null-guard; Pause/Settings hide-on-resume; `UIManager` polls to bind player panels once the player appears.
- [x] **Bootstrap + wiring** (Task 3 — DONE): new `Devolve/Create Gameplay Bootstrap` builds a `GameplaySystems` object (WorldClock, TickDirector, SaveManager, QuestLog+db, GameStateManager, AudioManager, ReputationSystem, ZoneStateStore, DialogueRunner, CodexService+db); `Devolve/Setup Player Combat` now also adds Inventory/Equipment/Interactor + Inventory/Stats/Equipment saveables (auto-assigns ItemDatabase). NOTE: ReputationSystem has no FactionDatabase field (thresholds only) — nothing to wire.
- [x] **Example scene** (me — DONE): hand-authored `Assets/Scenes/SystemsDemo.unity`. Contains: `GameplaySystems` (all 10 singletons), `EmergentSimDemo` (`CellSimulation` — select it to see liquid/heat gizmos), `AsciiDemo` (`AsciiRenderer` — **F1**), and a perspective camera. In play mode: **B** = Codex reader, **F1** = ASCII grid, **F5/F9** = save/load (add a Player via `Setup Player Combat` for stats/inventory to persist). Sim advances on `TickDirector` ticks (scaled by player activity via `WorldClock`).

NOTE: the "UIFactory.cs compile error" flagged by offline-build subagents was **REAL** (fixed 2026-07-28): `HorizontalWrapMode.Overlap` doesn't exist — it's `Overflow`. This broke `Assembly-CSharp` → `Assembly-CSharp-Editor`, which is why every `Devolve/*` menu vanished AND Burst threw `Failed to resolve assembly 'Assembly-CSharp-Editor'`. Lesson: trust the offline `CS####` output over Cursor's linter when they disagree. (The subagents' *separate* `Unity.InputSystem.ForUI` / StarterAssets "duplicate type" complaints WERE csproj artifacts.)

### C. Coding — deferred (bigger / harder to verify; not in this pass)
- [ ] **PCG runtime streaming** — wire `PaletteChunkGenerator` into `IChunkGenerator`/`ChunkInstantiator` (currently editor-preview only). Larger, hard to verify without play-testing.
- [ ] **`LevelChangeTrigger.PushBack`** always pushes `+X`; make view-relative / away-from-door (matters once door UX ships).
- [ ] **Streaming stack** (`ShaftStreamingManager`/`ShaftEntrance`/`ShaftConnection`) only wired via `DebugShaftStreaming`; failed chunk loads leave permanent null entries in the instance dict (`ChunkInstantiator`/`ShaftStreamingManager`) — fix when streaming is productionized.
- [ ] Save adapters still missing: `CharacterSkills`, `Wallet`, `ReputationSystem`, codex discovery.
- [ ] TMP migration for UI (`UIFactory` legacy `Text`); Devolve menu submenu grouping.

---

## ✅ Done & accepted (this refactor)
- **Camera** → perspective third-person follow camera, still snapping to the 4 world facings via `WorldRotationManager` (`ShaftCamera.cs`).
- **Movement modes** → `Lateral` (single-axis, depth-locked) vs `Free` (planar 2-axis); `MovementModeVolume` flips modes per authored area; default `Lateral` (`Player.cs`, `MovementModeVolume.cs`).
- **Dead-code cleanup** → removed `currentTarget`/`prevFlat` (`GrappleRope`), `cachedPlayerCollider` (`LevelChangeTrigger`). Kept `ChunkState.Loading` (documented lifecycle, not dead).
- **Character visual-swap code** → `Player.cs` drives the Starter Assets animator (`Speed`/`MotionSpeed`/`Grounded`/`Jump`/`FreeFall`), rotates a `visualRoot` to face movement, sprite/billboard removed, attack soft-lock defused with a timer.
- **Level tool** → `PiecePalette` data types, `GrayboxKitGenerator` (`Devolve/Generate Graybox Kit`), `ChunkBuilderWindow` (`Devolve/Chunk Builder`) with grid-snap placement + bake to prefab & `ChunkConfig`.

## 🔧 Open — needs in-editor work (user)
- [ ] **Wire the mannequin onto the Player** (parent `PlayerArmature`, strip its scripts, delete old sprite child + root Animator, assign `Animator` + `Visual Root`). Steps are in chat.
- [ ] **Verify graybox materials render.** Run `Devolve/Generate Graybox Kit`; if pieces are **magenta**, the runtime `new Material` didn't persist into the prefabs → harden generator to save shared `.mat` assets.

## 🛠️ Open — engineering backlog
- [ ] **PCG engine** — replace `ProceduralChunkGenerator` placeholder so procedural strata compose the same `PiecePalette` pieces (shared vocabulary with authored chunks). Respect `IChunkGenerator` conventions (Ground layer, `WallPiece`, `GrapplePoint`, colliders).
- [ ] **`ShaftGenerator` stray reference** — scenes reference `Assembly-CSharp::ShaftGenerator`, which doesn't exist under `Assets/Scripts`. Likely a broken/missing script reference; investigate.
- [ ] **Attack animation** — wire a real attack clip + animation event (`OnAttackFinished`); currently only the timer fallback runs (graybox has no attack state).

## ✨ Minor polish (low priority)
- [ ] Grapple-detach jump doesn't set the `Jump` animator bool (no jump pose when launching off the rope).
- [ ] Remove unused `[SerializeField] wrapCheckRadius` in `GrappleRope` if obsolete.
- [ ] `ChunkBuilderWindow` right-click delete removes the exact picked object — walk up to the direct child of `chunkRoot` instead.
- [ ] `ChunkBuilderWindow` grid snapping is world-space — consider `chunkRoot`-relative snapping.
- [ ] `ShaftCamera` has no wall-collision handling — may clip in tight caverns; add a collision cast if needed.
- [ ] `MovementModeVolume` overlapping-volume / scene-transition-while-inside edge cases — switch to a counter/stack if free-roam zones start nesting.

## 🌟 New work — Qud-inspired systems (drafted 2026-07-25, refine later)

### Movement model / traversal (decided)
- Retain **Fez 90° rotations** for **procedurally generated chunks** (always).
- **Surface of Astra** and (sections of) **authored strata** → **third-person free roam**.
- `MovementModeVolume` already supports Lateral↔Free; PCG chunks default Lateral, authored/surface areas opt into Free.
- **DECIDED: tick model** = continuous SUPERHOT-style **time-dilation** (world moves when you move; player/camera real-time) + **Qud action economy** (discrete ticks, AP ∝ Speed). Day/night **freezes with the world**. Enemies are **script-driven/kinematic** (not dynamic Rigidbodies) so time-scaling works.
- **Phase 1 DONE** — `Assets/Scripts/Time/`: `WorldClock` (activity→TimeScale), `TickDirector` (scaled-time→ticks), `ITickable`, `DummyTickEnemy` (throwaway, safe to delete); `Player.ActivitySpeed` added; `TimeService` rerouted through WorldClock.
- **Phase 2 DONE** — `Assets/Scripts/Combat/`: `IDamageable`/`DamageInfo`/`DamageType`, `Health` (Toughness mitigation, single-fire death), `MeleeAttacker` (overlap-sphere swing, Strength scaling).
- **Phase 3 DONE** — `Assets/Scripts/AI/TickEnemy.cs` (kinematic; Update = world-scaled chase/face, OnTick = Agility energy economy gating attacks); `Player.cs` attack wired to `MeleeAttacker.TryAttack()`; `Editor/CombatTestSetup.cs` → `Devolve/Setup Player Combat` + `Devolve/Spawn Test Enemy`.
- **Scene req:** WorldClock + TickDirector must exist in-scene (drop on a bootstrap GameObject) for the loop to run.
- **Known caveat:** player melee swings along the ROOT forward, but only `visualRoot` rotates → assign the player `MeleeAttacker.Attack Origin` to the visual root, or widen radius for all-around melee. (todo: player-swing-facing)
- **Deferred:** NavMesh/pathfinding — direct steering only for now; 90° rotation complicates baking (likely per-facing/projected nav). (todo: navmesh-pathing)

### Architecture decision (data-driven)
- Adopt Qud's *philosophy* (data-driven, composition over inheritance) but via **Unity-native** means: **ScriptableObject "definitions" + component "parts"**, NOT a bespoke XML/parts VM.
- Shared vocabulary pattern already started with `PiecePalette`.

### Systems to build (POC first, refine later)
- [x] **Character stats / build system** — 6 attributes (Str/Agi/Tou/Int/Wil/Ego), derived HP vital, stat modifiers (Flat/PercentAdd/PercentMultiply, source-tagged), XP/level/skill points, skills w/ attribute gates. _(POC done — `Assets/Scripts/Stats/`, `SkillDefinition` SO)_
- [x] **Quest system** — `QuestDefinition`/`QuestDatabase` SOs + quest IDs, `QuestLog` singleton (states/objectives/events), auto-complete, `Devolve/Generate Placeholder Quests` → 10 quests. _(POC done — `Assets/Scripts/Quests/`, `Assets/Scripts/Data/`)_
- [x] **Inventory + equipment** — `ItemDefinition`/`ItemDatabase` SOs, `ItemInstance`, `Inventory` (stacking, capacity, atomic remove), `Equipment` (equip/unequip → applies `EquippedModifier`s to `CharacterStats` via source-tagged `StatModifier`), `Devolve/Generate Placeholder Items` → 12 items. _(POC done — `Assets/Scripts/Items/`, `Assets/Scripts/Data/`)_
- [x] **UI shell** — POC DONE: `Assets/Scripts/UI/` programmatic uGUI (`UIManager`, `UIFactory`, `UIPanel` + Stats/Journal/Inventory/Equipment/PauseMenu/Settings panels), `Devolve/Create UI Manager`, hotkeys C/J/I/E + Esc-pause via `GameStateManager`. Legacy `Text`/builtin font (TMP-swappable). TODO: real main-menu scene, settings persistence, add Inventory+Equipment to Setup Player Combat.
- [ ] **AI framework + NavMesh tooling** — perception + state machine; nav baking (complicated by 90° rotation — likely per-facing or 2D-projected nav).
- [ ] **Save/load + zone persistence** — serialize player, quests, world state; cache generated zones/chunks to disk (Qud-style).
- [~] **Procedural history / narrative tech** — POC DONE: `Assets/Scripts/Narrative/` deterministic `HistoryGenerator` (contiguous eras, monotonic years, tone-linked figures) + `NameGenerator` + `RumorWeaver` (book excerpts + NPC rumors from real events); `GeneratedHistoryAsset` SO; `Devolve/Generate Sample History`. STILL TODO: wire generated history into quests/books/ruins/gossip in-world.
- [~] **Emergent simulation** — POC DONE: `Assets/Scripts/Sim/` `SimGrid` + `CellSimulation` (ITickable): conservative liquid flow + stable heat diffusion on a double-buffered grid, gizmo-visualized, stepping off `TickDirector`. STILL TODO: gases, fire/combustion, electrical conduction, cooking/reactions, body/limb, reputation.
- [ ] **Layered PCG** — history → region → chunk → piece, composing `PiecePalette`. (Builds on existing chunk pipeline.)
- [ ] **ASCII/console render POC** — optional curiosity; confirm whether the aesthetic is wanted (game is currently 3D).

### Big systems wave (2026-07-26) — all POC DONE
- [x] **Save/load** — `Assets/Scripts/Save/`: `SaveManager` + `ISaveable` + adapters (stats/quests/inventory) + `ZoneStateStore`; F5/F9. Restore partial (needs rehydration setters — tracked).
- [x] **PCG (preview)** — `Assets/Scripts/PCG/PaletteChunkGenerator` composes `PiecePalette`; `Devolve/Generate PCG Chunk (Preview)`. NOT yet wired into `IChunkGenerator`/`ChunkInstantiator` streaming (tracked).
- [x] **Dialogue + Interaction** — `Assets/Scripts/Dialogue/` + `Interaction/`: `DialogueRunner` (Space), `Interactor` (F), samples via `Devolve/Create Sample Dialogue` / `Spawn Sample NPC`.
- [x] **Economy** — `Assets/Scripts/Economy|Loot|Crafting/`: `Wallet`, weighted `LootTable`, atomic `CraftingSystem`; `Devolve/Generate Economy Samples`.
- [x] **Factions + Audio** — `Assets/Scripts/Factions/` + `Audio/`: `ReputationSystem` + `AudioManager`; `Devolve/Generate Faction Samples`.
- [x] **Map + Codex + ASCII** — `Assets/Scripts/Map|Codex|Ascii/`: `Minimap` (M), `CodexService` (B), `AsciiRenderer` (F1); `Devolve/Generate Codex Samples`.
- NOTE: economy agent's offline dotnet-build reported a UIFactory "typo" + Starter Assets "duplicate type". The **UIFactory typo was REAL** (`HorizontalWrapMode.Overlap` → `Overflow`, fixed 2026-07-28 — it was the root cause of the missing `Devolve/*` menus + Burst assembly-resolution error). The Starter Assets "duplicate type" was a false alarm (`StarterAssetsDeployMenu` is a legal `partial` class).

### Likely-missing systems (proposed — see chat)
- [ ] Combat/damage resolution + death/respawn
- [ ] Status effects / conditions (buffs, poison, bleed) — ties to simulation
- [ ] Faction + reputation system
- [ ] Dialogue / conversation system (quest givers, NPCs)
- [ ] Interaction system (talk/use/pick-up/doors — generalize existing triggers)
- [ ] Loot / spawn tables / encounter generation
- [ ] Crafting / tinkering (disassemble → bits → build)
- [ ] Currency / economy
- [ ] Game state & scene-flow manager (menu ↔ game ↔ pause)
- [ ] Audio manager (music/SFX/ambience — tie to TimeService/Tenkoku)
- [ ] Event bus (decoupled system messaging)
- [ ] Map / minimap / cartography
- [ ] Codex / bestiary (narrative payoff)
- [ ] Localization (if narrative-heavy) — later
