# LIFE: EVERY SECOND — Known Issues & Remaining Dependencies

## 1. Environment / Tooling Constraints
- **Unity Editor binary not installed on this host:** `C:\Program Files\Unity\Hub\Editor\6000.7.0f1` only contains `metadata.hub.json` and `modules.json` (`Unity.exe` is absent). Therefore:
  - Live Unity Editor asset re-import, URP shader compilation, Play Mode testing, EditMode Test Runner execution inside Unity, Windows `.exe` generation, and Android `.apk`/`.aab` generation **could not be executed** in this session.
  - Pure C# simulation code (`Assets/_Project/Scripts/Simulation/`) **was compiled and verified** via `csc.exe` (**79 passed, 0 failed**).
  - Unity runtime scripts (`Assets/_Project/Scripts/Unity/`) could not be re-compiled against `UnityEngine.dll` because `Unity.exe` and its `Editor/Data/Managed/` DLLs are not present.

## 2. Visual & External Asset Limitations
- **Procedural 3D Geometry:** Buildings, furniture, trees, vehicles, and characters are built with procedural Unity primitives through `NavjeevanNeighborhoodBuilder` and `CharacterVisualPresenter` using cached GPU-instanced URP Lit materials (`MaterialPalette`).
  - External art packs / bespoke 3D assets still recommended for commercial release:
    1. Rigged humanoid character FBX models (Baby, Child, Teen, Adult, Elder) with `Animator` controllers & facial blendshapes.
    2. High-detail Indian urban architecture, modular interiors, street props, auto-rickshaws/scooters, and PBR texture sets (`Albedo`, `Normal`, `Mask`).
    3. Foley, ambient Navjeevan City soundscape, rain/monsoon audio, UI SFX, and footsteps.
- **UI Typography:** `UIManager` currently uses runtime-safe `UnityEngine.UI.Text` with built-in `LegacyRuntime.ttf` fallback so it renders immediately without blank glyphs before importing TextMeshPro Essential Resources in the Unity Editor. `Unity.TextMeshPro` is already added to `LifeEverySecond.Unity.asmdef` for seamless migration once TMP Essential Resources are imported.

## 3. Gameplay Depth Items for Future Iterations
- **Static Driving Vehicles:** Purchased bicycles and scooters multiply player movement speed and toggle with `[V]`, while parked ambient cars decorate the streets; visible rideable 3D bike/scooter meshes and moving traffic splines can be added next.
- **Autonomous NPC Children & Multi-Generation Trees:** Phase 2 implemented NPC-to-NPC friendships, conflicts, reconciliation, adult romance, autonomous NPC weddings, and initial parent-child family links; autonomous NPC-to-NPC childbirth and 3+ generation inheritance trees are future enhancements.
- **Optional External AI HTTP Adapter:** `OptionalExternalAIDialogueProvider` provides the validated, provider-independent interface and safe rule-based fallback, but does not ship a hardcoded cloud HTTP endpoint or API key.
- **External Audio Clips & Voiceovers:** Phase 3 added `AudioManager.cs` with compact procedural 11,025 Hz clips (city traffic hum, park birds, monsoon rain, thunder, soft pentatonic music pad, footsteps, UI click), indoor low-pass muffling, and persistent Master/Music/SFX/Ambient volume controls. Replacing procedural clips with studio-recorded Indian city foley/ambience is recommended for commercial release.
- **Visual Verification & FPS Profiling:** Wet-road rain sheen, cloud layer, crosswalks, signs, playground, facial details, and elderly walking cane are implemented for URP 17.7.0, but live shader compilation, Play Mode visual inspection, and Ryzen 5 / AMD Radeon frame-time profiling could not be run without `Unity.exe` `6000.7.0f1`.
