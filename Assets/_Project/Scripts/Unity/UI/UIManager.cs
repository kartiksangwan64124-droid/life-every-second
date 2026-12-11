using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using LifeEverySecond.Simulation.Character;
using LifeEverySecond.Simulation.Core;
using LifeEverySecond.Simulation.Events;
using LifeEverySecond.Simulation.LifeCycle;
using LifeEverySecond.Simulation.NPC;
using LifeEverySecond.Simulation.Progression;
using LifeEverySecond.Simulation.Save;
using LifeEverySecond.Simulation.Time;
using LifeEverySecond.Simulation.World;
using LifeEverySecond.Unity.Core;
using LifeEverySecond.Unity.World;

namespace LifeEverySecond.Unity.UI
{
    public class UIManager : MonoBehaviour
    {
        private Canvas _canvas;
        private Font _font;

        // Top-level Screen Panels
        private GameObject _mainMenuPanel;
        private GameObject _charCreatePanel;
        private GameObject _prenatalPanel;
        private GameObject _hudPanel;
        private GameObject _pausePanel;
        private GameObject _modalPanel;
        private GameObject _deathPanel;

        // HUD References
        private Text _hudTopStats;
        private Text _hudClock;
        private Text _hudZone;
        private Text _hudNeedsText;
        private Text _hudPromptText;
        private Text _toastText;
        private float _toastTimer;

        // Character Creation State
        private InputField _nameInput;
        private GenderOption _selectedGender = GenderOption.Male;
        private StartingLifeMode _selectedStartMode = StartingLifeMode.MvpAgeTen;
        private Text _genderBtnText;
        private Text _modeBtnText;

        // Prenatal State
        private int _prenatalPhaseIndex = 0;
        private Text _prenatalTitle;
        private Text _prenatalDesc;
        private Transform _prenatalChoicesContainer;

        // Modal Dynamic Container
        private Text _modalTitle;
        private Transform _modalBody;

        // Death Panel
        private Text _deathSummaryText;

        private void Awake()
        {
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (_font == null) _font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            BuildCanvasHierarchy();
        }

        private void Update()
        {
            if (_toastTimer > 0f)
            {
                _toastTimer -= Time.deltaTime;
                if (_toastTimer <= 0f && _toastText != null)
                {
                    _toastText.transform.parent.gameObject.SetActive(false);
                }
            }

            if (_hudPanel != null && _hudPanel.activeSelf && GameManager.Instance != null && GameManager.Instance.Simulation != null)
            {
                RefreshGameplayHud();
                HandleHudHotkeys();
            }
        }

        private void HandleHudHotkeys()
        {
            if (_modalPanel.activeSelf || _pausePanel.activeSelf) return;
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.iKey.wasPressedThisFrame) OpenInventoryPanel();
            else if (kb.rKey.wasPressedThisFrame) OpenRelationshipsPanel();
            else if (kb.mKey.wasPressedThisFrame) OpenMapPanel();
            else if (kb.cKey.wasPressedThisFrame) OpenEducationCareerPanel();
            else if (kb.jKey.wasPressedThisFrame) OpenJournalPanel();
        }

        public void ShowMainMenu()
        {
            HideAllScreens();
            _mainMenuPanel.SetActive(true);
            if (GameManager.Instance != null) GameManager.Instance.SetGameplayInputActive(false);
        }

        public void ShowCharacterCreation()
        {
            HideAllScreens();
            _charCreatePanel.SetActive(true);
            if (GameManager.Instance != null) GameManager.Instance.SetGameplayInputActive(false);
        }

        public void ShowPrenatalTimeline()
        {
            HideAllScreens();
            _prenatalPhaseIndex = 0;
            _prenatalPanel.SetActive(true);
            RenderPrenatalPhase();
        }

        public void ShowGameplayHUD()
        {
            HideAllScreens();
            _hudPanel.SetActive(true);
            if (GameManager.Instance != null) GameManager.Instance.SetGameplayInputActive(true);
        }

        public void TogglePauseMenu()
        {
            if (_modalPanel.activeSelf)
            {
                CloseModal();
                return;
            }
            if (!_hudPanel.activeSelf && !_pausePanel.activeSelf) return;

            bool openPause = !_pausePanel.activeSelf;
            _pausePanel.SetActive(openPause);
            if (GameManager.Instance != null)
            {
                GameManager.Instance.SetGameplayInputActive(!openPause);
                if (openPause) GameManager.Instance.SetSimulationSpeed(SimulationSpeed.Paused);
                else GameManager.Instance.SetSimulationSpeed(SimulationSpeed.Normal1x);
            }
        }

        public void SetInteractionPrompt(string prompt)
        {
            if (_hudPromptText == null) return;
            bool show = !string.IsNullOrEmpty(prompt);
            _hudPromptText.transform.parent.gameObject.SetActive(show);
            if (show) _hudPromptText.text = prompt;
        }

        public void ShowNotificationToast(string message)
        {
            if (_toastText == null || string.IsNullOrEmpty(message)) return;
            _toastText.text = message;
            _toastText.transform.parent.gameObject.SetActive(true);
            _toastTimer = 4.0f;
        }

        public void ShowDeathSummary(string cause)
        {
            HideAllScreens();
            _deathPanel.SetActive(true);
            var sim = GameManager.Instance.Simulation;
            _deathSummaryText.text = string.Format(
                "{0}\nLived to Age {1}\nCause: {2}\nFinal Net Worth: Rs. {3:0}\nCareer: {4}\nDecisions Recorded: {5}",
                sim.Stats.FullName,
                sim.LifeCycle.AgeYears,
                cause,
                sim.Economy.NetWorthINR,
                sim.Career.CurrentCareer,
                sim.DecisionHistory.Count
            );
        }

