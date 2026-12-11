# LIFE: EVERY SECOND — Unity 6 Setup & Play Guide

## 1. Opening in Unity 6
1. Install **Unity Hub** and **Unity 6 (6000.0 LTS)** with **Universal Render Pipeline (URP)** support.
2. In Unity Hub, click **Add -> Add project from disk** and select:
   `e:\game\LifeEverySecond`
3. Unity will automatically resolve the packages in `Packages/manifest.json`:
   - `com.unity.render-pipelines.universal` (URP)
   - `com.unity.inputsystem` (Input System)
   - `com.unity.ai.navigation` (AI Navigation / NavMeshSurface)
   - `com.unity.ugui` & `com.unity.textmeshpro`
   - `com.unity.test-framework`
4. Open `Assets/_Project/Scenes/NavjeevanCity.unity` and press **Play**.
   - `GameBootstrap` automatically initializes `GameManager`, the 3D Navjeevan City neighbourhood, NavMesh, Day/Night lighting, Player character, Third-Person Camera, all 12 NPCs, and the Canvas HUD & menus.
   - Optional: Run **LIFE -> Setup Navjeevan City Scene & Config** from the top Unity menu to also generate editable `LifeGameConfig.asset` and `VisualThemeCatalog.asset` ScriptableObjects in `Assets/_Project/ScriptableObjects/ConfigData/`.

## 2. Controls (PC)
- **W / A / S / D**: Move
- **Mouse**: Orbit camera (scroll wheel zooms)
- **Left Shift**: Sprint (uses extra energy & hunger/thirst)
- **Space**: Jump
- **E**: Interact with NPCs, buildings, beds, kitchen, school, shop, hospital, workplace
- **Escape**: Pause menu / Close modal

## 3. Running Automated Simulation Tests
- **Inside Unity:** Open `Window -> General -> Test Runner -> EditMode` and run `SimulationTests`.
- **Standalone on Windows (without Unity):**
  ```powershell
  powershell -ExecutionPolicy Bypass -File e:\game\LifeEverySecond\Assets\Tests\StandaloneRunner\run_tests.ps1
  ```
