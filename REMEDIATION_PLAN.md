# LIFE: EVERY SECOND — Phased Remediation Plan

This plan tracks the complete overhaul of **LIFE: EVERY SECOND** across 9 sequential phases, preserving existing systems and keeping simulation logic pure C# (`noEngineReferences: true`) alongside Unity 6 (`6000.7.0f1`) URP runtime layers.

## Phase 1: Project Backup, Audit & Configuration Repairs
- Create recoverable Git checkpoint branch `backup/pre-overhaul-2026-12-26`.
- Register `Assets/_Project/Scenes/NavjeevanCity.unity` in `ProjectSettings/EditorBuildSettings.asset`.
- Create URP 17.7.0 pipeline assets (`UniversalRendererData` + `Low`, `Medium`, `High`, `Ultra` `UniversalRenderPipelineAsset` assets) and wire them into `GraphicsSettings.asset` and `QualitySettings.asset`.
- Populate `Assets/DefaultVolumeProfile.asset` with Bloom, ACES Tonemapping, ColorAdjustments, WhiteBalance, and Vignette.
- Configure Windows & Android `ProjectSettings.asset` (`applicationIdentifier`, graphics APIs, splash/screen defaults).
- Update `README_UNITY_SETUP.md` for verified `Unity 6000.7.0f1` compatibility.

## Phase 2: Compilation, Missing References & Runtime Fixes
- Fix `CS0618` (`FindFirstObjectByType` -> `FindAnyObjectByType`) and `UAL0010`/`UAL0013` warnings across Unity scripts and `Program.cs`.
- Update `LifeEverySecond.Unity.asmdef` to include `Unity.TextMeshPro`.
- Ensure `InputAction`s dispose cleanly in `OnDestroy()`, wire `LifeInputActions.inputactions` bindings (PC, Gamepad, Mobile), and pause simulation cleanly when full-screen/modal UI is active.
- Create default `LifeGameConfig.asset` and `VisualThemeCatalog.asset` under `Assets/_Project/Resources/Config/` (plus `ScriptableObjects/ConfigData/`) so `GameBootstrap` always loads configurable ScriptableObject settings cleanly.

## Phase 3: Complete Human Lifecycle (Conception -> Old Age & Death)
- Fix `UIManager` prenatal flow so birth naturally enters **Infancy (0–2)** with optional stage-skip explicitly separated from normal progression (never silently skipping childhood).
- Implement full stage gameplay across all stages:
  - **Prenatal:** Maternal health, nutrition, stress, checkups, and birth event.
  - **Baby (0–2):** Feeding, sleeping, crying, soothing, parent interaction, tummy time/milestones.
  - **Early Childhood (3–5):** Walking, talking, playing, learning, family bonding, early personality shaping.
  - **Childhood (6–12):** School admission, daily classes, homework, exams, friendships, bullying/social events, hobbies.
  - **Teenage (13–17):** Subject streams, board exams, hobbies, peer pressure, independence, career aspirations.
  - **Young Adulthood (18–25):** Higher education with tuition/scholarships, housing independence, starter jobs, adult dating.
  - **Adulthood (26–45):** Career growth, marriage, having & raising children, home ownership, financial obligations.
  - **Middle Age (46–65):** Senior career progression, family transitions, health screening, retirement prep.
  - **Old Age (66+):** Retirement & pension, age-adjusted mobility/stamina, grandchildren/family legacy, natural mortality curve.

## Phase 4: Advanced NPC Intelligence, Dialogue & Optional AI Adapter
- Expand `PersonalityProfile` with Introversion/Extraversion, Confidence, Honesty, Ambition, Kindness, Aggression, Curiosity, Emotional Sensitivity, and Risk Tolerance.
- Upgrade `NPCMemorySystem` with Short-Term working memory + Long-Term consolidated memory, relevance scoring, contextual recall, and decay.
- Upgrade `RelationshipSystem` with jealousy, rivalry, disagreements, reconciliation, compatibility calculation, and autonomous NPC-to-NPC relationships & life simulation.
- Implement `IDialogueProvider` architecture with a rich context/personality/memory/age-aware rule-based engine (`RuleBasedDialogueProvider`) and a strictly optional, validated external AI provider (`OptionalExternalAIDialogueProvider`) with zero API keys in code.

## Phase 5: Long-Term Consequence Engine, Needs/Health, Economy/Career & World Events
- Implement `ConsequenceEngine` supporting Immediate, Short-Term, Long-Term, Delayed, and Conditional consequences reading `DecisionHistory`, stats, and relationships.
- Add `Stress` and `Fitness` alongside Hunger, Thirst, Energy, Sleep, Hygiene, Health, and Mood with gameplay multipliers and configurable `SimulationNeedsConfig`.
- Upgrade `EconomySystem`, `EducationSystem`, and `CareerSystem` (Bank deposit/withdraw, housing rent/ownership, tuition, interviews, promotions, quitting/unemployment, work-life balance, pension).
- Upgrade `EventSystem` with weather/seasonal simulation, deterministic event queue, festivals/exams/birthdays/emergencies, and duplicate/contradiction guards.

## Phase 6: 3D World, Enterable Buildings, Visuals & Character Presentation
- Upgrade `NavjeevanNeighborhoodBuilder` with cached GPU-instanced URP materials, enterable building interiors (walls with doorways, floors, interior furniture for Home, School, Kirana Shop, Hospital, Tech Hub, Apartments/Villas), roads with crosswalks/curbs, parked/moving ambient vehicles, reflection probe, skybox/fog/weather visuals, and scalable `LocationRegistry`.
- Implement `CharacterVisualPresenter` supporting Baby, Child, Teen, Adult, and Elderly stage proportions/outfits + procedural animation state controller (Idle, Walk, Run, Sprint, Jump, Sit, Eat/Drink, Sleep, Talk, Work, Interact).

## Phase 7: Modern UI/UX (TextMeshPro), Smartphone UI & PC/Mobile Controls
- Upgrade `UIManager` to TextMeshPro (`TMP_FontAsset` runtime-safe creation), responsive HUD with visual progress bars, Character Profile, Banking, Shop, Interactive City Map, Settings (with Low/Medium/High/Ultra quality selector), and **Smartphone Interface** (Contacts, Messages, Calendar, Finance, Social Notifications, Events).
- Implement full Mobile Touch Overlay (`MobileControlsOverlay`: virtual joystick, camera swipe pad, Sprint, Jump, Interact, Phone, Pause) wired directly to `PlayerController` and `ThirdPersonCameraController`.

## Phase 8: Save/Load Reliability & Performance Optimization
- Upgrade `SaveSystem` to v2 with SHA-256 integrity checksums, automatic `.bak` fallback on corrupted primary files, safe v1 -> v2 save migration, and full state restoration (consequences, weather, housing, NPC-to-NPC state, stress/fitness).
- Apply `MaterialPalette` sharing, LOD groups where applicable, UI dirty-flag throttling, pooled/non-alloc physics & distance-tiered NPC updates.

## Phase 9: Comprehensive Automated Tests, Static Checks & Build Preparation
- Expand `Assets/Tests/EditMode/SimulationTests.cs` and `Assets/Tests/StandaloneRunner/Program.cs` to cover all 17 test categories + edge cases.
- Verify pure simulation tests (`run_tests.ps1`), compile-check Unity & Editor scripts against Unity assemblies, audit all `.meta` GUIDs and YAML references, and author `BUILD_GUIDE.md`, `KNOWN_ISSUES.md`, `TEST_REPORT.md`, and `FINAL_IMPLEMENTATION_REPORT.md`.
