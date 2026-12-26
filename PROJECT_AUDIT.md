# LIFE: EVERY SECOND — Complete Project Audit

**Audit Date:** 2026-12-26  
**Repository:** `e:\game\LifeEverySecond`  
**Git Base Commit:** `8eaf50e` (backup branch preserved: `backup/pre-overhaul-2026-12-26`)  
**Phase 1 Baseline Commit:** `7715bb3`  
**Phase 2 Baseline Commit:** `6516edc`  
**Phase 3 Status:** Procedural/spatial audio (`AudioManager`), persistent graphics/display/audio settings (`GameSettingsData`), wet-road rain sheen, drifting cloud layer, crosswalks/signs/playground, facial details & elderly walking cane implemented & verified via standalone tests (`79 passed, 0 failed`, `102` unique GUIDs, `0` missing, `0` duplicates).  
**Recorded Editor Version:** `6000.7.0f1 (ea2b73bb28cf)`  
**Host Environment Verified:** `.NET Framework 4.x csc.exe`, `.NET SDK 11.0.101`, `Library/ScriptAssemblies` from prior `6000.7.0f1` compile (`2026-12-11`); **no `Unity.exe` binary is currently installed on this Windows machine** (`C:\Program Files\Unity\Hub\Editor\6000.7.0f1` contains only `metadata.hub.json` and `modules.json`; `UnityHub/editors-v2.json` is empty).

---

## 1. Executive Summary

The repository has a clean, modular separation between `LifeEverySecond.Simulation` (`noEngineReferences: true`) and `LifeEverySecond.Unity`, plus `LifeEverySecond.Editor` and `LifeEverySecond.Tests`. Following Phase 1 (`7715bb3`) and Phase 2, standalone tests pass (**73 passed, 0 failed** via `run_tests.ps1`), covering the full human lifecycle, URP config repairs, consequence engine, save/load v2 checksum & `.bak` recovery, and autonomous NPC life (school->college->graduated, jobs/salary/promotions/unemployment/retirement, family links, adult NPC-to-NPC romance/marriage, player reputation effects, and persistent NPC-to-NPC memories). Unity Editor Play Mode and Windows/Android builds remain pending installation of `Unity.exe` `6000.7.0f1`.

---

## 2. Detailed Findings by Area

### A. Unity Project Configuration & Build Readiness
1. **Empty Build Scene List (`ProjectSettings/EditorBuildSettings.asset`):**
   - `m_Scenes: []` is empty; `Assets/_Project/Scenes/NavjeevanCity.unity` (GUID `1a2b3c4d5e6f708192a3b4c5d6e7f801`) is not registered.
   - `Logs/Editor.log` also recorded a version/type mismatch warning on `EditorBuildSettings.asset` during initial import.
2. **URP Render Pipeline Unassigned (`GraphicsSettings.asset` & `QualitySettings.asset`):**
   - `m_CustomRenderPipeline: {fileID: 0}` in `GraphicsSettings.asset` and `customRenderPipeline: {fileID: 0}` in all 6 levels of `QualitySettings.asset`.
   - No `UniversalRenderPipelineAsset` or `UniversalRendererData` exists under `Assets/`, and `Assets/DefaultVolumeProfile.asset` has `components: []`. Consequently, the project runs in Built-in RP fallback despite `com.unity.render-pipelines.universal` `17.7.0` being installed.
3. **Version & Documentation Mismatch:**
   - `ProjectSettings/ProjectVersion.txt` and `Packages/manifest.json` target `6000.7.0f1` (`com.unity.inputsystem` `6.7.0`, `com.unity.render-pipelines.universal` `17.7.0`, `com.unity.ugui` `2.7.0`, `com.unity.test-framework` `1.9.0`, `com.unity.ai.navigation` `2.0.17`).
   - `README_UNITY_SETUP.md`, `DEVELOPMENT_PLAN.md`, and `DEVELOPMENT_LOG.md` incorrectly specify `6000.0 LTS` / `6000.0.28f1+`.
4. **Android Build Settings Incomplete (`ProjectSettings/ProjectSettings.asset`):**
   - `applicationIdentifier: {}` is empty and `overrideDefaultApplicationIdentifier: 0`, which blocks Android builds until configured.
5. **Missing Default ScriptableObject Assets:**
   - `Assets/_Project/ScriptableObjects/ConfigData/LifeGameConfig.asset` and `VisualThemeCatalog.asset` do not exist until manually created via the Editor menu, and `GameBootstrap` does not auto-load them if absent from the scene.

### B. Compiler Warnings, Script Lifecycles & Runtime Bugs
1. **Unity `6000.7.0f1` Obsolete API & Analyzer Warnings (`Logs/Editor.log`):**
   - `GameBootstrap.cs` (7 calls) and `DayNightCycleController.cs` (1 call) use deprecated `FindFirstObjectByType<T>()` (`CS0618`); should use `FindAnyObjectByType<T>()`.
   - `GameManager.cs` (`Instance`) and `Assets/Tests/StandaloneRunner/Program.cs` (`_passed`, `_failed`) trigger `UAL0010`/`UAL0013` static-cleanup analyzer warnings.
2. **InputAction Lifecycle Leak & Unused `.inputactions` Asset:**
   - `Assets/_Project/Input/LifeInputActions.inputactions` exists but is unused by `PlayerController.cs` and `ThirdPersonCameraController.cs`, both of which allocate runtime `InputAction` instances in `Awake()` and never call `.Dispose()` in `OnDestroy()`.
   - `LifeInputActions.inputactions` lacks UI/HUD hotkeys, zoom, gamepad parity, and mobile bindings.
