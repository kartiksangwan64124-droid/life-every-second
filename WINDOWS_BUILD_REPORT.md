# LIFE: EVERY SECOND — Windows Build Report

**Date:** 2026-12-26  
**Project Path:** `E:\game\LifeEverySecond`  
**Git Branch:** `main` (Phase 3 commit: `d1331cb`; backup branch: `backup/pre-overhaul-2026-12-26` at `8eaf50e`)  
**Required Unity Version:** `6000.7.0f1 (ea2b73bb28cf)`  
**Target Platform:** Windows 64-bit Standalone (`Builds/Windows/LifeEverySecond.exe`)

---

## Build Status: **BLOCKED — Unity Editor Not Installed**

No Windows executable (`Builds/Windows/LifeEverySecond.exe`) has been generated yet.

### Verified Environment Checks
| Check | Result | Details |
|---|---|---|
| `Unity Hub.exe` | **MISSING** | Not found in `C:\Program Files\Unity Hub`, `AppData\Local\Programs\Unity Hub`, `C:\Program Files (x86)`, or `E:\` |
| `Unity.exe` (`6000.7.0f1`) | **MISSING** | `C:\Program Files\Unity\Hub\Editor\6000.7.0f1` contains only `metadata.hub.json` and `modules.json`; `editors-v2.json` is `{"schema_version":"v2","data":[]}` |
| `ProjectSettings/ProjectVersion.txt` | **VERIFIED** | `6000.7.0f1 (ea2b73bb28cf)` |
| `ProjectSettings/EditorBuildSettings.asset` | **VERIFIED** | `Assets/_Project/Scenes/NavjeevanCity.unity` registered & enabled at index `0` |
| Disk Space (`C:` / `E:`) | **VERIFIED** | `C:` has **15.92 GB free**; `E:` has **124.17 GB free** (install Unity Editor on `E:\`!) |
| CPU | **VERIFIED** | `AMD Ryzen 5 7520U with Radeon Graphics` |

---

## Exact Steps to Unblock Phase 4

1. **Install Unity Hub** from https://unity.com/download (or via `winget install Unity.UnityHub`).
2. **Change the Unity Editor install folder to `E:\`** (because `C:` only has 15.92 GB free):
   - In Unity Hub → **Settings → Installs → Installs location** → set to `E:\Unity\Editors`.
3. **Install Unity `6000.7.0f1 (ea2b73bb28cf)`**:
   - Open Unity Hub → **Installs → Install Editor → Archive** (or use `unityhub://6000.7.0f1/ea2b73bb28cf`).
   - Select modules:
     - **Windows Build Support (IL2CPP)** (recommended for release) or **Mono** (faster iteration; Visual Studio not required for Mono).
     - **Microsoft Visual Studio Community** (only needed if using IL2CPP C++ compilation).
     - **Documentation** (optional; skip to save disk space).
4. **Open `E:\game\LifeEverySecond`** in Unity Hub with `6000.7.0f1`.
5. Wait for initial asset import and script compilation, then reply **"Unity is installed"** so we can immediately run:
   - Live Unity compilation check & URP shader check.
   - All **10** NUnit EditMode tests via Unity Test Runner.
   - PlayMode QA across world, lifecycle, NPCs, UI, weather & audio.
   - Real FPS / RAM / CPU profiling on Ryzen 5 7520U.
   - Windows 64-bit Development + Release build to `Builds/Windows/LifeEverySecond.exe`.
   - Standalone executable clean-launch verification.

---

## Current Build Artifacts
| Artifact | Status |
|---|---|
| `Builds/Windows/LifeEverySecond.exe` (Development) | **NOT GENERATED** (blocked on Unity `6000.7.0f1`) |
| `Builds/Windows/LifeEverySecond.exe` (Release) | **NOT GENERATED** (blocked on Unity `6000.7.0f1`) |
