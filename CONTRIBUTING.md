# Contributing to LIFE: EVERY SECOND

Thank you for your interest in contributing to **LIFE: EVERY SECOND**.

## Prerequisites
- **Unity `6000.7.0f1 (ea2b73bb28cf)`** with **Universal Render Pipeline (`17.7.0`)**
- Windows PowerShell (to run standalone pure-C# tests)

## Workflow
1. Fork the repository and create a feature branch from `main`.
2. Keep the pure C# simulation layer (`Assets/_Project/Scripts/Simulation/`) **free of `UnityEngine` references** (`noEngineReferences: true`).
3. Always commit matching `.meta` files for any added or moved Unity assets.
4. **Never commit** `Library/`, `Temp/`, `Obj/`, `Build/`, `Builds/`, `Logs/`, `UserSettings/`, `*.bak`, API keys, or `.env` files.
5. Never touch or delete backup branches (such as `backup/pre-overhaul-2026-12-26`).

## Verification Before Submitting a PR
1. Run the standalone C# simulation tests:
   ```powershell
   powershell -ExecutionPolicy Bypass -File "Assets/Tests/StandaloneRunner/run_tests.ps1"
   ```
2. Verify the project compiles cleanly in Unity `6000.7.0f1` and all NUnit EditMode tests (`Assets/Tests/EditMode/SimulationTests.cs`) pass.
3. Update relevant documentation (`TEST_REPORT.md`, `KNOWN_ISSUES.md`, `CHANGELOG.md`) if behavior changes.
4. Use clear commit messages (for example: `fix: ...`, `feat: ...`, `docs: ...`).
