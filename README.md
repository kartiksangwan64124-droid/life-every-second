# LIFE: EVERY SECOND

[![Unity Version](https://img.shields.io/badge/Unity-6000.7.0f1-000000?logo=unity&logoColor=white)](https://unity.com/)
[![Render Pipeline](https://img.shields.io/badge/Render%20Pipeline-URP%2017.7.0-2B579A)](https://unity.com/srp/universal-render-pipeline)
[![Language](https://img.shields.io/badge/Language-C%23-512BD4?logo=csharp&logoColor=white)](https://learn.microsoft.com/en-us/dotnet/csharp/)
[![EditMode Tests](https://img.shields.io/badge/Unity%20EditMode%20Tests-10%2F10%20Passed-2EA44F)](TEST_REPORT.md)
[![Standalone Tests](https://img.shields.io/badge/Standalone%20Tests-79%2F79%20Passed-2EA44F)](TEST_REPORT.md)
[![License](https://img.shields.io/badge/License-Not%20Yet%20Selected-lightgrey)](#24-license)

**LIFE: EVERY SECOND** is a 3D human life simulation game built with **Unity 6 (`6000.7.0f1`)** and the **Universal Render Pipeline (URP `17.7.0`)**, set in **Navjeevan City**, an Indian urban neighborhood. The simulation engine is cleanly separated from Unity Engine APIs so core life, NPC, economy, consequence, and save systems can be verified both inside Unity and via a standalone C# test runner.

---

## Table of Contents

1. [Project Title — LIFE: EVERY SECOND](#life-every-second)
2. [Project Overview](#2-project-overview)
3. [Game Vision and Concept](#3-game-vision-and-concept)
4. [Core Gameplay](#4-core-gameplay)
5. [Game Features](#5-game-features)
6. [Life Simulation Systems](#6-life-simulation-systems)
7. [NPC Intelligence and Behaviour](#7-npc-intelligence-and-behaviour)
8. [Relationship and Consequence Systems](#8-relationship-and-consequence-systems)
9. [World and Environment — Navjeevan City](#9-world-and-environment--navjeevan-city)
10. [Day/Night and Time Progression](#10-daynight-and-time-progression)
11. [Player Progression and Life Stages](#11-player-progression-and-life-stages)
12. [Technology Stack](#12-technology-stack)
13. [Unity Version and Dependencies](#13-unity-version-and-dependencies)
14. [Project Folder Structure](#14-project-folder-structure)
15. [Installation and Setup Instructions](#15-installation-and-setup-instructions)
16. [How to Open and Run the Game](#16-how-to-open-and-run-the-game)
17. [Controls](#17-controls)
18. [Current Development Status](#18-current-development-status)
19. [Roadmap](#19-roadmap)
20. [Known Issues and Limitations](#20-known-issues-and-limitations)
21. [Testing and Verification](#21-testing-and-verification)
22. [Screenshots and Gameplay Media](#22-screenshots-and-gameplay-media)
23. [Contribution Guidelines](#23-contribution-guidelines)
24. [License](#24-license)
25. [Credits and Acknowledgements](#25-credits-and-acknowledgements)

---

## 2. Project Overview

**LIFE: EVERY SECOND** models a full human life from conception and prenatal development through infancy, childhood, school, teenage years, adulthood, career, relationships, ageing, retirement, and death.

Key architectural highlights:
- **Pure C# Simulation Layer** (`LifeEverySecond.Simulation`, `noEngineReferences: true`) with deterministic seeded RNG (`DeterministicRng`).
- **Unity Runtime Layer** (`LifeEverySecond.Unity`) handling 3D world generation, URP lighting/weather, articulated procedural characters, procedural/spatial audio, input, and UI.
- **Target Hardware Budget:** Designed to run on modest PC hardware (**8 GB RAM, AMD Ryzen 5, AMD Radeon integrated graphics**) first, with mobile touch overlay support included for future Android builds.

---

## 3. Game Vision and Concept

The goal is a living neighborhood simulation rather than isolated mini-games:
- **Autonomous NPCs** follow daily schedules, build skills, attend school/college, hold jobs, earn promotions, form friendships, argue, reconcile, and marry independently of the player.
- **Persistent Memory & Consequences** ensure past actions affect trust, reputation, scholarships, job interviews, and future events.
- **Open-ended Playthroughs** driven by seeded randomness, personality traits, choices, and circumstances—there is no single fixed winning path.

---

## 4. Core Gameplay

Players can start either **from Conception** (experiencing prenatal timeline choices followed by infancy at age 0) or via the **quick-start age 10 mode**, then explore Navjeevan City, manage daily needs, interact with citizens and buildings, study, work in Indian Rupees (INR), and navigate unexpected life events.

```mermaid
flowchart LR
    Menu["Main Menu Scene"] --> Create["Character Creation\n(Name, Gender, Seed, Start Mode)"]
    Create --> Prenatal["Prenatal Timeline\n(Optional)"]
    Create --> World["Navjeevan City World\n(Explore, Interact, Schedules)"]
    Prenatal --> Infancy["Infancy (0-2) & Early Childhood (3-5)"]
    Infancy --> World
    World --> Loop["Needs • School/Career • NPCs • Events • Economy"]
    Loop --> Save["Save/Load v2\n(SHA-256 + .bak Recovery)"]
    Loop --> Legacy["Old Age, Retirement & Legacy Summary"]
```

---

## 5. Game Features

- **Full Human Lifecycle** (Prenatal → Infancy → Early Childhood → School Age → Teenage → Young Adulthood → Adulthood → Middle Age → Old Age → End of Life).
- **Needs & Health Simulation** (`Hunger`, `Thirst`, `Energy`, `Sleep`, `Hygiene`, `Social`, `Mental`, `Stress`, `Fitness`, physical health, illnesses, hospital treatment).
- **Economy (INR), Education & Career** (cash, bank deposit/withdraw, housing tiers, tuition & scholarships, skills, exams, job interviews, promotions, quitting, retirement pensions).
- **Autonomous NPC Ecosystem** (12 seeded Navjeevan City residents + player children, extended personality traits, short/long-term memories, autonomous daily life, NPC-to-NPC interactions).
- **22-Event Data-Driven Catalog** with queued events, duplicate prevention, weather/season gating, and decision consequence scheduling.
- **In-Game Smartphone (`[P]`)**, HUD with color-coded progress bars, Dialogue, Map, Journal, Education/Career, and Save/Load UI.
- **Dynamic Day/Night, Seasons, Weather & Rain** (clouds, monsoon rain `ParticleSystem`, wet-road sheen, thunder SFX, winter fog).
- **Procedural & Spatial Audio Engine** (`11,025 Hz` compact clips for low RAM usage) with indoor/outdoor `AudioLowPassFilter` muffling.
- **Persistent Settings** (`Low`, `Medium`, `High`, `Ultra` URP presets, Resolution, Fullscreen/Windowed, VSync, Shadows, AA, Render Scale, Camera Sensitivity, Master/Music/SFX/Ambient volumes).
- **Save/Load v2** with SHA-256 checksum envelope, safe v1 migration, and automatic `.bak` corruption recovery.
- **PC & Mobile Controls** (Keyboard/Mouse, Gamepad bindings in `LifeInputActions.inputactions`, and toggleable touch overlay).

---

## 6. Life Simulation Systems

| System | Script | Responsibility |
|---|---|---|
| Core Orchestrator | `SimulationManager.cs` | Wires all pure C# systems, ticks time/needs/NPCs/events, exposes player actions |
| Time & Calendar | `TimeSystem.cs` | Game clock, days/months/years, seasons (`Winter`, `Summer`, `Monsoon`) |
| Lifecycle | `LifeCycleSystem.cs` | Age progression, prenatal→infancy transition, milestones, stage abilities, mortality |
| Character Stats | `CharacterStatsSystem.cs` | Core attributes, reputation, academic streams, hobbies, aspirations, legacy score |
| Needs | `NeedsSystem.cs` | 9 needs including `Stress` & `Fitness`, productivity/movement/social modifiers |
| Health | `HealthSystem.cs` | Physical health, illnesses, hospital recovery, work attendance efficiency |
| Economy | `EconomySystem.cs` | INR cash/bank savings, housing tiers (Family Home, Ashoka Apartments, Surya Villas), pensions |
| Education | `EducationSystem.cs` | Attendance, homework, exams, college degrees, tuition/scholarship discounts, skills |
| Career | `CareerSystem.cs` | 8 career paths, interviews, shifts, salary, resigning, retirement |
| Events | `EventSystem.cs` / `NavjeevanEventCatalog.cs` | 22-event catalog, event queue, deduplication, tag/season/weather gating |
| Consequences | `ConsequenceEngine.cs` | Delayed & conditional consequences modifying interviews, scholarships, and outcomes |
| Save/Load | `SaveSystem.cs` | Versioned JSON save envelope, SHA-256 checksum verification, `.bak` fallback |
| Settings | `GameSettingsData.cs` | Atomic JSON persistence (`settings.json`), clamping, AA sanitization, corruption recovery |

---

## 7. NPC Intelligence and Behaviour

Navjeevan City ships with **12 seeded citizens** (`NavjeevanRosterFactory.cs`) across family, school, shop, hospital, and workplace roles, plus dynamically registered child NPCs.

- **Distance-Tiered Simulation LOD** (`Full`, `Simplified`, `Statistical`) avoids running expensive AI on distant NPCs every frame.
- **Extended Personality Axes:** `Warmth`, `Ambition`, `Integrity`, `Humor`, `Patience`, `Extraversion`, `Confidence`, `Honesty`, `Kindness`, `Aggression`, `Curiosity`, `EmotionalSensitivity`, `RiskTolerance`.
- **Daily Autonomous Life (`RunNpcAutonomousDailyLife`):** Event-driven daily tick covering needs/emotions, **School → College → Graduated** progression (with graduation memory), daily salary earnings, skill-based promotions, burnout-driven unemployment & job-search recovery, and retirement at age 65+.
- **Dialogue Architecture:** Provider-independent `IDialogueProvider` with `RuleBasedDialogueProvider` default and an optional, validated `OptionalExternalAIDialogueProvider` (no API keys in source; blocks state-mutation payloads and falls back cleanly to rule-based replies).

---

## 8. Relationship and Consequence Systems

- **Player-NPC & NPC-to-NPC Graphs (`RelationshipSystem.cs`):** Tracks trust, affection, respect, familiarity, conflict level, and personality compatibility.
- **Social Intelligence (`ExecuteNpcPairInteraction`):** Autonomous friendships, arguments/conflicts, apologies/reconciliation, **18+ non-family** romance guardrails, and **21+ high-bond** autonomous adult marriage.
- **Family Links:** Initial married parents (`npc_father` & `npc_mother`) linked to child (`npc_sister`), plus player marriage and child NPC spawning.
- **Short-Term & Long-Term Memory (`NPCMemorySystem.cs`):** Importance filtering, memory decay, promotion to long-term storage, and contextual/person-specific retrieval (`RecallMemoriesInvolving`).
- **Player Reputation Impact:** `Stats.Reputation` modifies trust, affection, and respect deltas during NPC interactions.
- **Consequence Engine (`ConsequenceEngine.cs`):** Decision tags (`HonestCitizen`, etc.) schedule delayed consequences and boost/modify future opportunities such as scholarships and job interviews.

---

## 9. World and Environment — Navjeevan City

Built procedurally at runtime via `NavjeevanNeighborhoodBuilder.cs` using shared GPU-instanced URP Lit materials (`MaterialPalette.cs` and `Assets/_Project/Materials/`):

| Location | Description |
|---|---|
| **Sharma Residence** | Enterable family home with interior bed, kitchen counter, washroom, dining table, and sofa |
| **Gulmohar Central Park** | Lawn, central plaza, fountain pond, Gulmohar trees, interactive bench, and playground (swing + slide) |
| **Navjeevan Public School** | Enterable school with chalkboard, student desks, and study desk |
| **Gupta Kirana & Tiffin** | Enterable neighborhood shop with counter and shelving |
| **Navjeevan General Hospital** | Enterable clinic with red cross emblem, clinic bed, and reception desk |
| **Navjeevan Tech & Civic Hub** | Enterable office building with workstations |
| **Ashoka Apartments & Surya Villas** | Residential complexes supporting rental/ownership progression |

Additional world details include paved roads with dashed markings, zebra crosswalks, Indian road/school-zone signs, sidewalks, streetlights, parked ambient cars, a single `128`-resolution `OnAwake` `ReflectionProbe`, and a runtime-baked `NavMeshSurface`.

---

## 10. Day/Night and Time Progression

`DayNightCycleController.cs` synchronizes Unity lighting and atmosphere with `TimeSystem`:
- **Dynamic Sun Cycle:** Dawn, noon, dusk, and night lighting colors and intensities.
- **Streetlamps:** Automatically toggle on at night or during `MonsoonStorm`.
- **Seasons & Weather:** `SunnyHeat`, `LightRain`, `MonsoonStorm`, and `WinterFog` adjust fog density, ambient tint, and sunlight dimming.
- **Clouds, Rain & Wet Roads:** Shadow-free drifting cloud layer, monsoon rain `ParticleSystem`, dynamic wet-road material darkening/smoothness, and periodic thunder audio during storms.

---

## 11. Player Progression and Life Stages

```mermaid
flowchart LR
    C["Conception /\nPrenatal"] --> I["Infancy\n(0-2)"]
    I --> EC["Early Childhood\n(3-5)"]
    EC --> SA["School Age\n(6-12)"]
    SA --> T["Teenage\n(13-17)"]
    T --> YA["Young Adult\n(18-25)"]
    YA --> A["Adulthood\n(26-45)"]
    A --> MA["Middle Age\n(46-65)"]
    MA --> OA["Old Age\n(66+)"]
```

- **Birth enters Infancy (age 0)** — childhood is never skipped unless the player explicitly selects the quick-start age 10 mode.
- **Character Visual Scaling (`CharacterVisualPresenter.cs`):** Articulated procedural humanoid rig with age-appropriate height/width proportions, facial details (eyes, brows, nose, mouth), backpack toggle (ages 6–24), greying hair (ages 46+/60+), walking cane (age 68+), and procedural `Idle / Walk / Run / Sprint / Jump / Sit / Sleep / Talk / Work / Interact` animations.

---

## 12. Technology Stack

- **Engine:** Unity `6000.7.0f1 (ea2b73bb28cf)`
- **Language:** C# (`.NET Standard 2.1` in Unity; `.NET Framework 4.x csc.exe` for standalone runner)
- **Rendering:** Universal Render Pipeline (URP `17.7.0`)
- **Input:** Unity Input System (`6.7.0`) + toggleable mobile touch overlay
- **Navigation:** Unity AI Navigation (`2.0.17`)
- **UI:** Unity uGUI (`2.7.0`) with `UnityEngine.UI.Text` runtime-safe fallback (`Unity.TextMeshPro` referenced in asmdef for future migration)
- **Audio:** Unity Audio Module + lightweight procedural `11,025 Hz` synthesis (`AudioManager.cs`)
- **Testing:** Unity Test Framework (`1.9.0`, NUnit EditMode) + standalone PowerShell/C# test runner

---

## 13. Unity Version and Dependencies

Verified in `ProjectSettings/ProjectVersion.txt` and `Packages/manifest.json`:

- **Unity Editor:** `6000.7.0f1 (ea2b73bb28cf)`
- **Core Packages:**
  - `com.unity.render-pipelines.universal`: `17.7.0`
  - `com.unity.inputsystem`: `6.7.0`
  - `com.unity.ai.navigation`: `2.0.17`
  - `com.unity.ugui`: `2.7.0`
  - `com.unity.test-framework`: `1.9.0`
  - `com.unity.ai.assistant`: `2.23.0-pre.2`
  - `com.unity.ai.inference`: `2.6.1`
  - Required built-in modules include `com.unity.modules.particlesystem`, `com.unity.modules.audio`, `com.unity.modules.physics`, `com.unity.modules.ai`, `com.unity.modules.animation`, and `com.unity.modules.ui`.

---

## 14. Project Folder Structure

```text
E:\game\LifeEverySecond\
├── Assets/
│   ├── _Project/
│   │   ├── Audio/                  # Reserved for future audio clips
│   │   ├── Input/                  # LifeInputActions.inputactions
│   │   ├── Materials/              # 8 GPU-instanced URP Lit .mat assets
│   │   ├── Models/                 # Reserved for future 3D FBX models
│   │   ├── Prefabs/                # GameSystems.prefab, PlayerCharacter.prefab
│   │   ├── Resources/Config/       # LifeGameConfig.asset, VisualThemeCatalog.asset
│   │   ├── Scenes/                 # MainMenu.unity [0], NavjeevanCity.unity [1]
│   │   ├── Scripts/
│   │   │   ├── Editor/             # LifeProjectSetupEditor.cs (setup & scene validator)
│   │   │   ├── Simulation/         # Pure C# engine (noEngineReferences: true)
│   │   │   └── Unity/              # Runtime Audio, Character, Config, Core, NPC, Player, UI, World
│   │   ├── Settings/               # Navjeevan_Renderer.asset & URP Low/Med/High/Ultra assets
│   │   └── UI/                     # Reserved for future UI sprites/layouts
│   ├── Tests/
│   │   ├── EditMode/               # SimulationTests.cs (10 NUnit tests)
│   │   └── StandaloneRunner/       # Program.cs & run_tests.ps1 (79 assertions)
│   ├── DefaultVolumeProfile.asset
│   └── UniversalRenderPipelineGlobalSettings.asset
├── Packages/                       # manifest.json & packages-lock.json
├── ProjectSettings/                # Unity 6000.7.0f1 project & build settings
├── BUILD_GUIDE.md
├── CHANGELOG.md
├── CONTRIBUTING.md
├── FINAL_IMPLEMENTATION_REPORT.md
├── KNOWN_ISSUES.md
├── PERFORMANCE_REPORT.md
├── PHASE4_RELEASE_CHECKLIST.md
├── PROJECT_AUDIT.md
├── README_UNITY_SETUP.md
├── REMEDIATION_PLAN.md
├── TEST_REPORT.md
└── WINDOWS_BUILD_REPORT.md
```

---

## 15. Installation and Setup Instructions

1. **Install Unity Hub** from [unity.com/download](https://unity.com/download).
2. **Install Unity `6000.7.0f1 (ea2b73bb28cf)`** with:
   - **Windows Build Support (Mono)** for fast iteration (or **IL2CPP** + Visual Studio Community C++ build tools for release builds).
   - *(Tip: install to a drive with plenty of free space, such as `E:\` if `C:\` is low.)*
3. **Clone the repository** using PowerShell:
   ```powershell
   git clone https://github.com/kartiksangwan64124-droid/life-every-second.git E:\game\LifeEverySecond
   cd E:\game\LifeEverySecond
   ```
4. **Add the project in Unity Hub:** Click **Add → Add project from disk**, select `E:\game\LifeEverySecond`, and ensure Editor version is **`6000.7.0f1`**.

---

## 16. How to Open and Run the Game

1. Open **`E:\game\LifeEverySecond`** in Unity `6000.7.0f1` and wait for asset import to finish.
2. Open **`Assets/_Project/Scenes/MainMenu.unity`** (Build index `0`) or **`Assets/_Project/Scenes/NavjeevanCity.unity`** (Build index `1`).
3. Press **Play** in the Unity Editor toolbar.
4. *(Optional)* To regenerate/validate project folders, materials, prefabs, and scenes, use the top menu: **`LIFE → Setup Navjeevan City Scene & Config`** or **`LIFE → Validate All Build Scenes`**.

### Running Standalone Tests (No Unity Required)
```powershell
powershell -ExecutionPolicy Bypass -File "E:\game\LifeEverySecond\Assets\Tests\StandaloneRunner\run_tests.ps1"
```

### Running Unity Batch-Mode Validation
```powershell
& "E:\6000.7.0f1\Editor\Unity.exe" -batchmode -nographics -quit `
  -projectPath "E:\game\LifeEverySecond" `
  -executeMethod LifeEverySecond.Editor.LifeProjectSetupEditor.SetupAndValidateFromBatch `
  -logFile "E:\game\LifeEverySecond\Logs\clean_verify.log"
```

---

## 17. Controls

### PC (Keyboard & Mouse)
| Key / Input | Action |
|---|---|
| `WASD` / Arrow Keys | Move character |
| `Left Shift` | Sprint |
| `Space` | Jump |
| Right-Click Drag / `Tab` | Orbit camera |
| `E` | Interact with NPCs, doors, and props |
| `V` | Toggle owned Bicycle / Scooter |
| `P` | Open / close Smartphone |
| `I` / `R` / `M` / `C` / `J` | Open Inventory / Relationships / Map / Education & Career / Journal |
| `Esc` | Pause menu |

Gamepad bindings (`leftStick`, `leftStickPress`, `buttonSouth`, `buttonWest`, `start`) are defined in `LifeInputActions.inputactions`. A toggleable **Mobile Touch Overlay** (virtual joystick, camera swipe pad, Sprint, Jump, Interact) is accessible in Settings.

---

## 18. Current Development Status

| Area | Status | Notes |
|---|---|---|
| Phase 1 — Core Simulation, URP Config, UI & Save v2 | **Implemented & Tested** | Commit `7715bb3` |
| Phase 2 — Autonomous NPC Life, Career, Family & Reputation | **Implemented & Tested** | Commit `6516edc` |
| Phase 3 — Environment Detail, Weather, Audio & Settings | **Implemented & Tested** | Commit `d1331cb` |
| Unity `6000.7.0f1` Compile, Scenes, Prefabs & Materials | **Implemented & Verified** | Commit `0dd6b13` (`0` errors, `0` missing scripts) |
| Interactive Play Mode Visual/Gameplay QA | **Untested** | Requires interactive playthrough in Unity Editor |
| Live FPS / RAM Profiling (Ryzen 5 / 8 GB RAM) | **Untested** | No benchmark numbers claimed yet |
| Windows 64-bit Standalone Build (`LifeEverySecond.exe`) | **Planned / Pending** | Build target configured; executable not yet generated |
| Android Build (`.apk` / `.aab`) | **Planned** | Package ID configured (`com.navjeevan.lifeeverysecond`); Android SDK/build not yet run |
| Custom 3D FBX Characters & Recorded Audio Packs | **Planned** | Currently uses procedural geometry & `11,025 Hz` procedural audio |

---

## 19. Roadmap

- **Short Term:** Interactive Play Mode QA pass, UI/UX polish, fixing any runtime bugs discovered in live gameplay.
- **Release (Phase 4):** Live FPS/RAM profiling on `AMD Ryzen 5 7520U`, tuning Low/Medium/High/Ultra presets, generating and clean-launch testing `Builds/Windows/LifeEverySecond.exe`.
- **Future Enhancements:**
  - Replacing procedural primitives with rigged humanoid FBX models (Baby/Child/Teen/Adult/Elder) and detailed urban PBR assets.
  - Replacing procedural audio with recorded Indian city ambience and foley.
  - Autonomous NPC-to-NPC childbirth and 3+ generation family trees.
  - Rideable 3D bicycle/scooter meshes and moving city traffic splines.
  - Migrating `UnityEngine.UI.Text` to TextMeshPro after importing TMP Essential Resources.
  - Optional HTTP adapter for external generative dialogue (keeping rule-based offline play as default).

---

## 20. Known Issues and Limitations

See [KNOWN_ISSUES.md](KNOWN_ISSUES.md) for the full list. Summary:
- **Procedural Visuals & Audio:** Buildings, props, characters, and `11,025 Hz` audio clips are procedurally generated for zero-dependency prototyping and low RAM usage.
- **Non-blocking Log Messages:** Unity `6000.7.0f1` emits `UAL0010`/`UAL0013` static-cleanup analyzer warnings on `GameManager.Instance`, `AudioManager.Instance`, `MaterialPalette`, and `StandaloneRunner/Program.cs`.
- **Untested Runtime Paths:** Interactive Play Mode, real frame-time profiling, and standalone `.exe` execution have not yet been performed.
- **Legacy UI Text:** `UIManager` uses `UnityEngine.UI.Text` with built-in `LegacyRuntime.ttf` fallback until TextMeshPro Essential Resources are imported.

---

## 21. Testing and Verification

Verified results (see [TEST_REPORT.md](TEST_REPORT.md)):
- **Unity `6000.7.0f1` Batch-Mode Compilation (`Logs/batch_setup.log` & `Logs/clean_verify.log`):** **`EXIT=0`**, **0 compiler errors**, **0 shader errors**.
- **Unity Scene Validation:**
  - `Assets/_Project/Scenes/MainMenu.unity` — `10` roots, **0 missing scripts**.
  - `Assets/_Project/Scenes/NavjeevanCity.unity` — `11` roots, **0 missing scripts**.
- **Unity NUnit EditMode Test Runner (`Logs/editmode_results.xml`):** **`TOTAL=10 PASSED=10 FAILED=0 SKIPPED=0 RESULT=Passed`**.
- **Standalone C# Simulation Runner (`run_tests.ps1`):** **`79 passed, 0 failed`**.
- **Asset `.meta` & GUID Audit:** **`119` unique GUIDs, `0` missing, `0` duplicates**.

---

## 22. Screenshots and Gameplay Media

No gameplay screenshots or video recordings exist in the repository yet. Once interactive Play Mode QA is completed, screenshots of Navjeevan City, the Main Menu, Smartphone UI, and monsoon weather will be added here.

---

## 23. Contribution Guidelines

Contributions are welcome! Please read [CONTRIBUTING.md](CONTRIBUTING.md) before opening a pull request. Never commit `Library/`, `Temp/`, `Obj/`, `Logs/`, `UserSettings/`, build outputs, API keys, or `.env` files.

---

## 24. License

**Not yet selected.** No license file is currently present in this repository. All rights remain reserved by the repository owner until a license is chosen and added.

---

## 25. Credits and Acknowledgements

- Created and maintained by **Kartik Sangwan** (`kartiksangwan64124-droid`).
- Built with **Unity 6 (`6000.7.0f1`)**, **URP `17.7.0`**, **Unity Input System `6.7.0`**, **Unity AI Navigation `2.0.17`**, and **Unity Test Framework `1.9.0`**.
