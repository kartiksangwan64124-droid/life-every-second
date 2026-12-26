# LIFE: EVERY SECOND — Performance Report

**Date:** 2026-12-26  
**Target Hardware Detected:**
- **CPU / GPU:** `AMD Ryzen 5 7520U with Radeon Graphics`
- **Free Disk:** `C:` 15.92 GB | `E:` 124.17 GB
- **Target RAM Budget:** 8 GB RAM

---

## Live Benchmark Status: **NOT MEASURED (Unity Editor Not Installed)**

No FPS, frame-time, CPU/GPU ms, or runtime RAM numbers are reported here because `Unity.exe` `6000.7.0f1` is not installed and no Windows build has been launched yet. No benchmark numbers have been fabricated.

---

## Optimizations Already Implemented in Code (Ready for Profiling)
| Area | Implementation | File |
|---|---|---|
| Material Batching | Cached GPU-instanced URP Lit `MaterialPalette` (avoids per-primitive `new Material(...)`) | `Assets/_Project/Scripts/Unity/World/MaterialPalette.cs` |
| NPC Simulation LOD | 3-tier distance-based simulation (`Full`, `Simplified`, `Statistical`) + event-driven daily life tick | `Assets/_Project/Scripts/Simulation/NPC/NPCSystem.cs` |
| Audio Memory | Compact procedural clips generated at `11,025 Hz` instead of `44,100 Hz` / uncompressed WAV packs | `Assets/_Project/Scripts/Unity/Audio/AudioManager.cs` |
| Cloud Layer | Shadow-casting and shadow-receiving disabled on all cloud primitives | `Assets/_Project/Scripts/Unity/World/DayNightCycleController.cs` |
| HUD Updates | Throttled to 5 Hz instead of per-frame string formatting | `Assets/_Project/Scripts/Unity/UI/UIManager.cs` |
| Reflection Probe | Single `128`-resolution `OnAwake` probe (no per-frame cubemap capture) | `Assets/_Project/Scripts/Unity/World/NavjeevanNeighborhoodBuilder.cs` |
| Scalable Graphics Presets | `Low`, `Medium`, `High`, `Ultra` URP pipeline assets + runtime Render Scale (`50%–100%`), AA (`0/2/4x`), Shadow Quality & VSync | `Assets/_Project/Settings/Navjeevan_URP_*.asset`, `GameSettingsData.cs` |

---

## Planned Measurement Matrix (Once Unity `6000.7.0f1` Is Installed)
| Preset | Render Scale | Shadows | Target FPS | Measured FPS | Measured RAM |
|---|---|---|---|---|---|
| Low | 75% | Off/Hard | Stable playable | *Pending* | *Pending* |
| Medium (Default) | 100% | Hard/Med | ~30 FPS | *Pending* | *Pending* |
| High | 100% | Soft/High | ~30 FPS | *Pending* | *Pending* |
| Ultra | 100% | Soft/High | Optional quality | *Pending* | *Pending* |