        public void OpenDialogue(string npcId)
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Simulation == null) return;
            var npc = gm.Simulation.NPCs.GetById(npcId);
            if (npc == null) return;

            OpenModal(npc.FullName + " — " + npc.RoleLabel);
            RenderDialogueContent(npc, null);
        }

        public void ShowEventModal(GameEventDefinition ev)
        {
            if (ev == null) return;
            OpenModal("[" + ev.Category + "] " + ev.Title);
            AddModalText(ev.Description, 17, Color.white);

            for (int i = 0; i < ev.Choices.Count; i++)
            {
                int idx = i;
                AddModalButton(ev.Choices[i].Label, new Color(0.18f, 0.44f, 0.72f), delegate
                {
                    string outcome = GameManager.Instance.Simulation.ResolveActiveEventChoice(idx);
                    CloseModal();
                    ShowNotificationToast(outcome);
                });
            }
        }

        public void OpenBuildingContextMenu(BuildingPortal portal)
        {
            var gm = GameManager.Instance;
            var sim = gm.Simulation;
            OpenModal(portal.buildingDisplayName);

            switch (portal.actionType)
            {
                case BuildingActionType.HomeRestAndCare:
                    AddModalText("Your family home in Navjeevan Enclave.", 16, Color.white);
                    AddModalButton("Sleep 8 Hours", new Color(0.24f, 0.44f, 0.75f), delegate { ShowNotificationToast(sim.SleepForHours(8)); CloseModal(); });
                    AddModalButton("Eat Home Meal", new Color(0.24f, 0.62f, 0.36f), delegate
                    {
                        sim.Needs.ApplyDeltas(hunger: 48f, thirst: 40f, energy: 10f, mental: 5f);
                        sim.AdvanceSimMinutes(25);
                        ShowNotificationToast("Had a warm home meal!");
                        CloseModal();
                    });
                    AddModalButton("Take Shower (+Hygiene)", new Color(0.20f, 0.62f, 0.72f), delegate { ShowNotificationToast(sim.WashUpAtHome()); CloseModal(); });
                    break;

                case BuildingActionType.ShopKirana:
                    AddModalText(string.Format("Gupta Kirana & Tiffin | Cash: Rs. {0:0}", sim.Economy.CashINR), 16, new Color(1f, 0.88f, 0.52f));
                    var items = sim.Inventory.GetShopCatalog();
                    for (int i = 0; i < items.Count; i++)
                    {
                        ItemDefinition item = items[i];
                        float price = sim.Economy.AdjustForInflation(item.BasePriceINR);
                        AddModalButton(string.Format("Buy {0} (Rs. {1:0})", item.Name, price), new Color(0.26f, 0.42f, 0.56f), delegate
                        {
                            ShowNotificationToast(sim.BuyItem(item.Id) ? "Purchased " + item.Name : "Not enough money!");
                            OpenBuildingContextMenu(portal);
                        });
                    }
                    break;

                case BuildingActionType.SchoolStudy:
                    OpenEducationCareerPanel();
                    break;

                case BuildingActionType.HospitalCare:
                    AddModalText(string.Format("Physical Health: {0:0}% | Condition: {1}", sim.Health.PhysicalHealth, sim.Health.CurrentIllness), 16, Color.white);
                    AddModalButton("Consult Dr. Vikram & Treat (Rs. 150 / Free under 18)", new Color(0.75f, 0.24f, 0.28f), delegate
                    {
                        ShowNotificationToast(sim.VisitHospitalForTreatment());
                        CloseModal();
                    });
                    break;

                case BuildingActionType.WorkplaceCareer:
                    OpenEducationCareerPanel();
                    break;

                default:
                    AddModalText("Relax in Gulmohar Park or explore nearby neighbours.", 16, Color.white);
                    AddModalButton("Rest on Park Bench (+Energy/+Mood)", new Color(0.20f, 0.58f, 0.34f), delegate
                    {
                        sim.Needs.ApplyDeltas(energy: 14f, mental: 14f);
                        sim.AdvanceSimMinutes(30);
                        ShowNotificationToast("Feeling refreshed!");
                        CloseModal();
                    });
                    break;
            }
        }

        private void RenderDialogueContent(NPCProfile npc, InteractionOutcome lastOutcome)
        {
            ClearModalBody();
            var sim = GameManager.Instance.Simulation;
            var rel = sim.Relationships.Get(npc.Id);
            var mems = sim.NpcMemories.RecallMemories(npc.Id, 3);

            AddModalText(string.Format("Age: {0} | Mood: {1} | Activity: {2}", npc.AgeYears, npc.Emotion, npc.CurrentActivity), 14, new Color(0.75f, 0.90f, 1f));
            AddModalText("Goal: " + npc.Personality.PersonalGoal, 13, new Color(0.8f, 0.8f, 0.85f));

            if (rel != null)
            {
                AddModalText(string.Format("Relationship [{0}] — Trust: {1:0} | Affection: {2:0} | Respect: {3:0} | Familiarity: {4:0}",
                    rel.Type, rel.Trust, rel.Affection, rel.Respect, rel.Familiarity), 14, new Color(1f, 0.85f, 0.45f));
            }

            if (lastOutcome != null)
            {
                AddModalText(string.Format("{0}: \"{1}\"", npc.FullName, lastOutcome.NpcReply), 16, new Color(0.60f, 1f, 0.72f));
            }
            else if (mems.Count > 0)
            {
                AddModalText("Latest Memory: " + mems[0].Summary, 14, new Color(0.88f, 0.82f, 1f));
            }

            AddDialogueActionButton(npc, "Friendly Chat", PlayerInteractionAction.FriendlyChat, new Color(0.20f, 0.48f, 0.78f));
            AddDialogueActionButton(npc, "Help Out (+Trust & Memory)", PlayerInteractionAction.HelpTask, new Color(0.20f, 0.62f, 0.40f));
            AddDialogueActionButton(npc, "Share a Joke", PlayerInteractionAction.ShareJoke, new Color(0.28f, 0.56f, 0.68f));
            if (sim.Inventory.GetQuantity("mithai_box") > 0)
            {
                AddModalButton("Give Sweets Gift Box (from Inventory)", new Color(0.82f, 0.52f, 0.18f), delegate
                {
                    if (sim.Inventory.ConsumeItem("mithai_box", 1))
                    {
                        var outc = sim.NPCs.InteractWithPlayer(npc.Id, PlayerInteractionAction.GiveGift, sim.LifeCycle.AgeYears, sim.Needs, sim.Time.TotalSimMinutes, sim.Time.Current.FormatDate());
                        RenderDialogueContent(npc, outc);
                    }
                });
            }
            AddDialogueActionButton(npc, "Ask About Shared Memories", PlayerInteractionAction.AskAboutMemories, new Color(0.45f, 0.36f, 0.72f));
            AddDialogueActionButton(npc, "Insult (-Trust & Negative Memory)", PlayerInteractionAction.Insult, new Color(0.72f, 0.20f, 0.25f));

            if (sim.LifeCycle.CanRomanceAdult && npc.AgeYears >= 18 && !npc.IsFamily)
            {
                AddModalButton("Express Romantic Interest (18+)", new Color(0.80f, 0.25f, 0.52f), delegate
                {
                    string msg;
                    sim.Relationships.TryDevelopAdultRomance(npc.Id, sim.LifeCycle.AgeYears, npc.AgeYears, out msg);
                    ShowNotificationToast(msg);
                    RenderDialogueContent(npc, null);
                });
            }
        }

        private void AddDialogueActionButton(NPCProfile npc, string label, PlayerInteractionAction action, Color color)
        {
            AddModalButton(label, color, delegate
            {
                var sim = GameManager.Instance.Simulation;
                var outcome = sim.NPCs.InteractWithPlayer(npc.Id, action, sim.LifeCycle.AgeYears, sim.Needs, sim.Time.TotalSimMinutes, sim.Time.Current.FormatDate());
                sim.AdvanceSimMinutes(15);
                RenderDialogueContent(npc, outcome);
            });
        }

        public void OpenInventoryPanel()
        {
            var sim = GameManager.Instance.Simulation;
            OpenModal("Backpack & Finances (Rs. " + ((int)sim.Economy.CashINR) + ")");
            AddModalText(string.Format("Cash: Rs. {0:0} | Bank: Rs. {1:0} | Debt: Rs. {2:0}", sim.Economy.CashINR, sim.Economy.BankSavingsINR, sim.Economy.DebtINR), 15, new Color(0.6f, 1f, 0.7f));
            if (sim.Economy.CashINR >= 100f)
            {
                AddModalButton("Deposit Rs. 100 to Bank", new Color(0.2f, 0.55f, 0.45f), delegate { sim.Economy.DepositToBank(100f); OpenInventoryPanel(); });
            }
            if (sim.LifeCycle.AgeYears >= 18)
            {
                AddModalButton("Take Rs. 2,000 Emergency Loan", new Color(0.62f, 0.36f, 0.18f), delegate { sim.Economy.TakeLoan(2000f, "Personal loan"); OpenInventoryPanel(); });
                if (sim.Economy.DebtINR > 0f && sim.Economy.CashINR >= 500f)
                {
                    AddModalButton("Repay Rs. 500 Debt", new Color(0.22f, 0.58f, 0.50f), delegate { sim.Economy.RepayDebt(500f); OpenInventoryPanel(); });
                }
            }

            if (sim.Inventory.Slots.Count == 0)
            {
                AddModalText("Backpack is empty. Visit Gupta Kirana Shop!", 14, Color.gray);
            }
            else
            {
                for (int i = 0; i < sim.Inventory.Slots.Count; i++)
                {
                    var slot = sim.Inventory.Slots[i];
                    var def = sim.Inventory.GetDefinition(slot.ItemId);
                    if (def == null) continue;
                    AddModalButton(string.Format("Use {0} (x{1})", def.Name, slot.Quantity), new Color(0.24f, 0.42f, 0.68f), delegate
                    {
                        sim.UseInventoryItem(def.Id);
                        ShowNotificationToast("Used " + def.Name);
                        OpenInventoryPanel();
                    });
                }
            }
        }

        public void OpenRelationshipsPanel()
        {
            var sim = GameManager.Instance.Simulation;
            OpenModal("Relationships & Memories");
            var rels = sim.Relationships.GetAll();
            for (int i = 0; i < rels.Count; i++)
            {
                var r = rels[i];
                var npc = sim.NPCs.GetById(r.TargetNpcId);
                string name = npc != null ? npc.FullName : r.TargetNpcId;
                var mems = sim.NpcMemories.RecallMemories(r.TargetNpcId, 1);
                string memNote = mems.Count > 0 ? " | Memory: " + mems[0].Summary : "";
                string timelineNote = r.Timeline.Count > 0 ? " | Timeline: " + r.Timeline[0] : "";
                AddModalText(string.Format("{0} [{1}] — Bond {2:0} (Trust {3:0}, Affection {4:0}, Respect {5:0}){6}{7}",
                    name, r.Type, r.OverallBond, r.Trust, r.Affection, r.Respect, memNote, timelineNote), 13, Color.white);
            }
        }

        public void OpenMapPanel()
        {
            var sim = GameManager.Instance.Simulation;
            OpenModal("Navjeevan City Map (Click to Fast-Walk/Focus)");
            var locs = sim.World.GetAllLocations();
            for (int i = 0; i < locs.Count; i++)
            {
                WorldLocationInfo loc = locs[i];
                AddModalButton(string.Format("{0} [{1}]", loc.DisplayName, loc.Category), new Color(0.22f, 0.40f, 0.62f), delegate
                {
                    GameManager.Instance.TeleportPlayer(new Vector3(loc.EntrancePosition.X, 0.1f, loc.EntrancePosition.Z));
                    CloseModal();
                    ShowNotificationToast("Arrived at " + loc.DisplayName);
                });
            }
        }

        public void OpenEducationCareerPanel()
        {
            var sim = GameManager.Instance.Simulation;
            OpenModal("Education & Career");
            AddModalText(string.Format("Age: {0} | School Grade: {1} | Exam Avg: {2:0}% | Career: {3} (Lvl {4})",
                sim.LifeCycle.AgeYears, sim.Education.SchoolGradeLevel, sim.Education.ExamAverage, sim.Career.CurrentCareer, sim.Career.CareerLevel), 14, Color.white);
            AddModalText(string.Format("Skills — Math: {0:0} | Sci: {1:0} | Comm: {2:0} | Code: {3:0} | Fin: {4:0} | Med: {5:0}",
                sim.Education.GetSkill("Mathematics"), sim.Education.GetSkill("Science"),
                sim.Education.GetSkill("Communication"), sim.Education.GetSkill("Coding"),
                sim.Education.GetSkill("Finance"), sim.Education.GetSkill("Medicine")), 12, new Color(0.75f, 0.90f, 1f));

            if (sim.LifeCycle.CanAttendCollege && sim.Education.GraduatedHighSchool && !sim.Education.IsEnrolledCollege && sim.Education.CompletedDegree == CollegeDegree.None)
            {
                CollegeDegree[] degrees = new CollegeDegree[] { CollegeDegree.BTech, CollegeDegree.MBBS, CollegeDegree.BCom, CollegeDegree.BA, CollegeDegree.BEd };
                for (int i = 0; i < degrees.Length; i++)
                {
                    CollegeDegree deg = degrees[i];
                    AddModalButton("Enroll College: " + deg, new Color(0.32f, 0.44f, 0.72f), delegate
                    {
                        sim.Education.EnrollCollege(deg);
                        ShowNotificationToast("Enrolled in " + deg + "!");
                        OpenEducationCareerPanel();
                    });
                }
            }

            if (sim.LifeCycle.CanAttendSchool)
            {
                AddModalButton("Attend School Class", new Color(0.20f, 0.52f, 0.78f), delegate
                {
                    ShowNotificationToast(sim.Education.AttendClass(sim.Stats.Intelligence));
                    sim.AdvanceSimMinutes(90);
                    OpenEducationCareerPanel();
                });
                AddModalButton("Complete Homework", new Color(0.26f, 0.60f, 0.44f), delegate
                {
                    ShowNotificationToast(sim.Education.DoHomework(sim.Stats.Discipline));
                    sim.AdvanceSimMinutes(45);
                    OpenEducationCareerPanel();
                });
                AddModalButton("Take School Exam", new Color(0.68f, 0.46f, 0.18f), delegate
                {
                    float score = sim.Education.TakeExam(sim.Stats.Intelligence, sim.Rng);
                    sim.AdvanceSimMinutes(60);
                    ShowNotificationToast(string.Format("Exam Score: {0:0}%!", score));
                    OpenEducationCareerPanel();
                });
            }

            if (sim.LifeCycle.CanWorkJob)
            {
                if (sim.Career.CurrentCareer != CareerPath.None)
                {
                    AddModalButton("Work Full Shift (+Salary)", new Color(0.18f, 0.65f, 0.42f), delegate
                    {
                        float pay = sim.Career.WorkShift(sim.Economy, sim.Education);
                        sim.AdvanceSimMinutes(480);
                        ShowNotificationToast(string.Format("Earned Rs. {0:0}!", pay));
                        OpenEducationCareerPanel();
                    });
                }

                CareerPath[] paths = new CareerPath[]
                {
                    CareerPath.Shopkeeper, CareerPath.Freelancer, CareerPath.Teacher,
                    CareerPath.Engineer, CareerPath.Doctor, CareerPath.PoliceOfficer,
                    CareerPath.GovernmentEmployee, CareerPath.BusinessOwner
                };
                for (int i = 0; i < paths.Length; i++)
                {
                    CareerPath path = paths[i];
                    AddModalButton("Apply: " + path, new Color(0.32f, 0.36f, 0.52f), delegate
                    {
                        string msg;
                        sim.Career.TakeJob(path, sim.LifeCycle.AgeYears, sim.Education, sim.Stats.Reputation, sim.Economy, out msg);
                        ShowNotificationToast(msg);
                        OpenEducationCareerPanel();
                    });
                }
            }
        }

        public void OpenJournalPanel()
        {
            var sim = GameManager.Instance.Simulation;
            OpenModal("Life Journal & Event History");
            for (int i = 0; i < Mathf.Min(18, sim.Journal.Count); i++)
            {
                AddModalText(sim.Journal[i], 13, new Color(0.88f, 0.90f, 0.95f));
            }
        }

        public void OpenSaveLoadPanel(bool fromMainMenu)
        {
            OpenModal("Save & Load Slots");
            if (!fromMainMenu && GameManager.Instance.Simulation != null)
            {
                string[] manualSlots = new string[] { "slot_1", "slot_2", "slot_3" };
                for (int i = 0; i < manualSlots.Length; i++)
                {
                    string s = manualSlots[i];
                    AddModalButton("Save to " + s, new Color(0.18f, 0.58f, 0.40f), delegate
                    {
                        string err;
                        if (!GameManager.Instance.SaveToSlot(s, out err)) ShowNotificationToast("Error: " + err);
                        OpenSaveLoadPanel(false);
                    });
                }
            }

            var existing = GameManager.Instance.GetSaveSlots();
            if (existing.Count == 0)
            {
                AddModalText("No saved lives found yet.", 14, Color.gray);
            }
            else
            {
                for (int i = 0; i < existing.Count; i++)
                {
                    SaveSlotMetadata meta = existing[i];
                    AddModalButton(string.Format("Load {0}: {1} (Age {2}, Rs.{3:0}, {4})",
                        meta.SlotId, meta.PlayerName, meta.AgeYears, meta.CashINR, meta.SavedDateText),
                        new Color(0.24f, 0.44f, 0.72f), delegate
                        {
                            string err;
                            if (!GameManager.Instance.LoadFromSlot(meta.SlotId, out err)) ShowNotificationToast("Load failed: " + err);
                        });
                }
            }
        }

        private void RenderPrenatalPhase()
        {
            ClearChildren(_prenatalChoicesContainer);
            var phases = PrenatalTimelineData.CreateTimeline();
            var gm = GameManager.Instance;

            if (_prenatalPhaseIndex >= phases.Count)
            {
                _prenatalTitle.text = "Welcome to Navjeevan City!";
                _prenatalDesc.text = "Your early childhood foundation is set. Ready to step out into the 3D neighbourhood at Age 10 (or play from Infancy)?";
                CreateButton(_prenatalChoicesContainer, "Begin Childhood Exploration (Age 10)", new Color(0.18f, 0.62f, 0.42f), delegate
                {
                    gm.Simulation.LifeCycle.CompletePrenatalToSchoolAge(10);
                    gm.Simulation.Education.EnsureEnrolledForAge(10);
                    gm.Simulation.Economy.EarnMoney(250f, "Starting pocket money");
                    ShowGameplayHUD();
                }, 46f);
                return;
            }

            PrenatalPhaseInfo phase = phases[_prenatalPhaseIndex];
            gm.Simulation.LifeCycle.AdvancePrenatalStage(phase.Stage);
            _prenatalTitle.text = phase.Title;
            _prenatalDesc.text = phase.Description;

            for (int i = 0; i < phase.Choices.Count; i++)
            {
                PrenatalChoice choice = phase.Choices[i];
                CreateButton(_prenatalChoicesContainer, choice.Label, new Color(0.22f, 0.46f, 0.76f), delegate
                {
                    gm.Simulation.ApplyPrenatalChoice(phase, choice);
                    _prenatalPhaseIndex++;
                    RenderPrenatalPhase();
                }, 44f);
            }
        }

        private void RefreshGameplayHud()
        {
            var sim = GameManager.Instance.Simulation;
            _hudTopStats.text = string.Format("{0}  |  Age {1} ({2})  |  Rs. {3:0}",
                sim.Stats.FullName,
                sim.LifeCycle.AgeYears,
                LifeCycleSystem.GetStageDisplayName(sim.LifeCycle.CurrentStage),
                sim.Economy.CashINR);

            _hudClock.text = string.Format("{0}  {1}  ({2})  [{3}]",
                sim.Time.Current.FormatDate(),
                sim.Time.Current.FormatClock(),
                sim.Time.Current.GetSeason(),
                sim.Time.Speed);

            _hudZone.text = "Zone: " + sim.World.GetLocation(sim.World.PlayerCurrentZone).DisplayName;

            _hudNeedsText.text = string.Format(
                "Health:  {0:0}%  {1}\nHunger:  {2:0}%\nThirst:  {3:0}%\nEnergy:  {4:0}%\nSleep:   {5:0}%\nHygiene: {6:0}%\nMood:    {7:0}%\nSocial:  {8:0}%",
                sim.Health.PhysicalHealth,
                sim.Health.CurrentIllness != IllnessType.None ? "(" + sim.Health.CurrentIllness + ")" : "",
                sim.Needs.Hunger,
                sim.Needs.Thirst,
                sim.Needs.Energy,
                sim.Needs.Sleep,
                sim.Needs.Hygiene,
                sim.Needs.MentalWellbeing,
                sim.Needs.SocialConnection
            );
        }

        private void OpenModal(string title)
        {
            ClearModalBody();
            _modalTitle.text = title;
            _modalPanel.SetActive(true);
            if (GameManager.Instance != null) GameManager.Instance.SetGameplayInputActive(false);
        }

        private void CloseModal()
        {
            _modalPanel.SetActive(false);
            if (_hudPanel.activeSelf && !_pausePanel.activeSelf)
            {
                if (GameManager.Instance != null) GameManager.Instance.SetGameplayInputActive(true);
            }
        }

        private void ClearModalBody()
        {
            ClearChildren(_modalBody);
        }

        private static void ClearChildren(Transform t)
        {
            if (t == null) return;
            for (int i = t.childCount - 1; i >= 0; i--)
            {
                Destroy(t.GetChild(i).gameObject);
            }
        }

        private void AddModalText(string text, int size, Color color)
        {
            CreateText(_modalBody, text, size, color, TextAnchor.MiddleLeft);
        }

        private void AddModalButton(string label, Color color, Action onClick)
        {
            CreateButton(_modalBody, label, color, onClick, 40f);
        }

        private void HideAllScreens()
        {
            _mainMenuPanel.SetActive(false);
            _charCreatePanel.SetActive(false);
            _prenatalPanel.SetActive(false);
            _hudPanel.SetActive(false);
            _pausePanel.SetActive(false);
            _modalPanel.SetActive(false);
            _deathPanel.SetActive(false);
        }

        private void BuildCanvasHierarchy()
        {
            var cObj = new GameObject("LifeCanvas");
            cObj.transform.SetParent(transform, false);
            _canvas = cObj.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 10;

            var scaler = cObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
            cObj.AddComponent<GraphicRaycaster>();

            BuildMainMenuPanel();
            BuildCharCreatePanel();
            BuildPrenatalPanel();
            BuildHudPanel();
            BuildPausePanel();
            BuildModalPanel();
            BuildDeathPanel();
            BuildToastBanner();
        }

        private void BuildMainMenuPanel()
        {
            _mainMenuPanel = CreatePanel(_canvas.transform, "MainMenuPanel", new Color(0.04f, 0.06f, 0.10f, 0.94f), Vector2.zero, Vector2.one);
            var box = CreateVerticalBox(_mainMenuPanel.transform, 420f);
            CreateText(box, "LIFE: EVERY SECOND", 32, new Color(1f, 0.78f, 0.35f), TextAnchor.MiddleCenter);
            CreateText(box, "Navjeevan City Open-World Life Simulation", 15, new Color(0.75f, 0.82f, 0.92f), TextAnchor.MiddleCenter);
            CreateButton(box, "New Life", new Color(0.18f, 0.55f, 0.38f), ShowCharacterCreation, 48f);
            CreateButton(box, "Continue Latest", new Color(0.20f, 0.44f, 0.72f), delegate
            {
                string err;
                if (!GameManager.Instance.LoadFromSlot("autosave", out err))
                {
                    var slots = GameManager.Instance.GetSaveSlots();
                    if (slots.Count > 0) GameManager.Instance.LoadFromSlot(slots[0].SlotId, out err);
                    else ShowNotificationToast("No saved game yet — start a New Life!");
                }
            }, 46f);
            CreateButton(box, "Load Save Slots", new Color(0.28f, 0.32f, 0.44f), delegate { OpenSaveLoadPanel(true); }, 44f);
            CreateButton(box, "Settings", new Color(0.24f, 0.28f, 0.36f), OpenSettingsPanel, 40f);
        }

        public void OpenSettingsPanel()
        {
            OpenModal("Settings & Controls");
            AddModalText("Controls: WASD Move | Right-Click Drag or [Tab] Orbit Camera | Shift Sprint | Space Jump | E Interact | Esc Pause", 13, new Color(0.8f, 0.9f, 1f));
            var cam = GameManager.Instance != null ? GameManager.Instance.cameraController : null;
            if (cam != null)
            {
                AddModalText(string.Format("Current Mouse Sensitivity: {0:0.00}", cam.mouseSensitivity), 14, Color.white);
                AddModalButton("Decrease Camera Sensitivity", new Color(0.24f, 0.38f, 0.56f), delegate
                {
                    cam.mouseSensitivity = Mathf.Max(0.06f, cam.mouseSensitivity - 0.04f);
                    OpenSettingsPanel();
                });
                AddModalButton("Increase Camera Sensitivity", new Color(0.24f, 0.48f, 0.68f), delegate
                {
                    cam.mouseSensitivity = Mathf.Min(0.60f, cam.mouseSensitivity + 0.04f);
                    OpenSettingsPanel();
                });
            }
        }

        private void BuildCharCreatePanel()
        {
            _charCreatePanel = CreatePanel(_canvas.transform, "CharCreatePanel", new Color(0.04f, 0.06f, 0.10f, 0.95f), Vector2.zero, Vector2.one);
            var box = CreateVerticalBox(_charCreatePanel.transform, 460f);
            CreateText(box, "CREATE YOUR CITIZEN", 26, Color.white, TextAnchor.MiddleCenter);

            _nameInput = CreateInputField(box, "Aarav Sharma");

            var gBtn = CreateButton(box, "Gender: Male (Click to Cycle)", new Color(0.24f, 0.38f, 0.56f), delegate
            {
                _selectedGender = (GenderOption)(((int)_selectedGender + 1) % 3);
                _genderBtnText.text = "Gender: " + _selectedGender + " (Click to Cycle)";
            }, 42f);
            _genderBtnText = gBtn.GetComponentInChildren<Text>();

            var mBtn = CreateButton(box, "Start Mode: Age 10 MVP Neighbourhood", new Color(0.24f, 0.46f, 0.48f), delegate
            {
                _selectedStartMode = _selectedStartMode == StartingLifeMode.MvpAgeTen
                    ? StartingLifeMode.FromConception
                    : StartingLifeMode.MvpAgeTen;
                _modeBtnText.text = _selectedStartMode == StartingLifeMode.MvpAgeTen
                    ? "Start Mode: Age 10 MVP Neighbourhood"
                    : "Start Mode: From Conception (Full 12-Stage)";
            }, 42f);
            _modeBtnText = mBtn.GetComponentInChildren<Text>();

            CreateButton(box, "Begin Life in Navjeevan City", new Color(0.18f, 0.62f, 0.38f), delegate
            {
                string chosenName = string.IsNullOrEmpty(_nameInput.text) ? "Aarav Sharma" : _nameInput.text.Trim();
                int seed = UnityEngine.Random.Range(1000, 999999);
                GameManager.Instance.StartNewLife(chosenName, _selectedGender, seed, _selectedStartMode);
            }, 48f);

            CreateButton(box, "Back", new Color(0.32f, 0.24f, 0.26f), ShowMainMenu, 38f);
        }

        private void BuildPrenatalPanel()
        {
            _prenatalPanel = CreatePanel(_canvas.transform, "PrenatalPanel", new Color(0.05f, 0.04f, 0.10f, 0.96f), Vector2.zero, Vector2.one);
            var box = CreateVerticalBox(_prenatalPanel.transform, 560f);
            _prenatalTitle = CreateText(box, "Conception", 24, new Color(1f, 0.80f, 0.45f), TextAnchor.MiddleCenter);
            _prenatalDesc = CreateText(box, "", 16, Color.white, TextAnchor.MiddleCenter);
            var choicesObj = new GameObject("Choices");
            choicesObj.transform.SetParent(box, false);
            var vlg = choicesObj.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 10f;
            vlg.childControlHeight = false;
            vlg.childControlWidth = true;
            var csf = choicesObj.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            _prenatalChoicesContainer = choicesObj.transform;
        }

        private void BuildHudPanel()
        {
            _hudPanel = CreatePanel(_canvas.transform, "HudPanel", new Color(0f, 0f, 0f, 0f), Vector2.zero, Vector2.one);

            // Top HUD bar
            var topBar = CreatePanel(_hudPanel.transform, "TopBar", new Color(0.04f, 0.06f, 0.10f, 0.84f), new Vector2(0f, 0.90f), new Vector2(1f, 1f));
            _hudTopStats = CreateAnchoredText(topBar.transform, new Vector2(0.02f, 0.45f), new Vector2(0.55f, 0.95f), 16, Color.white, TextAnchor.MiddleLeft);
            _hudZone = CreateAnchoredText(topBar.transform, new Vector2(0.02f, 0.05f), new Vector2(0.48f, 0.45f), 13, new Color(0.65f, 0.88f, 1f), TextAnchor.MiddleLeft);
            _hudClock = CreateAnchoredText(topBar.transform, new Vector2(0.48f, 0.48f), new Vector2(0.98f, 0.95f), 15, new Color(1f, 0.86f, 0.46f), TextAnchor.MiddleRight);

            // Speed buttons
            var speedBar = CreatePanel(topBar.transform, "SpeedBar", new Color(0f, 0f, 0f, 0f), new Vector2(0.60f, 0.05f), new Vector2(0.98f, 0.46f));
            var hlg = speedBar.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 6f;
            CreateButton(speedBar.transform, "||", new Color(0.4f, 0.22f, 0.24f), delegate { GameManager.Instance.SetSimulationSpeed(SimulationSpeed.Paused); }, 24f);
            CreateButton(speedBar.transform, "1x", new Color(0.2f, 0.42f, 0.65f), delegate { GameManager.Instance.SetSimulationSpeed(SimulationSpeed.Normal1x); }, 24f);
            CreateButton(speedBar.transform, "2x", new Color(0.2f, 0.42f, 0.65f), delegate { GameManager.Instance.SetSimulationSpeed(SimulationSpeed.Fast2x); }, 24f);
            CreateButton(speedBar.transform, "5x", new Color(0.2f, 0.42f, 0.65f), delegate { GameManager.Instance.SetSimulationSpeed(SimulationSpeed.Faster5x); }, 24f);
            CreateButton(speedBar.transform, "10x", new Color(0.2f, 0.42f, 0.65f), delegate { GameManager.Instance.SetSimulationSpeed(SimulationSpeed.Ultra10x); }, 24f);

            // Left Needs HUD
            var needsBox = CreatePanel(_hudPanel.transform, "NeedsBox", new Color(0.04f, 0.06f, 0.10f, 0.80f), new Vector2(0.015f, 0.04f), new Vector2(0.25f, 0.38f));
            _hudNeedsText = CreateAnchoredText(needsBox.transform, new Vector2(0.06f, 0.06f), new Vector2(0.94f, 0.94f), 13, new Color(0.90f, 0.94f, 0.98f), TextAnchor.UpperLeft);

            // Bottom-Right Quick Panels Bar
            var quickBar = CreatePanel(_hudPanel.transform, "QuickActions", new Color(0.04f, 0.06f, 0.10f, 0.82f), new Vector2(0.32f, 0.02f), new Vector2(0.985f, 0.095f));
            var qh = quickBar.AddComponent<HorizontalLayoutGroup>();
            qh.spacing = 6f;
            qh.padding = new RectOffset(6, 6, 4, 4);
            CreateButton(quickBar.transform, "[I] Bag", new Color(0.22f, 0.42f, 0.62f), OpenInventoryPanel, 34f);
            CreateButton(quickBar.transform, "[R] Bond", new Color(0.55f, 0.28f, 0.50f), OpenRelationshipsPanel, 34f);
            CreateButton(quickBar.transform, "[M] Map", new Color(0.20f, 0.54f, 0.42f), OpenMapPanel, 34f);
            CreateButton(quickBar.transform, "[C] Work", new Color(0.62f, 0.44f, 0.18f), OpenEducationCareerPanel, 34f);
            CreateButton(quickBar.transform, "[J] Log", new Color(0.34f, 0.36f, 0.48f), OpenJournalPanel, 34f);
            CreateButton(quickBar.transform, "Pause [Esc]", new Color(0.52f, 0.22f, 0.24f), TogglePauseMenu, 34f);

            // Interaction Prompt Pill
            var promptBg = CreatePanel(_hudPanel.transform, "PromptBanner", new Color(0.04f, 0.06f, 0.12f, 0.90f), new Vector2(0.30f, 0.13f), new Vector2(0.70f, 0.19f));
            _hudPromptText = CreateAnchoredText(promptBg.transform, Vector2.zero, Vector2.one, 15, new Color(1f, 0.86f, 0.42f), TextAnchor.MiddleCenter);
            promptBg.SetActive(false);
        }

        private void BuildPausePanel()
        {
            _pausePanel = CreatePanel(_canvas.transform, "PausePanel", new Color(0.03f, 0.04f, 0.08f, 0.88f), Vector2.zero, Vector2.one);
            var box = CreateVerticalBox(_pausePanel.transform, 380f);
            CreateText(box, "PAUSED", 28, Color.white, TextAnchor.MiddleCenter);
            CreateButton(box, "Resume Life", new Color(0.18f, 0.58f, 0.40f), TogglePauseMenu, 44f);
            CreateButton(box, "Save / Load Slots", new Color(0.22f, 0.44f, 0.72f), delegate { _pausePanel.SetActive(false); OpenSaveLoadPanel(false); }, 44f);
            CreateButton(box, "Settings", new Color(0.28f, 0.34f, 0.44f), delegate { _pausePanel.SetActive(false); OpenSettingsPanel(); }, 44f);
            CreateButton(box, "Return to Main Menu", new Color(0.55f, 0.24f, 0.26f), ShowMainMenu, 44f);
        }

        private void BuildModalPanel()
        {
            _modalPanel = CreatePanel(_canvas.transform, "ModalPanel", new Color(0.02f, 0.03f, 0.06f, 0.90f), Vector2.zero, Vector2.one);
            var card = CreatePanel(_modalPanel.transform, "ModalCard", new Color(0.07f, 0.10f, 0.16f, 0.98f), new Vector2(0.14f, 0.10f), new Vector2(0.86f, 0.90f));

            var header = CreatePanel(card.transform, "ModalHeader", new Color(0.10f, 0.14f, 0.22f, 1f), new Vector2(0f, 0.88f), new Vector2(1f, 1f));
            _modalTitle = CreateAnchoredText(header.transform, new Vector2(0.03f, 0f), new Vector2(0.84f, 1f), 20, new Color(1f, 0.82f, 0.40f), TextAnchor.MiddleLeft);
            var closeBtn = CreatePanel(header.transform, "CloseBtn", new Color(0f, 0f, 0f, 0f), new Vector2(0.86f, 0.15f), new Vector2(0.98f, 0.85f));
            CreateButton(closeBtn.transform, "Close", new Color(0.65f, 0.22f, 0.26f), CloseModal, 34f);

            // Scrollable Body
            var scrollObj = CreatePanel(card.transform, "ScrollArea", new Color(0f, 0f, 0f, 0f), new Vector2(0.02f, 0.03f), new Vector2(0.98f, 0.86f));
            var scroll = scrollObj.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            var viewport = CreatePanel(scrollObj.transform, "Viewport", new Color(0f, 0f, 0f, 0f), Vector2.zero, Vector2.one);
            viewport.AddComponent<RectMask2D>();
            var content = CreatePanel(viewport.transform, "Content", new Color(0f, 0f, 0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f));
            var rt = content.GetComponent<RectTransform>();
            rt.pivot = new Vector2(0.5f, 1f);
            var vlg = content.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 8f;
            vlg.padding = new RectOffset(8, 8, 8, 8);
            vlg.childControlHeight = false;
            vlg.childControlWidth = true;
            var csf = content.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scroll.viewport = viewport.GetComponent<RectTransform>();
            scroll.content = rt;
            _modalBody = content.transform;
        }

        private void BuildDeathPanel()
        {
            _deathPanel = CreatePanel(_canvas.transform, "DeathPanel", new Color(0.04f, 0.02f, 0.04f, 0.96f), Vector2.zero, Vector2.one);
            var box = CreateVerticalBox(_deathPanel.transform, 460f);
            CreateText(box, "A LIFE REMEMBERED", 28, new Color(1f, 0.72f, 0.42f), TextAnchor.MiddleCenter);
            _deathSummaryText = CreateText(box, "", 16, Color.white, TextAnchor.MiddleCenter);
            CreateButton(box, "Start a New Life", new Color(0.20f, 0.48f, 0.74f), ShowMainMenu, 46f);
        }

        private void BuildToastBanner()
        {
            var toastBg = CreatePanel(_canvas.transform, "ToastBanner", new Color(0.06f, 0.14f, 0.24f, 0.95f), new Vector2(0.24f, 0.82f), new Vector2(0.76f, 0.885f));
            _toastText = CreateAnchoredText(toastBg.transform, Vector2.zero, Vector2.one, 15, new Color(0.55f, 0.96f, 0.78f), TextAnchor.MiddleCenter);
            toastBg.SetActive(false);
        }

        // ====================================================================
        // UI PRIMITIVE HELPERS
        // ====================================================================

        private static GameObject CreatePanel(Transform parent, string name, Color color, Vector2 anchorMin, Vector2 anchorMax)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            if (color.a > 0f)
            {
                var img = go.AddComponent<Image>();
                img.color = color;
            }
            return go;
        }

        private static Transform CreateVerticalBox(Transform parent, float width)
        {
            var go = new GameObject("Box");
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(width, 520f);
            var vlg = go.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 12f;
            vlg.childAlignment = TextAnchor.MiddleCenter;
            vlg.childControlHeight = false;
            vlg.childControlWidth = true;
            return go.transform;
        }

        private Text CreateText(Transform parent, string content, int fontSize, Color color, TextAnchor align)
        {
            var go = new GameObject("Text");
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(0f, fontSize + 18f);
            var txt = go.AddComponent<Text>();
            txt.font = _font;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.color = color;
            txt.alignment = align;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            var le = go.AddComponent<LayoutElement>();
            le.minHeight = fontSize + 14f;
            return txt;
        }

        private Text CreateAnchoredText(Transform parent, Vector2 min, Vector2 max, int size, Color color, TextAnchor align)
        {
            var go = new GameObject("Text");
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var txt = go.AddComponent<Text>();
            txt.font = _font;
            txt.fontSize = size;
            txt.color = color;
            txt.alignment = align;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            return txt;
        }

        private Button CreateButton(Transform parent, string label, Color bgColor, Action onClick, float height)
        {
            var go = new GameObject("Btn_" + label);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(0f, height);
            var img = go.AddComponent<Image>();
            img.color = bgColor;
            var btn = go.AddComponent<Button>();
            btn.onClick.AddListener(delegate { if (onClick != null) onClick(); });

            var le = go.AddComponent<LayoutElement>();
            le.minHeight = height;

            var txtObj = new GameObject("Label");
            txtObj.transform.SetParent(go.transform, false);
            var trt = txtObj.AddComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(8f, 2f);
            trt.offsetMax = new Vector2(-8f, -2f);
            var txt = txtObj.AddComponent<Text>();
            txt.font = _font;
            txt.text = label;
            txt.fontSize = 14;
            txt.color = Color.white;
            txt.alignment = TextAnchor.MiddleCenter;
            return btn;
        }

        private InputField CreateInputField(Transform parent, string initialText)
        {
            var go = new GameObject("InputField");
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(0f, 42f);
            var img = go.AddComponent<Image>();
            img.color = new Color(0.12f, 0.16f, 0.24f, 1f);
            var le = go.AddComponent<LayoutElement>();
            le.minHeight = 42f;

            var txtObj = new GameObject("Text");
            txtObj.transform.SetParent(go.transform, false);
            var trt = txtObj.AddComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(10f, 4f);
            trt.offsetMax = new Vector2(-10f, -4f);
            var txt = txtObj.AddComponent<Text>();
            txt.font = _font;
            txt.fontSize = 16;
            txt.color = Color.white;
            txt.supportRichText = false;
            txt.alignment = TextAnchor.MiddleLeft;

            var input = go.AddComponent<InputField>();
            input.targetGraphic = img;
            input.textComponent = txt;
            input.text = initialText;
            return input;
        }
    }
}
