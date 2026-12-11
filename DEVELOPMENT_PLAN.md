# LIFE: EVERY SECOND — Development Plan

**Engine:** Unity 6 (6000.0 LTS) • **Rendering:** Universal Render Pipeline (URP) • **Language:** C#  
**Setting:** Navjeevan City, India • **Genre:** 3D Open-World Human Life Simulation + Survival RPG

---

## Architecture Principles

1. **Pure Simulation / Rendering Separation:**  
   `LifeEverySecond.Simulation` (`noEngineReferences: true`) contains all deterministic rules, time, life stages, needs, health, economy, education, career, NPCs, importance-based NPC memory, natural relationships, random events, and versioned save/load.  
   `LifeEverySecond.Unity` binds that simulation to URP 3D, `Unity.InputSystem`, `Unity.AI.Navigation` (`NavMeshAgent`), procedural/replaceable Navjeevan City geometry, and Canvas HUD/menus.
2. **Fixed Simulation Timestep:**  
   Fixed tick accumulator (`SimulationConfig.FixedTickRealSeconds`) ensures predictable simulation pacing across framerates and speed multipliers (`Pause`, `1x`, `2x`, `5x`, `10x`).
3. **Tiered NPC Simulation:**  
   - **Full Tier (<= 35m):** Active `NavMeshAgent` pathing, dialogue, live animations, autonomous NPC-to-NPC chats.
   - **Simplified Tier (35m - 90m):** Coarse position/building updates on schedule transitions.
   - **Statistical Tier (> 90m):** Offscreen routine, needs, economy, and offscreen relationship updates.
4. **Replaceable Assets & Zero-Blocker Boot:**  
   `NavjeevanNeighborhoodBuilder` + `VisualThemeCatalogSO` use clean placeholder meshes/materials by default so the game is immediately playable on Play, while every building, character, and prop can be swapped via Inspector assets.

---

## Phased Delivery Roadmap

- **Phase 1: Project Setup & Architecture** — Unity 6 packages, assembly definitions (`Simulation`, `Unity`, `Editor`, `Tests`), core JSON codec, deterministic RNG, config.
- **Phase 2: Time & Life Cycle Systems** — Calendar, seasons, day/night cycle, speed control, all 12 life stages (Conception through Old Age & Death), prenatal interactive timeline + MVP 10-year-old start.
- **Phase 3: Character Stats, Needs, Health & Progression** — 8 physiological/mental needs, illness/recovery, skills, school/college/career paths, dynamic Indian rupee economy (INR).
- **Phase 4: World, NPC AI, Memory & Relationships** — Navjeevan City locations, 12 unique NPCs with daily schedules, importance-based memories, 5-axis relationships + age-appropriate romance guardrails + timeline.
- **Phase 5: Random Events & Save/Load** — 14+ data-driven Navjeevan events with immediate/long-term consequences, versioned multi-slot JSON save/load with atomic backups.
- **Phase 6: Standalone Automated Simulation Verification** — Compile and execute full C# simulation test suite via `.NET csc.exe` (and NUnit EditMode tests for Unity Test Runner).
- **Phase 7: 3D Player, Camera, Navjeevan Neighbourhood, NPC Agents & Full UI** — Third-person `InputSystem` movement, camera orbit/collision, procedural Navjeevan City 3D neighbourhood, `NavMeshAgent` NPCs, Main Menu, Character Creation, Prenatal Timeline UI, HUD, Dialogue, Relationships, Map, Inventory, Journal, Save Slots.
