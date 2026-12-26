# LIFE: EVERY SECOND — Build Guide (Windows PC & Android)

## 1. Prerequisites
- **Unity Hub** with **Unity `6000.7.0f1`** installed.
- **Required Modules:**
  - **Windows Build Support (Mono or IL2CPP)** for Windows PC builds.
  - **Android Build Support** (OpenJDK, Android SDK & NDK Tools) for Android APK/AAB builds.

> Note: On this development host, `C:\Program Files\Unity\Hub\Editor\6000.7.0f1` contains only `metadata.hub.json` and `modules.json` without `Unity.exe`. Install the Editor binary via Unity Hub before running the build steps below.

---

## 2. Opening & Verifying the Project
1. Add `e:\game\LifeEverySecond` in Unity Hub and open it with Unity `6000.7.0f1`.
2. Let Unity resolve packages from `Packages/manifest.json` (`URP 17.7.0`, `InputSystem 6.7.0`, `AI Navigation 2.0.17`, `uGUI 2.7.0`, `Test Framework 1.9.0`).
3. Confirm in **Project Settings -> Graphics** that `Navjeevan_URP_High` is assigned, and in **Project Settings -> Quality** that `Low`, `Medium`, `High`, and `Ultra` point to `Navjeevan_URP_Low/Medium/High/Ultra`.
4. Confirm in **File -> Build Profiles / Build Settings** that `Assets/_Project/Scenes/NavjeevanCity.unity` is checked at index `0`.
5. Run **Window -> General -> Test Runner -> EditMode -> Run All** to confirm all 8 NUnit tests in `SimulationTests` pass inside Unity.

---

## 3. Windows PC Standalone Build (`x86_64`)
1. Open **File -> Build Settings / Build Profiles** and select **Windows, Mac, Linux** -> **Windows x86_64**.
2. Verify Player Settings (already configured in `ProjectSettings/ProjectSettings.asset`):
   - Company Name: `Navjeevan Interactive`
   - Product Name: `LifeEverySecond`
   - Package/App Identifier: `com.navjeevan.lifeeverysecond`
   - Default Screen Resolution: `1920x1080`, `resizableWindow: 1`, `fullscreenMode: FullScreenWindow`
   - Active Input Handling: `Input System Package (New)`
3. Click **Build** and choose an output directory outside `Assets/` (e.g., `e:\game\Builds\Windows\LifeEverySecond.exe`).

**CLI Command (once `Unity.exe` is installed):**
```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.7.0f1\Editor\Unity.exe" -batchmode -quit -nographics -projectPath "e:\game\LifeEverySecond" -buildTarget Win64 -logFile "build_win.log"
```

---

## 4. Android Build (`APK` / `AAB`)
1. Switch Build Target to **Android**.
2. Verify pre-configured Android settings in `ProjectSettings/ProjectSettings.asset`:
   - Application Identifier: `com.navjeevan.lifeeverysecond`
   - Minimum API Level: `26` (Android 8.0+)
   - Target Architectures: `ARM64`
   - Default Quality Level: `Low` (`Navjeevan_URP_Low`) for smooth mobile performance
3. Mobile touch controls (`MobileControlsOverlay`) automatically activate when `Application.isMobilePlatform` is true.
4. Click **Build** to output `.apk` (for sideloading/testing) or enable **Build App Bundle (Google Play)** for `.aab`.
5. **Save Location:**
   - Windows: `%USERPROFILE%\AppData\LocalLow\Navjeevan Interactive\LifeEverySecond\Saves\`
   - Android: `Application.persistentDataPath/Saves/`
