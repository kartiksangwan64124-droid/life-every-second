# LIFE: EVERY SECOND — Performance Report

**Date:** 2026-12-27  
**Target Hardware Detected:**
- **CPU / GPU:** `AMD Ryzen 5 7520U with Radeon Graphics` (`AMD Radeon(TM) Graphics`, `3709 MB` VRAM, `Direct3D 11.0`)
- **Target RAM Budget:** 8 GB RAM

---

## Measured Standalone Release Baseline (`LifeEverySecond.exe`)
| Metric | Measured Value | Notes |
|---|---|---|
| Build Size (Windows x86_64 Release) | **`130.22 MB`** | `136,546,174` bytes total |
| Startup RAM Working Set (10s probe) | **`277.77 MB`** | Well within 8 GB RAM budget |
| Startup CPU Time (10s probe) | **`1.33 s`** | Main Menu idle startup |
| Runtime Errors / Exceptions | **`0`** | Verified in `Logs/standalone_launch.log` |
| Live In-Game FPS | *Pending manual test* | Requires interactive playthrough with FPS counter / profiler |

---

## Optimizations Already Active
| Area | Implementation | File |
|---|---|---|
| Material Batching | Cached GPU-instanced URP Lit `MaterialPalette` | `Assets/_Project/Scripts/Unity/World/MaterialPalette.cs` |
| NPC Simulation LOD | 3-tier distance-based simulation (`Full`, `Simplified`, `Statistical`) | `Assets/_Project/Scripts/Simulation/NPC/NPCSystem.cs` |
| Audio Memory | Compact procedural clips generated at `11,025 Hz` | `Assets/_Project/Scripts/Unity/Audio/AudioManager.cs` |
| Cloud Layer | Shadow-casting/receiving disabled | `Assets/_Project/Scripts/Unity/World/DayNightCycleController.cs` |
| HUD Updates | Throttled to 5 Hz | `Assets/_Project/Scripts/Unity/UI/UIManager.cs` |
| Reflection Probe | Single `128`-resolution `OnAwake` probe | `Assets/_Project/Scripts/Unity/World/NavjeevanNeighborhoodBuilder.cs` |
| Scalable Presets | `Low`, `Medium`, `High`, `Ultra` URP pipeline assets + Render Scale (`50%–100%`) | `Assets/_Project/Settings/Navjeevan_URP_*.asset`, `GameSettingsData.cs` |
