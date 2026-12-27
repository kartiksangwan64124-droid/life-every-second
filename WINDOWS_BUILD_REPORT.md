# LIFE: EVERY SECOND — Windows Build Report

**Date:** 2026-12-27  
**Project Path:** `E:\game\LifeEverySecond`  
**Git Branch:** `main` (Phase 5 commit pushed: `1fdb08b`)  
**Unity Version:** `6000.7.0f1 (ea2b73bb28cf)`  
**Target Platform:** Windows 64-bit Standalone (`x86_64`, Release, Mono, Development Disabled)

---

## Build Status: **SUCCEEDED (`0` Errors)**

- **Build Script:** `Assets/_Project/Scripts/Editor/WindowsBuildEditor.cs` (`BuildWindowsReleaseFromBatch`)
- **Build Log:** `Logs/windows_build.log`
- **Scenes Included:**
  - `[0]` `Assets/_Project/Scenes/MainMenu.unity`
  - `[1]` `Assets/_Project/Scenes/NavjeevanCity.unity`
- **Result:** `Succeeded` (`errors=0`, `warnings=210`, `durationSec=784.83`)
- **Executable Path:** `E:\game\LifeEverySecond\Builds\Windows\LifeEverySecond.exe` (`575,488` bytes)
- **Total Build Size:** `130.22 MB` (`136,546,174` bytes)

---

## Standalone Executable Launch Test (`Logs/standalone_launch.log`)
- **Alive After 10s:** `True` (clean startup, no crash; stopped manually after 10s probe)
- **Runtime Errors / Exceptions:** `0`
- **Graphics API / GPU:** `Direct3D 11.0 [level 11.1]` — `AMD Radeon(TM) Graphics (ID=0x1506)` (`3709 MB` VRAM)
- **Physics:** `PhysX 4.1.2` (Multi-Threaded)
- **Input System:** `Initialized` (`Windows.Gaming.Input`)
- **Measured Working Set RAM (Main Menu startup):** `277.77 MB`
- **Measured CPU Time (10s):** `1.33 s`

---

## Remaining Manual Verification
- Interactive GUI click-through inside the running `LifeEverySecond.exe`: clicking Main Menu buttons, entering Navjeevan City, WASD movement, camera orbit, interacting with NPCs, checking audio volume/indoor muffling, saving/reopening, and measuring live FPS during movement & rain.