3. **Simulation Clock Continues Behind Modals (`GameManager.cs` / `UIManager.cs`):**
   - Opening dialogue, shopping, map, or event modals calls `SetGameplayInputActive(false)` without pausing `Simulation.Time`, allowing needs/health/events to tick behind active modals.
4. **Player & NPC Scaling Desync:**
   - `PlayerController.UpdateAgeVisualScale` mutates `transform.localScale` every frame without adjusting `CharacterController` or stage proportions cleanly.
   - `NPCAgentController` sets body height once in `EnsureVisual` at spawn and never updates visual growth as NPCs age.
5. **Per-Frame Allocations & Material Duplication:**
   - `NavjeevanNeighborhoodBuilder` and `NPCAgentController` instantiate a new `Material` per mesh primitive (`new Material(shader)`), breaking SRP Batcher / GPU instancing.
   - `UIManager.RefreshGameplayHud()` formats HUD strings every frame in `Update()`.
   - `DayNightCycleController` overwrites `Camera.main.clearFlags = CameraClearFlags.SolidColor` every frame instead of using a procedural skybox and fog/atmosphere.

### C. Human Lifecycle Gaps (`LifeCycleSystem.cs`, `UIManager.cs`)
1. **Childhood Skip Bug:** `UIManager.RenderPrenatalPhase()` jumps directly to `CompletePrenatalToSchoolAge(10)`, bypassing Infancy (0–2) and Early Childhood (3–5) completely.
2. **Incomplete Stage Gameplay:**
   - **Prenatal:** Needs richer maternal health/nutrition/stress tracking and birth event outcome integration.
   - **Baby (0–2):** Lacks feeding, crying, sleep cycles, caregiver interaction, and developmental milestones.
   - **Early Childhood (3–5):** Lacks walking/talking/play/learning milestones and early personality formation.
   - **Childhood (6–12) & Teenage (13–17):** Teenage (13–17) shares the same generic school actions as age 6; lacks streams/subjects, peer pressure/bullying, hobbies, independence, and career aspiration choices.
   - **Young Adulthood (18–25) & Adulthood (26–45):** College has no tuition fees; housing choice is missing; marriage, having/raising children, workplace promotions/interviews, and home ownership are missing.
   - **Middle Age (46–65) & Old Age (66+):** Missing retirement transition, pension income, age-related physical/fitness decline, legacy/inheritance summary, and guaranteed natural mortality ceiling (currently `AgeYears >= NaturalLifespanYears && physicalHealth < 35f` allows immortal healthy characters).

### D. Needs, Health, Economy, Education & Career Gaps
1. **Missing Needs:** `Stress` and `Fitness` do not exist. Low energy, poor mood, and illness do not meaningfully gate or penalize work performance, study gains, or school attendance.
2. **Economy:** Missing bank withdrawals (`WithdrawFromBank`), housing tier selection (Family Home / Ashoka Apartments rent / Surya Villas purchase), college tuition, retirement pension, and itemized income/expense breakdown.
3. **Education & Career:** Missing subject interests, exam/attendance consequences, job interview checks, quitting/switching/unemployment states, work-life balance stress impact, and performance-driven promotion/demotion.

### E. NPC Intelligence, Dialogue & Consequence Engine
1. **Shallow Personality Model:** `PersonalityProfile` lacks introversion/extroversion, confidence, aggression, curiosity, emotional sensitivity, and risk tolerance.
2. **Flat Memory & Relationships:** `NPCMemorySystem` lacks short-term vs long-term memory tiers and contextual retrieval; `RelationshipSystem` lacks jealousy, conflict, reconciliation, NPC-to-NPC relationship graphs, and personality-compatibility weighting.
3. **No Optional Generative AI Interface:** No provider-independent dialogue interface (`IDialogueProvider`) with rule-based fallback and validated/sandboxed external LLM hook.
4. **Disconnected `DecisionHistory`:** `SimulationManager.DecisionHistory` stores tags (`"HonestCitizen"`, `"ScienceFairWinner"`, etc.) that are **never read** by any system. No delayed, conditional, or long-term consequence engine exists.

### F. World, Graphics, UI/UX & Controls
1. **Non-Enterable Buildings & Outdoor Home Props:** Buildings are solid cubes; the player's bed, kitchen counter, and washroom are placed outside on the lawn.
2. **Missing Weather, Seasons & Atmosphere:** `Season` exists in `TimeSystem`, but no weather system, rain/seasonal visuals, reflection probes, or URP post-processing exist.
3. **Missing Transportation & City Detail:** No bicycle/scooter/bus-stop travel, sidewalks/curbs/crosswalks, vehicles, or scalable location registry.
4. **UI/UX & Mobile Controls:** Legacy `UnityEngine.UI.Text` instead of TextMeshPro; no Smartphone UI (Contacts, Messages, Calendar, Finance, Social Notifications, Events); no visual progress bars for Needs/Health; no Character Profile / Banking / Dedicated Shop UI; no Mobile virtual joystick, camera swipe, or touch buttons.

### G. Save/Load & Testing Gaps
1. **Save Corruption Fallback Broken (`SaveSystem.cs`):** `FileSaveStorage.ReadText()` checks `File.Exists(target)` and immediately returns it even if corrupted/truncated, never falling back to `.bak`. No checksum/hash verification or version migration (`v1 -> v2`) exists.
2. **Incomplete State Serialization:** Weather, consequences, NPC-to-NPC state, housing, stress/fitness, and `_lastProcessedHour`/`_lastProcessedDay` guards are not persisted.
3. **Test Coverage:** EditMode `SimulationTests.cs` has 6 tests and `StandaloneRunner` has 25 assertions; missing tests for infancy/early childhood, teenage/adult/old-age stages, stress/fitness, consequence delays, bank withdraw/housing/retirement, weather/event queue, corrupted save fallback, and invalid input edge cases.
