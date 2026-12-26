# LIFE: EVERY SECOND — Test Report

**Date:** 2026-12-26  
**Branch:** `main` (Phase 1: `7715bb3`; Phase 2: `6516edc`; pre-overhaul backup branch: `backup/pre-overhaul-2026-12-26` at `8eaf50e`)

---

## 1. Automated Pure C# Simulation Tests (`run_tests.ps1`)
- **Command:** `powershell -ExecutionPolicy Bypass -File "e:\game\LifeEverySecond\Assets\Tests\StandaloneRunner\run_tests.ps1"`
- **Compiler:** `C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe`
- **Result:** **79 passed, 0 failed** (Exit Code `0`)

### Verified Coverage
| Category | Result | Details |
|---|---|---|
| Time & Seasons | PASS | Calendar rollover, Monsoon season transition |
| Prenatal -> Infancy -> Early Childhood -> School Age | PASS | Conception choices, Birth enters **Infancy (age 0)** without skipping childhood, Baby care/milestones, Early Childhood age 3 unlock, School Age age 6 |
| Needs (`Stress`, `Fitness` + 7 core) & Health | PASS | Hunger/energy decay, fitness exercise, sleep restore, illness movement & work penalties, hospital cure |
| NPC Intelligence & Memory | PASS | 12+ NPCs, extended personality axes, importance filter, Short-Term vs Long-Term memory tiering, contextual recall |
| Relationships & Safety | PASS | Trust/affection/respect/conflict, reconciliation reducing conflict, 18+ adult romance guardrail, marriage, welcoming a child NPC |
| Dialogue Provider & Validator | PASS | `DialogueResponseValidator` rejects state-mutation payloads (`set_cash(...)`), invalid external AI falls back cleanly to `RuleBasedDialogueProvider` |
| Education, Career & Economy | PASS | Class/homework/exam productivity scaling, Bank deposit/withdraw, Ashoka Apartment rent, Engineer career & shift pay, quit job, retirement pension |
| Events, Queue & Consequences | PASS | 22-event catalog, queue duplicate prevention, decision tag (`HonestCitizen`), delayed consequence scheduling, interview modifier boost |
| Weather & Vehicles | PASS | Monsoon weather update, Bicycle purchase & speed multiplier |
| Save/Load v2 Integrity & Edge Cases | PASS | SHA-256 checksum envelope, `.bak` automatic fallback on corrupted primary JSON, missing slot rejection, invalid event choice index clamping |
| **Phase 2: Autonomous NPC Life & Daily Routines** | PASS | Needs/emotions update, daily school skill growth, School -> College -> Graduated progression with graduation memory |
| **Phase 2: NPC Employment & Retirement** | PASS | Employed NPC daily salary wallet growth, skill-based promotion & salary raise, graceful retirement at age 65+ |
| **Phase 2: NPC Family & Social Intelligence** | PASS | Initial married parents (`npc_father`/`npc_mother`) & child (`npc_sister`) links, friendship bond building, adult non-family romance & autonomous marriage, `RecallMemoriesInvolving` |
| **Phase 2: Player Reputation Effects** | PASS | Higher player reputation yields stronger trust gains during NPC interactions |
| **Phase 2: Save/Load v2 NPC Fields** | PASS | Round-trip preserves `EducationLevel`, `IsMarried`, `PartnerNpcId`, `CareerLevel`, `MonthlySalaryINR`, and `ChildrenNpcIds` |
| **Phase 3: Graphics, Display & Audio Settings** | PASS | `GameSettingsData` clamps invalid values, sanitizes AA, persists Resolution/Fullscreen/VSync/RenderScale/Volumes atomically, and recovers defaults from corrupted JSON |

---

## 2. Static Asset & Meta GUID Audit
- **Total unique `.meta` GUIDs under `Assets/`:** `102`
- **Missing `.meta` files:** `0`
- **Duplicate GUIDs:** `0`

---

## 3. Tests Not Executable in Current Environment
| Check | Status | Reason |
|---|---|---|
| Unity `6000.7.0f1` Editor compile (`LifeEverySecond.Unity`, `LifeEverySecond.Editor`) | NOT EXECUTABLE | `Unity.exe` and `Editor/Data/Managed/` DLLs are not installed on this host |
| Unity NUnit EditMode Test Runner (`Assets/Tests/EditMode/SimulationTests.cs`) | NOT EXECUTABLE | Requires Unity Editor Test Runner (10 NUnit tests updated and ready) |
| Play Mode visual/runtime verification | NOT EXECUTABLE | Requires Unity Editor |
| Windows Standalone build (`LifeEverySecond.exe`) | NOT EXECUTABLE | Requires Unity Editor |
| Android build (`.apk` / `.aab`) | NOT EXECUTABLE | Requires Unity Editor + Android Build Support |
