# Changelog

All notable milestone commits for **LIFE: EVERY SECOND** are documented here.

## Unreleased
- Added comprehensive `README.md`, `CONTRIBUTING.md`, and `CHANGELOG.md`.

## `0dd6b13` — Unity `6000.7.0f1` Setup & Verification (2026-12-27)
- Fixed `ParticleSystem` `CS1069` by enabling `com.unity.modules.particlesystem` in `Packages/manifest.json`.
- Fixed `ShadowQuality` `CS0104` ambiguity in `GameManager.cs`.
- Created project folders (`Prefabs`, `Materials`, `Models`, `Audio`, `UI`), 8 GPU-instanced URP Lit materials, `GameSystems.prefab`, `PlayerCharacter.prefab`, `MainMenu.unity`, and `NavjeevanCity.unity`.
- Verified batch-mode compilation (`EXIT=0`, `0` errors), scene references (`0` missing scripts), and **10/10 Unity EditMode NUnit tests passed**.

## `01663db` — Phase 4 Blocker Reports (2026-12-26)
- Added `WINDOWS_BUILD_REPORT.md`, `PHASE4_RELEASE_CHECKLIST.md`, and `PERFORMANCE_REPORT.md`.

## `d1331cb` — Phase 3: Graphics, Environment & Audio (2026-12-26)
- Added procedural/spatial `AudioManager` (`11,025 Hz` clips, indoor/outdoor low-pass muffling).
- Added atomic `GameSettingsData` persistence (Quality, Resolution, Fullscreen, VSync, Shadows, AA, Render Scale, Audio Volumes).
- Added crosswalks, traffic signs, playground, cloud layer, wet-road rain sheen, thunder SFX, facial details, and elderly walking cane.
- Standalone tests: **79 passed, 0 failed**.

## `6516edc` — Phase 2: Autonomous NPC Intelligence (2026-12-26)
- Implemented daily autonomous NPC routines, School→College→Graduated progression, jobs/salaries/promotions/unemployment/retirement, adult NPC-to-NPC romance & marriage, family links, player reputation modifiers, and NPC-to-NPC memory retrieval.
- Standalone tests: **73 passed, 0 failed**.

## `7715bb3` — Phase 1: Core Overhaul & Audit Fixes (2026-12-26)
- Registered Build Settings scenes, configured URP Low/Medium/High/Ultra assets, fixed childhood skip bug, added `Stress`/`Fitness`, `ConsequenceEngine`, 22-event catalog, Save/Load v2 (SHA-256 + `.bak` fallback), Smartphone UI, and Mobile Touch Overlay.
- Standalone tests: **52 passed, 0 failed**.

## `8eaf50e` — Pre-Overhaul Baseline (Backup Branch)
- Preserved on `backup/pre-overhaul-2026-12-26`.
