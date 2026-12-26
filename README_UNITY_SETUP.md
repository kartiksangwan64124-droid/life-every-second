# LIFE: EVERY SECOND — Unity 6 Setup & Play Guide

## 1. Verified Engine & Package Requirements
- **Unity Version:** **Unity 6 (`6000.7.0f1`)** (matches `ProjectSettings/ProjectVersion.txt` and `Packages/manifest.json`)
- **Rendering:** Universal Render Pipeline (`com.unity.render-pipelines.universal` `17.7.0`)
- **Packages in `Packages/manifest.json`:**
  - `com.unity.render-pipelines.universal`: `17.7.0`
  - `com.unity.inputsystem`: `6.7.0`
  - `com.unity.ai.navigation`: `2.0.17`
  - `com.unity.ugui`: `2.7.0` (includes `Unity.TextMeshPro`)
  - `com.unity.test-framework`: `1.9.0`

## 2. Opening & Playing in Unity Editor
1. Install **Unity Hub** and **Unity `6000.7.0f1`** with **Windows Build Support** (and **Android Build Support** if building for Android).
2. In Unity Hub, click **Add -> Add project from disk** and select:
   `e:\game\LifeEverySecond`
3. Open `Assets/_Project/Scenes/NavjeevanCity.unity` (already registered as scene index `0` in `ProjectSettings/EditorBuildSettings.asset`) and press **Play**.
   - `GameBootstrap` automatically initializes `GameManager`, loads `Resources/Config/LifeGameConfig` and `VisualThemeCatalog`, builds Navjeevan City with enterable buildings, reflection probe, skybox, weather, NavMesh, Day/Night lighting, Player character, Third-Person Camera, all 12+ NPCs, and the TextMeshPro HUD, Smartphone, and Touch Controls.
   - Optional: Run **LIFE -> Setup Navjeevan City Scene & Config** from the Unity top menu to inspect/regenerate scene objects and URP/Config assets.

## 3. Controls (PC & Mobile)
### PC Controls
- **W / A / S / D** (or Arrow Keys): Move
- **Right-Click Drag** or **[Tab]** (lock cursor): Orbit camera (**Mouse Scroll**: zoom)
- **Left Shift**: Sprint (consumes extra energy, hunger, thirst; builds fitness)
- **Space**: Jump
- **E**: Interact with NPCs, building doors, furniture, beds, kitchen, school, shop, hospital, workplace, vehicles
- **I / R / M / C / J / P**: Bag & Finance / Relationships / City Map / Education & Career / Life Journal / Smartphone
- **Escape**: Pause menu / Close open modal

### Mobile / Touch Controls
- Automatically active on touch platforms (and toggleable in **Settings -> Mobile Touch Overlay** for desktop testing):
  - **Bottom-Left Virtual Joystick** + **Sprint** toggle
  - **Right-Side Camera Swipe Pad**
  - **Action Buttons**: Interact, Jump, Phone, Quick Panels, Pause

## 4. Optional External AI Dialogue Configuration
- The base game uses a complete deterministic, context/memory/personality-aware rule-based dialogue engine and **requires no API keys or internet connection**.
- To optionally enable an OpenAI-compatible LLM dialogue enhancement provider at runtime without storing secrets in source code, set the environment variable `LIFE_AI_API_KEY` (and optionally `LIFE_AI_ENDPOINT` / `LIFE_AI_MODEL`) or toggle it in **Settings**. All responses are validated and cannot alter critical simulation state directly.

## 5. Running Automated Simulation Tests
- **Inside Unity:** Open **Window -> General -> Test Runner -> EditMode** and run `LifeEverySecond.Tests` (`SimulationTests`).
- **Standalone on Windows (without Unity):**
  ```powershell
  powershell -ExecutionPolicy Bypass -File e:\game\LifeEverySecond\Assets\Tests\StandaloneRunner\run_tests.ps1
  ```
