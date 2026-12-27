# LIFE: EVERY SECOND — Phase 4 Release Checklist

**Project:** `E:\game\LifeEverySecond`  
**Baseline:** `main` at `d1331cb` | Backup preserved: `backup/pre-overhaul-2026-12-26` (`8eaf50e`)

---

## Status Legend
- `[x]` Verified in this environment
- `[ ]` **BLOCKED / NOT TESTED** (requires `Unity.exe` `6000.7.0f1`)

---

## 1. Repository & Pre-Release Integrity
- [x] Git working tree clean on `main`
- [x] Phase 1 (`7715bb3`), Phase 2 (`6516edc`), Phase 3 (`d1331cb`) commits verified
- [x] Backup branch `backup/pre-overhaul-2026-12-26` preserved untouched at `8eaf50e`
- [x] `ProjectSettings/ProjectVersion.txt` matches `6000.7.0f1 (ea2b73bb28cf)`
- [x] `ProjectSettings/EditorBuildSettings.asset` registers `Assets/_Project/Scenes/NavjeevanCity.unity` at index `0`
- [x] Asset `.meta` & GUID integrity verified (`102` unique GUIDs, `0` missing, `0` duplicates)
- [x] Pure C# standalone simulation tests passing (`79 passed, 0 failed` via `run_tests.ps1`)

## 2. Unity Editor Validation (VERIFIED IN BATCH MODE)
- [x] Unity `6000.7.0f1` verified at `E:\6000.7.0f1\Editor\Unity.exe`
- [x] Project opened, imported & compiled cleanly in Unity `6000.7.0f1` (`EXIT=0`, `0` compiler errors)
- [x] Fixed `ParticleSystem` `CS1069` (`com.unity.modules.particlesystem`) and `ShadowQuality` `CS0104` (`UnityEngine.ShadowQuality`)
- [x] Created all folders (`Prefabs`, `Materials`, `Models`, `Audio`, `UI`), 8 URP `.mat` materials, 2 prefabs (`PlayerCharacter`, `GameSystems`), and 2 wired scenes (`MainMenu.unity`, `NavjeevanCity.unity`)
- [x] Zero missing MonoBehaviour scripts across both Build Settings scenes (`10` and `11` roots, `0` missing scripts)
- [x] Asset `.meta` & GUID integrity verified (`119` unique GUIDs, `0` missing, `0` duplicates)

## 3. Automated Unity Tests (PASSED)
- [x] Ran all **10** NUnit EditMode tests in `Assets/Tests/EditMode/SimulationTests.cs` inside real Unity `6000.7.0f1`
- [x] Result: **`TOTAL=10 PASSED=10 FAILED=0 SKIPPED=0 RESULT=Passed`** (`Logs/editmode_results.xml`)

## 4. PlayMode Gameplay QA (BLOCKED)
- [ ] Navjeevan City loads, buildings/roads/crosswalks/signs/park/playground render correctly
- [ ] Player movement, camera orbit, jumping, sprinting, footsteps & building entrances
- [ ] Lifecycle progression: Prenatal → Infancy → Early Childhood → School Age → Teen → Adult → Middle Age → Old Age
- [ ] NPC navigation, autonomous daily life, memory recall, friendships, romance, marriage & family links
- [ ] UI: Main Menu, HUD, Smartphone, Finance, Education/Career, Settings, Pause, Dialogue, Save/Load
- [ ] Environment: Day/night cycle, seasonal tints, rain/monsoon, thunder, wet roads, indoor/outdoor audio muffling

## 5. Performance Measurement (BLOCKED)
- [ ] Measure real FPS, RAM, CPU/GPU on `AMD Ryzen 5 7520U with Radeon Graphics`
- [ ] Tune Low / Medium / High / Ultra presets based on measured numbers

## 6. Windows 64-bit Standalone Build & Launch Test (BLOCKED)
- [ ] Generate Development build (`Builds/Windows/LifeEverySecond.exe`)
- [ ] Generate Release build (`Builds/Windows/LifeEverySecond.exe`)
- [ ] Launch `.exe` outside Unity Editor
- [ ] Test movement, NPC interaction, save/load, settings persistence, close/reopen & log check
