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
using LifeEverySecond.Simulation.Tasks;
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
        private MobileControlsOverlay _mobileOverlay;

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
        private Image[] _needBars;
        private Text _hudPromptText;
        private Text _speedoText;
        private Text _toastText;
        private float _toastTimer;
        private float _hudRefreshTimer;

        // Character Creation State
        private InputField _nameInput;
        private GenderOption _selectedGender = GenderOption.Male;
        private StartingLifeMode _selectedStartMode = StartingLifeMode.FromConception;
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
        private string _activeModalKey = string.Empty;

        public bool IsModalOpen { get { return _modalPanel != null && _modalPanel.activeSelf; } }
        public bool IsTasksMenuOpen { get { return IsModalOpen && _activeModalKey == "Tasks"; } }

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
                // Throttled HUD refresh (~5 Hz) to eliminate per-frame string allocations
                _hudRefreshTimer -= Time.deltaTime;
                if (_hudRefreshTimer <= 0f)
                {
                    _hudRefreshTimer = 0.20f;
                    RefreshGameplayHud();
                }
                HandleHudHotkeys();
            }
        }

        private void HandleHudHotkeys()
        {
            if (_pausePanel.activeSelf) return;
            var kb = Keyboard.current;
            if (kb == null) return;

            // Allow [T] to toggle the Task Menu closed without affecting other modals (Smartphone/Dialogue)
            if (_modalPanel.activeSelf)
            {
                if (_activeModalKey == "Tasks" && kb.tKey.wasPressedThisFrame)
                {
                    CloseModal();
                }
                return;
            }

            if (kb.iKey.wasPressedThisFrame) OpenInventoryPanel();
            else if (kb.rKey.wasPressedThisFrame) OpenRelationshipsPanel();
            else if (kb.mKey.wasPressedThisFrame) OpenMapPanel();
            else if (kb.cKey.wasPressedThisFrame) OpenEducationCareerPanel();
            else if (kb.jKey.wasPressedThisFrame) OpenJournalPanel();
            else if (kb.tKey.wasPressedThisFrame) OpenTasksPanel();
            else if (kb.pKey.wasPressedThisFrame) OpenSmartphonePanel("Home");
        }

        public void ShowMainMenu()
        {
            HideAllScreens();
            _mainMenuPanel.SetActive(true);
            if (_mobileOverlay != null) _mobileOverlay.SetVisible(false);
            if (GameManager.Instance != null) GameManager.Instance.SetGameplayInputActive(false);
        }

        public void ShowCharacterCreation()
        {
            HideAllScreens();
            _charCreatePanel.SetActive(true);
            if (_mobileOverlay != null) _mobileOverlay.SetVisible(false);
            if (GameManager.Instance != null) GameManager.Instance.SetGameplayInputActive(false);
        }

        public void HideAllForPreBirthRace()
        {
            HideAllScreens();
            if (_mobileOverlay != null) _mobileOverlay.SetVisible(false);
            if (GameManager.Instance != null) GameManager.Instance.SetGameplayInputActive(false);
        }

        public void ShowPrenatalTimeline()
        {
            HideAllScreens();
            _prenatalPhaseIndex = 0;
            _prenatalPanel.SetActive(true);
            if (_mobileOverlay != null) _mobileOverlay.SetVisible(false);
            RenderPrenatalPhase();
        }

        public void ShowGameplayHUD()
        {
            HideAllScreens();
            _hudPanel.SetActive(true);
            RefreshGameplayHud();
            if (GameManager.Instance != null) GameManager.Instance.SetGameplayInputActive(true);
            if (_mobileOverlay != null && Application.isMobilePlatform) _mobileOverlay.SetVisible(true);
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
                "{0}\nLived to Age {1}\nCause: {2}\nFinal Net Worth: Rs. {3:0}\nCareer: {4} | Degree: {5}\nLegacy Score: {6} | Milestones: {7}\nDecisions Recorded: {8}",
                sim.Stats.FullName,
                sim.LifeCycle.AgeYears,
                cause,
                sim.Economy.NetWorthINR,
                sim.Career.CurrentCareer,
                sim.Education.CompletedDegree,
                sim.Stats.LegacyPoints,
                sim.LifeCycle.AchievedMilestones.Count,
                sim.DecisionHistory.Count
            );
        }

        // ====================================================================
        // SMARTPHONE INTERFACE ([P])
        // ====================================================================

        public void OpenSmartphonePanel(string tab)
        {
            var sim = GameManager.Instance.Simulation;
            OpenModal("Navjeevan Smartphone — " + tab);

            var navRow = CreateHorizontalRow(_modalBody, 38f);
            CreateButton(navRow, "Contacts", new Color(0.22f, 0.44f, 0.72f), delegate { OpenSmartphonePanel("Contacts"); }, 34f);
            CreateButton(navRow, "Messages", new Color(0.20f, 0.56f, 0.44f), delegate { OpenSmartphonePanel("Messages"); }, 34f);
            CreateButton(navRow, "Calendar", new Color(0.46f, 0.36f, 0.72f), delegate { OpenSmartphonePanel("Calendar"); }, 34f);
            CreateButton(navRow, "Finance", new Color(0.68f, 0.46f, 0.18f), delegate { OpenSmartphonePanel("Finance"); }, 34f);
            CreateButton(navRow, "News", new Color(0.55f, 0.28f, 0.42f), delegate { OpenSmartphonePanel("News"); }, 34f);

            if (tab == "Contacts")
            {
                var npcs = sim.NPCs.AllNPCs;
                for (int i = 0; i < npcs.Count; i++)
                {
                    NPCProfile n = npcs[i];
                    var rel = sim.Relationships.Get(n.Id);
                    float bond = rel != null ? rel.OverallBond : 0f;
                    AddModalButton(string.Format("{0} ({1}) — Bond {2:0} | {3}", n.FullName, n.RoleLabel, bond, n.CurrentActivity),
                        new Color(0.22f, 0.34f, 0.52f), delegate { OpenDialogue(n.Id); });
                }
            }
            else if (tab == "Messages")
            {
                if (sim.SmartphoneMessages.Count == 0) AddModalText("No messages yet.", 14, Color.gray);
                for (int i = 0; i < Mathf.Min(20, sim.SmartphoneMessages.Count); i++)
                {
                    AddModalText(sim.SmartphoneMessages[i], 13, new Color(0.86f, 0.94f, 1f));
                }
            }
            else if (tab == "Calendar")
            {
                AddModalText(string.Format("Date: {0} ({1})\nTime: {2}\nSeason: {3} | Weather: {4}",
                    sim.Time.Current.FormatDate(),
                    sim.Time.Current.GetDayOfWeek(sim.Config.DaysPerMonth, sim.Config.MonthsPerYear),
                    sim.Time.Current.FormatClock(),
                    sim.Time.Current.GetSeason(),
                    sim.World.CurrentWeather), 15, new Color(1f, 0.88f, 0.52f));
                AddModalText("Life Stage: " + LifeCycleSystem.GetStageDisplayName(sim.LifeCycle.CurrentStage), 14, Color.white);
                AddModalText("Pending Scheduled Consequences: " + sim.Consequences.PendingConsequences.Count, 13, new Color(0.75f, 0.90f, 1f));
            }
            else if (tab == "Finance")
            {
                OpenFinanceBankingSection(delegate { OpenSmartphonePanel("Finance"); });
            }
            else
            {
                AddModalText("Recent Autonomous Neighbourhood Activity:", 14, new Color(1f, 0.84f, 0.45f));
                for (int i = 0; i < Mathf.Min(10, sim.NPCs.AutonomousLog.Count); i++)
                {
                    AddModalText("• " + sim.NPCs.AutonomousLog[i], 13, new Color(0.86f, 0.90f, 0.96f));
                }
                AddModalText("Recent Decisions & Events:", 14, new Color(0.75f, 0.92f, 1f));
                for (int i = 0; i < Mathf.Min(10, sim.Events.EventHistory.Count); i++)
                {
                    AddModalText("• " + sim.Events.EventHistory[i], 13, Color.white);
                }
            }
        }

        // ====================================================================
        // LIFE STAGE ACTIVITIES & CHARACTER PROFILE
        // ====================================================================

        public void OpenLifeStagePanel()
        {
            var sim = GameManager.Instance.Simulation;
            LifeStage st = sim.LifeCycle.CurrentStage;
            OpenModal("Life Stage — " + LifeCycleSystem.GetStageDisplayName(st));

            AddModalText(string.Format("{0} | Age: {1} yrs {2} mos | Legacy: {3}\nStats — INT:{4:0} CHA:{5:0} DIS:{6:0} CRE:{7:0} STR:{8:0} RES:{9:0} REP:{10:0}",
                sim.Stats.FullName, sim.LifeCycle.AgeYears, sim.LifeCycle.AgeMonths, sim.Stats.LegacyPoints,
                sim.Stats.Intelligence, sim.Stats.Charisma, sim.Stats.Discipline, sim.Stats.Creativity,
                sim.Stats.Strength, sim.Stats.EmotionalResilience, sim.Stats.Reputation), 13, new Color(0.85f, 0.92f, 1f));

            if (sim.LifeCycle.IsInfancy)
            {
                AddModalText(string.Format("Early Dev — Motor: {0:0}% | Speech: {1:0}% | Attachment: {2:0}%",
                    sim.LifeCycle.MotorDevelopment, sim.LifeCycle.SpeechDevelopment, sim.LifeCycle.SocialAttachment), 14, new Color(1f, 0.86f, 0.45f));
                AddStageActivityBtn("Feed Warm Milk & Care", StageActivityKind.BabyFeed, new Color(0.20f, 0.62f, 0.42f));
                AddStageActivityBtn("Sleep in Cradle", StageActivityKind.BabyNap, new Color(0.22f, 0.46f, 0.74f));
                AddStageActivityBtn("Soothe & Bond with Parents", StageActivityKind.BabySootheAndBond, new Color(0.62f, 0.34f, 0.56f));
                AddStageActivityBtn("Tummy Time & Crawling", StageActivityKind.BabyTummyTimeMilestone, new Color(0.68f, 0.46f, 0.18f));
                AddModalButton("Grow +6 Months", new Color(0.32f, 0.44f, 0.68f), delegate { ShowNotificationToast(sim.AdvanceEarlyStageMonths(6)); OpenLifeStagePanel(); });
            }
            else if (sim.LifeCycle.IsEarlyChildhood)
            {
                AddModalText(string.Format("Early Dev — Motor: {0:0}% | Speech: {1:0}% | Attachment: {2:0}%",
                    sim.LifeCycle.MotorDevelopment, sim.LifeCycle.SpeechDevelopment, sim.LifeCycle.SocialAttachment), 14, new Color(1f, 0.86f, 0.45f));
                AddStageActivityBtn("Walk & Explore Sharma Residence", StageActivityKind.ToddlerWalkAndExplore, new Color(0.20f, 0.62f, 0.42f));
                AddStageActivityBtn("Learn Words & Rhymes", StageActivityKind.ToddlerLearnWords, new Color(0.22f, 0.48f, 0.78f));
                AddStageActivityBtn("Play with Colourful Toys", StageActivityKind.ToddlerPlayWithToys, new Color(0.68f, 0.46f, 0.18f));
                AddStageActivityBtn("Family Bedtime Storytime", StageActivityKind.ToddlerStorytime, new Color(0.55f, 0.34f, 0.72f));
                AddModalButton("Grow +1 Year", new Color(0.32f, 0.44f, 0.68f), delegate { ShowNotificationToast(sim.AdvanceEarlyStageMonths(12)); OpenLifeStagePanel(); });
            }
            else
            {
                AddStageActivityBtn("Practice Hobby (" + sim.Stats.PrimaryHobby + ")", StageActivityKind.PracticeHobby, new Color(0.28f, 0.52f, 0.72f));
                AddStageActivityBtn("Exercise & Jog in Gulmohar Park (+Fitness)", StageActivityKind.FitnessExercise, new Color(0.20f, 0.60f, 0.42f));
                AddStageActivityBtn("Preventive Health Checkup", StageActivityKind.HealthCheckupScreening, new Color(0.72f, 0.28f, 0.30f));

                if (sim.LifeCycle.AgeYears >= 13 && sim.LifeCycle.AgeYears <= 17)
                {
                    AddModalText("Choose Teenage Academic Stream: " + sim.Stats.ChosenStream, 14, new Color(1f, 0.86f, 0.45f));
                    AddModalButton("Stream: Science & STEM", new Color(0.24f, 0.44f, 0.72f), delegate { sim.Stats.ChosenStream = AcademicStream.ScienceSTEM; sim.Education.SubjectInterest = "STEM"; OpenLifeStagePanel(); });
                    AddModalButton("Stream: Biology & Medical", new Color(0.22f, 0.58f, 0.48f), delegate { sim.Stats.ChosenStream = AcademicStream.BiologyMedical; sim.Education.SubjectInterest = "Medicine"; OpenLifeStagePanel(); });
                    AddModalButton("Stream: Commerce & Finance", new Color(0.64f, 0.44f, 0.20f), delegate { sim.Stats.ChosenStream = AcademicStream.CommerceFinance; sim.Education.SubjectInterest = "Finance"; OpenLifeStagePanel(); });
                }

                if (sim.LifeCycle.CanMarryOrParent && sim.Relationships.GetSpouse() != null)
                {
                    AddModalButton("Welcome a Child into the Family", new Color(0.78f, 0.34f, 0.54f), delegate
                    {
                        string msg;
                        sim.TryHaveChild("Aarohi " + sim.Stats.FullName.Split(' ')[0], out msg);
                        ShowNotificationToast(msg);
                        OpenLifeStagePanel();
                    });
                }

                if (sim.LifeCycle.AgeYears >= 46)
                {
                    AddStageActivityBtn("Mentor Family & Share Stories (+Legacy)", StageActivityKind.MentorFamilyOrGrandkids, new Color(0.48f, 0.36f, 0.68f));
                    AddStageActivityBtn("Reflect on Life Legacy", StageActivityKind.ReflectOnLegacy, new Color(0.38f, 0.44f, 0.54f));
                }

                if (sim.LifeCycle.CanRetire && !sim.Career.IsRetired)
                {
                    AddModalButton("Retire & Collect Monthly Pension", new Color(0.68f, 0.44f, 0.18f), delegate
                    {
                        string msg;
                        sim.Career.Retire(sim.LifeCycle.AgeYears, sim.Economy, out msg);
                        ShowNotificationToast(msg);
                        OpenLifeStagePanel();
                    });
                }
            }

            AddModalText("Milestones Unlocked: " + sim.LifeCycle.AchievedMilestones.Count, 13, new Color(0.75f, 0.90f, 1f));
            for (int i = 0; i < Mathf.Min(8, sim.LifeCycle.AchievedMilestones.Count); i++)
            {
                AddModalText("★ " + sim.LifeCycle.AchievedMilestones[i], 12, Color.white);
            }
        }

        private void AddStageActivityBtn(string label, StageActivityKind kind, Color color)
        {
            AddModalButton(label, color, delegate
            {
                string res = GameManager.Instance.Simulation.PerformStageActivity(kind);
                ShowNotificationToast(res);
                OpenLifeStagePanel();
            });
        }

        // ====================================================================
        // DIALOGUE, EVENTS & BUILDINGS
        // ====================================================================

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
            var sim = GameManager.Instance.Simulation;
            OpenModal(portal.buildingDisplayName);

            switch (portal.actionType)
            {
                case BuildingActionType.HomeRestAndCare:
                    AddModalText("Your family home in Navjeevan Enclave.", 16, Color.white);
                    AddModalButton("Sleep 8 Hours", new Color(0.24f, 0.44f, 0.75f), delegate { ShowNotificationToast(sim.SleepForHours(8)); CloseModal(); });
                    AddModalButton("Eat Home Meal", new Color(0.24f, 0.62f, 0.36f), delegate
                    {
                        sim.Needs.ApplyDeltas(hunger: 48f, thirst: 40f, energy: 10f, mental: 5f, stress: -5f);
                        sim.AdvanceSimMinutes(25);
                        ShowNotificationToast("Had a warm home meal!");
                        CloseModal();
                    });
                    AddModalButton("Take Shower (+Hygiene)", new Color(0.20f, 0.62f, 0.72f), delegate { ShowNotificationToast(sim.WashUpAtHome()); CloseModal(); });
                    AddModalButton("Life Stage Activities", new Color(0.45f, 0.36f, 0.72f), OpenLifeStagePanel);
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
                            bool bought = sim.BuyItem(item.Id);
                            if (bought) sim.ReportTaskAction(TaskActionKind.BuyGroceries, 1);
                            ShowNotificationToast(bought ? "Purchased " + item.Name : "Not enough money!");
                            OpenBuildingContextMenu(portal);
                        });
                    }
                    AddModalButton("Buy Bicycle (Rs. " + ((int)sim.Economy.AdjustForInflation(2800f)) + ")", new Color(0.20f, 0.58f, 0.44f), delegate
                    {
                        string msg;
                        sim.BuyVehicle(VehicleType.Bicycle, out msg);
                        ShowNotificationToast(msg);
                    });
                    AddModalButton("Buy Scooter (Rs. " + ((int)sim.Economy.AdjustForInflation(38000f)) + ")", new Color(0.62f, 0.42f, 0.18f), delegate
                    {
                        string msg;
                        sim.BuyVehicle(VehicleType.Scooter, out msg);
                        ShowNotificationToast(msg);
                    });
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

                case BuildingActionType.VisitResidential:
                    AddModalText("Housing Tier: " + sim.Economy.CurrentHousing, 15, new Color(1f, 0.88f, 0.52f));
                    AddModalButton("Rent Flat at Ashoka Apartments", new Color(0.24f, 0.46f, 0.72f), delegate
                    {
                        string msg;
                        sim.Economy.SetHousingTier(HousingTier.AshokaApartmentRent, sim.LifeCycle.AgeYears, sim.Config, out msg);
                        ShowNotificationToast(msg);
                    });
                    AddModalButton("Purchase Surya Villa", new Color(0.20f, 0.60f, 0.40f), delegate
                    {
                        string msg;
                        sim.Economy.SetHousingTier(HousingTier.SuryaVillaOwned, sim.LifeCycle.AgeYears, sim.Config, out msg);
                        ShowNotificationToast(msg);
                    });
                    break;

                default:
                    AddModalText("Relax in Gulmohar Park or jog for Fitness.", 16, Color.white);
                    AddModalButton("Rest on Park Bench (+Energy/+Mood/-Stress)", new Color(0.20f, 0.58f, 0.34f), delegate
                    {
                        sim.Needs.ApplyDeltas(energy: 14f, mental: 14f, stress: -10f);
                        sim.AdvanceSimMinutes(30);
                        ShowNotificationToast("Feeling refreshed!");
                        CloseModal();
                    });
                    AddStageActivityBtn("Jogging Track Workout (+Fitness)", StageActivityKind.FitnessExercise, new Color(0.24f, 0.48f, 0.76f));
                    break;
            }
        }

        private void RenderDialogueContent(NPCProfile npc, InteractionOutcome lastOutcome)
        {
            ClearModalBody();
            var sim = GameManager.Instance.Simulation;
            var rel = sim.Relationships.Get(npc.Id);
            var mems = sim.NpcMemories.RecallMemories(npc.Id, 3);

            AddModalText(string.Format("Age: {0} | Mood: {1} | Activity: {2} | Stress: {3:0}%",
                npc.AgeYears, npc.Emotion, npc.CurrentActivity, npc.Stress), 14, new Color(0.75f, 0.90f, 1f));
            AddModalText("Goal: " + npc.Personality.PersonalGoal, 13, new Color(0.8f, 0.8f, 0.85f));

            if (rel != null)
            {
                AddModalText(string.Format("Relationship [{0}] — Trust: {1:0} | Affection: {2:0} | Respect: {3:0} | Conflict: {4:0}",
                    rel.Type, rel.Trust, rel.Affection, rel.Respect, rel.ConflictLevel), 14, new Color(1f, 0.85f, 0.45f));
            }

            if (lastOutcome != null)
            {
                AddModalText(string.Format("{0}: \"{1}\" [{2}]", npc.FullName, lastOutcome.NpcReply, lastOutcome.DialogueSource), 16, new Color(0.60f, 1f, 0.72f));
            }
            else if (mems.Count > 0)
            {
                AddModalText(string.Format("Latest Memory [{0}]: {1}", mems[0].Tier, mems[0].Summary), 14, new Color(0.88f, 0.82f, 1f));
            }

            var ctxChoices = sim.NPCs.GetContextualDialogueChoices(npc.Id, sim.LifeCycle.AgeYears);
            for (int c = 0; c < ctxChoices.Count; c++)
            {
                DialogueChoiceOption opt = ctxChoices[c];
                Color btnCol = opt.Action == PlayerInteractionAction.Insult ? new Color(0.72f, 0.20f, 0.25f)
                             : (opt.Action == PlayerInteractionAction.SupportInCrisis ? new Color(0.22f, 0.64f, 0.46f)
                             : (opt.Action == PlayerInteractionAction.Reconcile ? new Color(0.24f, 0.62f, 0.56f)
                             : (opt.Action == PlayerInteractionAction.HelpTask ? new Color(0.20f, 0.62f, 0.40f)
                             : (opt.Action == PlayerInteractionAction.AskAboutMemories ? new Color(0.45f, 0.36f, 0.72f)
                             : new Color(0.20f, 0.48f, 0.78f)))));
                AddDialogueActionButton(npc, opt.Label, opt.Action, btnCol);
            }
            if (sim.Inventory.GetQuantity("mithai_box") > 0)
            {
                AddModalButton("Give Sweets Gift Box (from Inventory)", new Color(0.82f, 0.52f, 0.18f), delegate
                {
                    if (sim.Inventory.ConsumeItem("mithai_box", 1))
                    {
                        var outc = sim.NPCs.InteractWithPlayer(npc.Id, PlayerInteractionAction.GiveGift, sim.LifeCycle.AgeYears, sim.Needs, sim.Time.TotalSimMinutes, sim.Time.Current.FormatDate(), sim.Stats.FullName, sim.Stats.Charisma, sim.World.CurrentWeather.ToString(), sim.Stats.Reputation);
                        sim.ReportTaskAction(TaskActionKind.TalkToNpc, 1);
                        RenderDialogueContent(npc, outc);
                    }
                });
            }

            if (sim.LifeCycle.CanRomanceAdult && npc.AgeYears >= 18 && !npc.IsFamily)
            {
                if (rel != null && rel.Type == RelationshipType.RomanticPartner && sim.LifeCycle.CanMarryOrParent)
                {
                    AddModalButton("Propose Marriage", new Color(0.84f, 0.28f, 0.54f), delegate
                    {
                        string msg;
                        sim.TryGetMarriedTo(npc.Id, out msg);
                        ShowNotificationToast(msg);
                        RenderDialogueContent(npc, null);
                    });
                }
                else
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
        }

        private void AddDialogueActionButton(NPCProfile npc, string label, PlayerInteractionAction action, Color color)
        {
            AddModalButton(label, color, delegate
            {
                var sim = GameManager.Instance.Simulation;
                var outcome = sim.NPCs.InteractWithPlayer(npc.Id, action, sim.LifeCycle.AgeYears, sim.Needs, sim.Time.TotalSimMinutes, sim.Time.Current.FormatDate(), sim.Stats.FullName, sim.Stats.Charisma, sim.World.CurrentWeather.ToString(), sim.Stats.Reputation);
                sim.ReportTaskAction(TaskActionKind.TalkToNpc, 1);
                sim.AdvanceSimMinutes(15);
                RenderDialogueContent(npc, outcome);
            });
        }

        // ====================================================================
        // INVENTORY, BANKING, RELATIONSHIPS, MAP, CAREER, JOURNAL, SAVES
        // ====================================================================

        private void OpenFinanceBankingSection(Action onRefresh)
        {
            var sim = GameManager.Instance.Simulation;
            AddModalText(string.Format("Cash: Rs. {0:0} | Bank: Rs. {1:0} | Debt: Rs. {2:0}\nHousing: {3} | Rent: Rs. {4:0}/mo | Pension: Rs. {5:0}/mo\nNet Worth: Rs. {6:0}",
                sim.Economy.CashINR, sim.Economy.BankSavingsINR, sim.Economy.DebtINR,
                sim.Economy.CurrentHousing, sim.Economy.MonthlyRentINR, sim.Economy.MonthlyPensionINR,
                sim.Economy.NetWorthINR), 14, new Color(0.60f, 1f, 0.72f));

            if (sim.Economy.CashINR >= 100f)
                AddModalButton("Deposit Rs. 100 to Bank", new Color(0.20f, 0.55f, 0.45f), delegate { sim.Economy.DepositToBank(100f); if (onRefresh != null) onRefresh(); });
            if (sim.Economy.BankSavingsINR >= 100f)
                AddModalButton("Withdraw Rs. 100 from Bank", new Color(0.24f, 0.48f, 0.68f), delegate { sim.Economy.WithdrawFromBank(100f); if (onRefresh != null) onRefresh(); });

            if (sim.LifeCycle.AgeYears >= 18)
            {
                AddModalButton("Take Rs. 2,000 Emergency Loan", new Color(0.62f, 0.36f, 0.18f), delegate { sim.Economy.TakeLoan(2000f, "Personal loan"); if (onRefresh != null) onRefresh(); });
                if (sim.Economy.DebtINR > 0f && sim.Economy.CashINR >= 500f)
                    AddModalButton("Repay Rs. 500 Debt", new Color(0.22f, 0.58f, 0.50f), delegate { sim.Economy.RepayDebt(500f); if (onRefresh != null) onRefresh(); });
            }
        }

        public void OpenInventoryPanel()
        {
            var sim = GameManager.Instance.Simulation;
            OpenModal("Backpack & Finances (Rs. " + ((int)sim.Economy.CashINR) + ")");
            OpenFinanceBankingSection(OpenInventoryPanel);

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
                AddModalButton(string.Format("{0} [{1}] — Bond {2:0} (T:{3:0} A:{4:0} R:{5:0}){6}",
                    name, r.Type, r.OverallBond, r.Trust, r.Affection, r.Respect, memNote),
                    new Color(0.26f, 0.30f, 0.46f), delegate { OpenDialogue(r.TargetNpcId); });
            }
        }

        public void OpenMapPanel()
        {
            var sim = GameManager.Instance.Simulation;
            OpenModal("Navjeevan City Map (Click to Travel)");
            if (sim.World.EquippedVehicle != VehicleType.None)
            {
                AddModalButton("Toggle Vehicle: " + sim.World.EquippedVehicle + (sim.World.IsVehicleActive ? " (ON)" : " (OFF)"),
                    new Color(0.22f, 0.56f, 0.42f), delegate
                    {
                        sim.World.ToggleVehicleActive();
                        OpenMapPanel();
                    });
            }

            var locs = sim.World.GetAllLocations();
            for (int i = 0; i < locs.Count; i++)
            {
                WorldLocationInfo loc = locs[i];
                AddModalButton(string.Format("{0} [{1}]{2}", loc.DisplayName, loc.Category, loc.IsEnterable ? " • Enterable" : ""),
                    new Color(0.22f, 0.40f, 0.62f), delegate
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
            AddModalText(string.Format("Age: {0} | Grade: {1} | Exam Avg: {2:0}% | Career: {3} (Lvl {4}) | Productivity: {5:0}%",
                sim.LifeCycle.AgeYears, sim.Education.SchoolGradeLevel, sim.Education.ExamAverage,
                sim.Career.CurrentCareer, sim.Career.CareerLevel, sim.Needs.GetProductivityMultiplier() * 100f), 14, Color.white);
            AddModalText(string.Format("Skills — Math:{0:0} | Sci:{1:0} | Comm:{2:0} | Code:{3:0} | Fin:{4:0} | Med:{5:0}",
                sim.Education.GetSkill("Mathematics"), sim.Education.GetSkill("Science"),
                sim.Education.GetSkill("Communication"), sim.Education.GetSkill("Coding"),
                sim.Education.GetSkill("Finance"), sim.Education.GetSkill("Medicine")), 12, new Color(0.75f, 0.90f, 1f));

            if (sim.LifeCycle.CanAttendCollege && sim.Education.GraduatedHighSchool && !sim.Education.IsEnrolledCollege && sim.Education.CompletedDegree == CollegeDegree.None)
            {
                float scholarship = sim.Consequences.GetScholarshipBonus01(sim.DecisionHistory);
                AddModalText(string.Format("Scholarship Discount Earned: {0:0}%", scholarship * 100f), 13, new Color(0.6f, 1f, 0.72f));
                CollegeDegree[] degrees = new CollegeDegree[] { CollegeDegree.BTech, CollegeDegree.MBBS, CollegeDegree.BCom, CollegeDegree.BA, CollegeDegree.BEd };
                for (int i = 0; i < degrees.Length; i++)
                {
                    CollegeDegree deg = degrees[i];
                    AddModalButton("Enroll College: " + deg, new Color(0.32f, 0.44f, 0.72f), delegate
                    {
                        string msg;
                        sim.Education.EnrollCollegeWithTuition(deg, sim.Economy, sim.Config, scholarship, out msg);
                        ShowNotificationToast(msg);
                        OpenEducationCareerPanel();
                    });
                }
            }

            if (sim.LifeCycle.CanAttendSchool || sim.Education.IsEnrolledCollege)
            {
                AddModalButton("Attend Class", new Color(0.20f, 0.52f, 0.78f), delegate
                {
                    ShowNotificationToast(sim.Education.AttendClass(sim.Stats.Intelligence, sim.Needs.GetProductivityMultiplier()));
                    sim.ReportTaskAction(TaskActionKind.AttendClass, 1);
                    sim.AdvanceSimMinutes(90);
                    OpenEducationCareerPanel();
                });
                AddModalButton("Complete Homework / Study", new Color(0.26f, 0.60f, 0.44f), delegate
                {
                    ShowNotificationToast(sim.Education.DoHomework(sim.Stats.Discipline, sim.Needs.GetProductivityMultiplier()));
                    sim.ReportTaskAction(TaskActionKind.DoHomework, 1);
                    sim.AdvanceSimMinutes(45);
                    OpenEducationCareerPanel();
                });
                AddModalButton("Take Exam", new Color(0.68f, 0.46f, 0.18f), delegate
                {
                    float score = sim.Education.TakeExam(sim.Stats.Intelligence, sim.Rng, sim.Needs.GetProductivityMultiplier());
                    sim.ReportTaskAction(TaskActionKind.TakeExam, 1);
                    sim.AdvanceSimMinutes(60);
                    ShowNotificationToast(string.Format("Exam Score: {0:0}%!", score));
                    OpenEducationCareerPanel();
                });
            }

            if (sim.LifeCycle.CanWorkJob && !sim.Career.IsRetired)
            {
                if (sim.Career.CurrentCareer != CareerPath.None)
                {
                    AddModalButton("Work Full Shift (+Salary)", new Color(0.18f, 0.65f, 0.42f), delegate
                    {
                        float pay = sim.Career.WorkShift(sim.Economy, sim.Education, sim.Needs, sim.Health);
                        sim.ReportTaskAction(TaskActionKind.WorkShift, 1);
                        sim.AdvanceSimMinutes(480);
                        ShowNotificationToast(string.Format("Earned Rs. {0:0}!", pay));
                        OpenEducationCareerPanel();
                    });
                    AddModalButton("Resign Current Job", new Color(0.62f, 0.28f, 0.28f), delegate
                    {
                        string msg;
                        sim.Career.QuitJob(out msg);
                        ShowNotificationToast(msg);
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
                    AddModalButton("Interview & Apply: " + path, new Color(0.32f, 0.36f, 0.52f), delegate
                    {
                        string msg;
                        float mod = sim.Consequences.GetInterviewModifier(path, sim.DecisionHistory, sim.Stats.Reputation);
                        sim.Career.InterviewAndApply(path, sim.LifeCycle.AgeYears, sim.Education, sim.Stats, sim.Economy, mod, sim.Rng, out msg);
                        ShowNotificationToast(msg);
                        OpenEducationCareerPanel();
                    });
                }
            }
        }

        public void OpenTasksPanel()
        {
            var sim = GameManager.Instance.Simulation;
            if (sim == null || sim.Tasks == null) return;
            if (IsTasksMenuOpen)
            {
                CloseModal();
                return;
            }
            sim.Tasks.EnsureTasksForStage(sim.LifeCycle.CurrentStage, sim.LifeCycle.AgeYears, sim.Career.CurrentCareer != CareerPath.None);
            OpenModal("Active Life Tasks & Objectives [T]", "Tasks");

            var list = sim.Tasks.Tasks;
            if (list.Count == 0)
            {
                AddModalText("No active tasks for this stage yet.", 14, Color.gray);
                return;
            }
            for (int i = 0; i < list.Count; i++)
            {
                LifeTaskEntry t = list[i];
                string status = t.IsCompleted ? "[DONE]" : string.Format("[{0}/{1}]", t.Progress, t.Goal);
                Color col = t.IsCompleted ? new Color(0.55f, 0.90f, 0.65f) : Color.white;
                AddModalText(string.Format("{0} {1} — {2}\n   Target: {3} | Reward: Rs.{4:0} +{5:0} Rep",
                    status, t.Title, t.Description,
                    sim.World.GetLocation(t.TargetLocation).DisplayName,
                    t.RewardCashINR, t.RewardReputation), 13, col);
            }
        }

        public void OpenJournalPanel()
        {
            var sim = GameManager.Instance.Simulation;
            OpenModal("Life Journal & Decision History");
            if (sim.DecisionHistory.Count > 0)
            {
                AddModalText("Decision Tags: " + string.Join(", ", sim.DecisionHistory.ToArray()), 13, new Color(1f, 0.86f, 0.48f));
            }
            for (int i = 0; i < Mathf.Min(20, sim.Journal.Count); i++)
            {
                AddModalText(sim.Journal[i], 13, new Color(0.88f, 0.90f, 0.95f));
            }
        }

        public void OpenSaveLoadPanel(bool fromMainMenu)
        {
            OpenModal("Save & Load Slots (v2 Checksummed)");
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
                    string tag = meta.UsedBackupRecovery ? " [Backup Recovered]" : "";
                    AddModalButton(string.Format("Load {0}: {1} (Age {2}, Rs.{3:0}, {4}){5}",
                        meta.SlotId, meta.PlayerName, meta.AgeYears, meta.CashINR, meta.SavedDateText, tag),
                        new Color(0.24f, 0.44f, 0.72f), delegate
                        {
                            string err;
                            if (!GameManager.Instance.LoadFromSlot(meta.SlotId, out err)) ShowNotificationToast("Load failed: " + err);
                        });
                }
            }
        }

        public void OpenSettingsPanel()
        {
            var gm = GameManager.Instance;
            var s = (gm != null && gm.Settings != null) ? gm.Settings : new GameSettingsData();
            OpenModal("Settings — Graphics, Display & Audio");
            AddModalText("PC Controls: WASD Move | Right-Click Drag or [Tab] Orbit | Shift Sprint | Space Jump | E Interact | V Vehicle | I/R/M/C/J/P Panels | Esc Pause", 12, new Color(0.8f, 0.9f, 1f));

            // Graphics Quality Presets
            AddModalText("Graphics Quality Presets (URP):", 13, new Color(1f, 0.86f, 0.48f));
            var qRow = CreateHorizontalRow(_modalBody, 36f);
            string[] qNames = QualitySettings.names;
            for (int i = 0; i < qNames.Length; i++)
            {
                int idx = i;
                CreateButton(qRow, qNames[i], i == s.QualityLevel ? new Color(0.18f, 0.62f, 0.40f) : new Color(0.28f, 0.34f, 0.46f), delegate
                {
                    s.QualityLevel = idx;
                    if (gm != null) gm.ApplySettings(s);
                    OpenSettingsPanel();
                }, 32f);
            }

            // Resolution & Fullscreen
            AddModalText(string.Format("Display: {0}x{1} | {2} | VSync: {3}", s.ResolutionWidth, s.ResolutionHeight, s.Fullscreen ? "Fullscreen" : "Windowed", s.VSync ? "ON" : "OFF"), 13, Color.white);
            var resRow = CreateHorizontalRow(_modalBody, 36f);
            int[] resW = new int[] { 1280, 1600, 1920 };
            int[] resH = new int[] { 720, 900, 1080 };
            for (int i = 0; i < resW.Length; i++)
            {
                int w = resW[i];
                int h = resH[i];
                CreateButton(resRow, w + "x" + h, (s.ResolutionWidth == w && s.ResolutionHeight == h) ? new Color(0.18f, 0.62f, 0.40f) : new Color(0.26f, 0.34f, 0.48f), delegate
                {
                    s.ResolutionWidth = w;
                    s.ResolutionHeight = h;
                    if (gm != null) gm.ApplySettings(s);
                    OpenSettingsPanel();
                }, 32f);
            }
            var dispRow = CreateHorizontalRow(_modalBody, 36f);
            CreateButton(dispRow, s.Fullscreen ? "Switch to Windowed" : "Switch to Fullscreen", new Color(0.26f, 0.42f, 0.62f), delegate
            {
                s.Fullscreen = !s.Fullscreen;
                if (gm != null) gm.ApplySettings(s);
                OpenSettingsPanel();
            }, 32f);
            CreateButton(dispRow, "VSync: " + (s.VSync ? "ON" : "OFF"), s.VSync ? new Color(0.18f, 0.56f, 0.40f) : new Color(0.34f, 0.34f, 0.40f), delegate
            {
                s.VSync = !s.VSync;
                if (gm != null) gm.ApplySettings(s);
                OpenSettingsPanel();
            }, 32f);

            // Shadows, Anti-Aliasing & Render Scale
            AddModalText(string.Format("Shadows: {0} | AA: {1}x | Render Scale: {2:0}%",
                s.ShadowQuality == 0 ? "Off" : (s.ShadowQuality == 1 ? "Hard/Med" : "Soft/High"),
                s.AntiAliasing, s.RenderScale * 100f), 13, Color.white);
            var gfxRow = CreateHorizontalRow(_modalBody, 36f);
            CreateButton(gfxRow, "Cycle Shadows", new Color(0.28f, 0.38f, 0.54f), delegate
            {
                s.ShadowQuality = (s.ShadowQuality + 1) % 3;
                if (gm != null) gm.ApplySettings(s);
                OpenSettingsPanel();
            }, 32f);
            CreateButton(gfxRow, "Cycle AA", new Color(0.28f, 0.38f, 0.54f), delegate
            {
                s.AntiAliasing = s.AntiAliasing == 0 ? 2 : (s.AntiAliasing == 2 ? 4 : 0);
                if (gm != null) gm.ApplySettings(s);
                OpenSettingsPanel();
            }, 32f);
            CreateButton(gfxRow, "Scale -10%", new Color(0.32f, 0.34f, 0.48f), delegate
            {
                s.RenderScale = Mathf.Max(0.5f, s.RenderScale - 0.1f);
                if (gm != null) gm.ApplySettings(s);
                OpenSettingsPanel();
            }, 32f);
            CreateButton(gfxRow, "Scale +10%", new Color(0.24f, 0.46f, 0.64f), delegate
            {
                s.RenderScale = Mathf.Min(1.0f, s.RenderScale + 0.1f);
                if (gm != null) gm.ApplySettings(s);
                OpenSettingsPanel();
            }, 32f);

            // Audio Volumes
            AddModalText(string.Format("Audio — Master:{0:0}% | Music:{1:0}% | SFX:{2:0}% | Ambient:{3:0}%",
                s.MasterVolume * 100f, s.MusicVolume * 100f, s.SfxVolume * 100f, s.AmbientVolume * 100f), 13, new Color(0.76f, 0.96f, 0.84f));
            AddVolumeControlRow("Master", s.MasterVolume, delegate(float v) { s.MasterVolume = v; if (gm != null) gm.ApplySettings(s); OpenSettingsPanel(); });
            AddVolumeControlRow("Music", s.MusicVolume, delegate(float v) { s.MusicVolume = v; if (gm != null) gm.ApplySettings(s); OpenSettingsPanel(); });
            AddVolumeControlRow("SFX", s.SfxVolume, delegate(float v) { s.SfxVolume = v; if (gm != null) gm.ApplySettings(s); OpenSettingsPanel(); });
            AddVolumeControlRow("Ambient", s.AmbientVolume, delegate(float v) { s.AmbientVolume = v; if (gm != null) gm.ApplySettings(s); OpenSettingsPanel(); });

            // Camera Sensitivity
            AddModalText(string.Format("Camera Sensitivity: {0:0.00}", s.MouseSensitivity), 13, Color.white);
            var sensRow = CreateHorizontalRow(_modalBody, 34f);
            CreateButton(sensRow, "- Sensitivity", new Color(0.24f, 0.38f, 0.56f), delegate
            {
                s.MouseSensitivity = Mathf.Max(0.06f, s.MouseSensitivity - 0.04f);
                if (gm != null) gm.ApplySettings(s);
                OpenSettingsPanel();
            }, 30f);
            CreateButton(sensRow, "+ Sensitivity", new Color(0.24f, 0.48f, 0.68f), delegate
            {
                s.MouseSensitivity = Mathf.Min(0.60f, s.MouseSensitivity + 0.04f);
                if (gm != null) gm.ApplySettings(s);
                OpenSettingsPanel();
            }, 30f);

            if (_mobileOverlay != null)
            {
                AddModalButton("Mobile Touch Overlay: " + (_mobileOverlay.IsVisible ? "ON (Hide)" : "OFF (Show)"),
                    new Color(0.32f, 0.42f, 0.62f), delegate
                    {
                        _mobileOverlay.SetVisible(!_mobileOverlay.IsVisible);
                        OpenSettingsPanel();
                    });
            }
        }

        private void AddVolumeControlRow(string label, float currentVal, Action<float> onChanged)
        {
            var row = CreateHorizontalRow(_modalBody, 32f);
            CreateButton(row, label + " -15%", new Color(0.28f, 0.36f, 0.50f), delegate
            {
                onChanged(Mathf.Clamp01(currentVal - 0.15f));
            }, 28f);
            CreateButton(row, label + " +15%", new Color(0.20f, 0.52f, 0.48f), delegate
            {
                onChanged(Mathf.Clamp01(currentVal + 0.15f));
            }, 28f);
        }

        // ====================================================================
        // PRENATAL FLOW (ENTERS INFANCY NATURALLY — NEVER SILENTLY SKIPS)
        // ====================================================================

        private void RenderPrenatalPhase()
        {
            ClearChildren(_prenatalChoicesContainer);
            var phases = PrenatalTimelineData.CreateTimeline();
            var gm = GameManager.Instance;

            if (_prenatalPhaseIndex >= phases.Count)
            {
                _prenatalTitle.text = "Born at Navjeevan General Hospital!";
                _prenatalDesc.text = string.Format(
                    "Maternal Health: {0:0}% | Baby Health: {1:0}%\nYour life begins at age 0 inside Navjeevan General Hospital. Grow through every stage naturally.",
                    gm.Simulation.LifeCycle.MaternalHealth,
                    gm.Simulation.Health.PhysicalHealth);

                CreateButton(_prenatalChoicesContainer, "Begin Infancy (Age 0 — Hospital Birth)", new Color(0.18f, 0.62f, 0.42f), delegate
                {
                    gm.Simulation.LifeCycle.BeginInfancyAfterBirth();
                    var hospLoc = gm.Simulation.World.GetLocation(NavjeevanLocationId.Hospital);
                    if (hospLoc != null)
                    {
                        gm.TeleportPlayer(new Vector3(hospLoc.EntrancePosition.X, 0.1f, hospLoc.EntrancePosition.Z + 3.0f));
                    }
                    gm.Simulation.AddJournal("Born at Navjeevan General Hospital!");
                    ShowGameplayHUD();
                    OpenLifeStagePanel();
                }, 46f);

                CreateButton(_prenatalChoicesContainer, "Quick-Start at School Age (Age 10)", new Color(0.26f, 0.44f, 0.68f), delegate
                {
                    gm.Simulation.LifeCycle.CompletePrenatalToSchoolAge(10);
                    gm.Simulation.Education.EnsureEnrolledForAge(10);
                    gm.Simulation.Economy.EarnMoney(250f, "Starting pocket money");
                    ShowGameplayHUD();
                }, 42f);
                return;
            }

            PrenatalPhaseInfo phase = phases[_prenatalPhaseIndex];
            gm.Simulation.LifeCycle.AdvancePrenatalStage(phase.Stage);
            _prenatalTitle.text = phase.Title;
            _prenatalDesc.text = string.Format("{0}\n\n[Maternal Health: {1:0}% | Stress: {2:0}%]",
                phase.Description, gm.Simulation.LifeCycle.MaternalHealth, gm.Simulation.LifeCycle.MaternalStress);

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

            _hudClock.text = string.Format("{0}  {1}  ({2} • {3})  [{4}]",
                sim.Time.Current.FormatDate(),
                sim.Time.Current.FormatClock(),
                sim.Time.Current.GetSeason(),
                sim.World.CurrentWeather,
                sim.Time.Speed);

            var primaryTask = sim.Tasks != null ? sim.Tasks.GetPrimaryActiveTask() : null;
            string taskSnippet = primaryTask != null
                ? string.Format("  |  Task: {0} ({1}/{2}) [T]", primaryTask.Title, primaryTask.Progress, primaryTask.Goal)
                : "  |  Tasks [T]";
            _hudZone.text = "Zone: " + sim.World.GetLocation(sim.World.PlayerCurrentZone).DisplayName + taskSnippet;

            float[] values = new float[]
            {
                sim.Health.PhysicalHealth,
                sim.Needs.Hunger,
                sim.Needs.Thirst,
                sim.Needs.Energy,
                sim.Needs.Sleep,
                sim.Needs.Hygiene,
                sim.Needs.MentalWellbeing,
                sim.Needs.SocialConnection,
                100f - sim.Needs.Stress,
                sim.Needs.Fitness
            };

            if (_needBars != null)
            {
                for (int i = 0; i < _needBars.Length && i < values.Length; i++)
                {
                    if (_needBars[i] != null)
                    {
                        float f = Mathf.Clamp01(values[i] / 100f);
                        var rt = _needBars[i].rectTransform;
                        rt.anchorMax = new Vector2(f, 1f);
                        _needBars[i].color = f < 0.25f ? new Color(0.88f, 0.24f, 0.24f)
                                           : (f < 0.50f ? new Color(0.92f, 0.68f, 0.20f)
                                           : new Color(0.24f, 0.78f, 0.48f));
                    }
                }
            }

            _hudNeedsText.text = string.Format(
                "HP:{0:0}%  Food:{1:0}%  Water:{2:0}%  Energy:{3:0}%  Sleep:{4:0}%\nHygiene:{5:0}%  Mood:{6:0}%  Social:{7:0}%  Stress:{8:0}%  Fit:{9:0}%{10}",
                sim.Health.PhysicalHealth, sim.Needs.Hunger, sim.Needs.Thirst, sim.Needs.Energy, sim.Needs.Sleep,
                sim.Needs.Hygiene, sim.Needs.MentalWellbeing, sim.Needs.SocialConnection, sim.Needs.Stress, sim.Needs.Fitness,
                sim.Health.CurrentIllness != IllnessType.None ? "  [" + sim.Health.CurrentIllness + "]" : ""
            );

            if (_speedoText != null)
            {
                var activeCar = DrivableVehicle.ActiveVehicle;
                bool showSpeedo = activeCar != null && activeCar.IsOccupied;
                _speedoText.transform.parent.gameObject.SetActive(showSpeedo);
                if (showSpeedo)
                {
                    _speedoText.text = string.Format("{0}\n{1:0} km/h  |  Gear [{2}]",
                        activeCar.vehicleDisplayName, activeCar.CurrentSpeedKmh, activeCar.CurrentGearLabel);
                }
            }
        }

        private void OpenModal(string title, string modalKey = "")
        {
            ClearModalBody();
            _activeModalKey = modalKey ?? string.Empty;
            _modalTitle.text = title;
            _modalPanel.SetActive(true);
            if (GameManager.Instance != null) GameManager.Instance.SetGameplayInputActive(false);
        }

        public void CloseModal()
        {
            _activeModalKey = string.Empty;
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
            _activeModalKey = string.Empty;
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

            _mobileOverlay = gameObject.AddComponent<MobileControlsOverlay>();
            _mobileOverlay.Build(_canvas.transform, _font);
        }

        private void BuildMainMenuPanel()
        {
            _mainMenuPanel = CreatePanel(_canvas.transform, "MainMenuPanel", new Color(0.03f, 0.05f, 0.09f, 0.92f), Vector2.zero, Vector2.one);
            var box = CreateVerticalBox(_mainMenuPanel.transform, 460f);
            CreateText(box, "LIFE: EVERY SECOND", 36, new Color(1f, 0.78f, 0.35f), TextAnchor.MiddleCenter);
            CreateText(box, "An Open-World Indian Life Simulation — Navjeevan City", 15, new Color(0.78f, 0.85f, 0.95f), TextAnchor.MiddleCenter);
            CreateButton(box, "New Life", new Color(0.18f, 0.58f, 0.40f), ShowCharacterCreation, 48f);
            CreateButton(box, "Continue", new Color(0.20f, 0.44f, 0.72f), delegate
            {
                string err;
                if (!GameManager.Instance.LoadFromSlot("autosave", out err))
                {
                    var slots = GameManager.Instance.GetSaveSlots();
                    if (slots.Count > 0) GameManager.Instance.LoadFromSlot(slots[0].SlotId, out err);
                    else ShowNotificationToast("No saved game yet — start a New Life!");
                }
            }, 46f);
            CreateButton(box, "Load Game", new Color(0.28f, 0.34f, 0.48f), delegate { OpenSaveLoadPanel(true); }, 44f);
            CreateButton(box, "Settings", new Color(0.24f, 0.30f, 0.40f), OpenSettingsPanel, 42f);
            CreateButton(box, "Exit", new Color(0.56f, 0.22f, 0.24f), delegate
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
            }, 40f);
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

            var mBtn = CreateButton(box, "Start Mode: Hospital Birth & Full Life", new Color(0.24f, 0.46f, 0.48f), delegate
            {
                _selectedStartMode = _selectedStartMode == StartingLifeMode.FromConception
                    ? StartingLifeMode.MvpAgeTen
                    : StartingLifeMode.FromConception;
                _modeBtnText.text = _selectedStartMode == StartingLifeMode.FromConception
                    ? "Start Mode: Hospital Birth & Full Life"
                    : "Start Mode: Quick-Start Age 10";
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
            var box = CreateVerticalBox(_prenatalPanel.transform, 580f);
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

            var topBar = CreatePanel(_hudPanel.transform, "TopBar", new Color(0.04f, 0.06f, 0.10f, 0.86f), new Vector2(0f, 0.90f), new Vector2(1f, 1f));
            _hudTopStats = CreateAnchoredText(topBar.transform, new Vector2(0.02f, 0.46f), new Vector2(0.54f, 0.95f), 16, Color.white, TextAnchor.MiddleLeft);
            _hudZone = CreateAnchoredText(topBar.transform, new Vector2(0.02f, 0.06f), new Vector2(0.50f, 0.46f), 13, new Color(0.65f, 0.88f, 1f), TextAnchor.MiddleLeft);
            _hudClock = CreateAnchoredText(topBar.transform, new Vector2(0.46f, 0.48f), new Vector2(0.98f, 0.95f), 15, new Color(1f, 0.86f, 0.46f), TextAnchor.MiddleRight);

            var speedBar = CreatePanel(topBar.transform, "SpeedBar", new Color(0f, 0f, 0f, 0f), new Vector2(0.62f, 0.06f), new Vector2(0.98f, 0.46f));
            var hlg = speedBar.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 6f;
            CreateButton(speedBar.transform, "||", new Color(0.4f, 0.22f, 0.24f), delegate { GameManager.Instance.SetSimulationSpeed(SimulationSpeed.Paused); }, 24f);
            CreateButton(speedBar.transform, "1x", new Color(0.2f, 0.42f, 0.65f), delegate { GameManager.Instance.SetSimulationSpeed(SimulationSpeed.Normal1x); }, 24f);
            CreateButton(speedBar.transform, "2x", new Color(0.2f, 0.42f, 0.65f), delegate { GameManager.Instance.SetSimulationSpeed(SimulationSpeed.Fast2x); }, 24f);
            CreateButton(speedBar.transform, "5x", new Color(0.2f, 0.42f, 0.65f), delegate { GameManager.Instance.SetSimulationSpeed(SimulationSpeed.Faster5x); }, 24f);
            CreateButton(speedBar.transform, "10x", new Color(0.2f, 0.42f, 0.65f), delegate { GameManager.Instance.SetSimulationSpeed(SimulationSpeed.Ultra10x); }, 24f);

            // Compact Bottom-Left Needs Summary + Mini Progress Bars
            var needsBox = CreatePanel(_hudPanel.transform, "NeedsBox", new Color(0.04f, 0.06f, 0.10f, 0.82f), new Vector2(0.01f, 0.015f), new Vector2(0.42f, 0.125f));
            _hudNeedsText = CreateAnchoredText(needsBox.transform, new Vector2(0.02f, 0.36f), new Vector2(0.98f, 0.96f), 11, new Color(0.92f, 0.95f, 1f), TextAnchor.MiddleLeft);

            var barsRow = CreatePanel(needsBox.transform, "NeedBarsRow", new Color(0f, 0f, 0f, 0f), new Vector2(0.02f, 0.10f), new Vector2(0.98f, 0.30f));
            var bh = barsRow.AddComponent<HorizontalLayoutGroup>();
            bh.spacing = 4f;
            _needBars = new Image[10];
            for (int i = 0; i < 10; i++)
            {
                var bg = new GameObject("BarBG_" + i);
                bg.transform.SetParent(barsRow.transform, false);
                var bgImg = bg.AddComponent<Image>();
                bgImg.color = new Color(0.14f, 0.18f, 0.24f, 0.9f);
                var fill = new GameObject("Fill");
                fill.transform.SetParent(bg.transform, false);
                var frt = fill.AddComponent<RectTransform>();
                frt.anchorMin = Vector2.zero;
                frt.anchorMax = Vector2.one;
                frt.offsetMin = Vector2.zero;
                frt.offsetMax = Vector2.zero;
                _needBars[i] = fill.AddComponent<Image>();
                _needBars[i].color = new Color(0.24f, 0.78f, 0.48f);
            }

            // Bottom-Right Quick Panels Bar
            var quickBar = CreatePanel(_hudPanel.transform, "QuickActions", new Color(0.04f, 0.06f, 0.10f, 0.84f), new Vector2(0.43f, 0.015f), new Vector2(0.99f, 0.095f));
            var qh = quickBar.AddComponent<HorizontalLayoutGroup>();
            qh.spacing = 5f;
            qh.padding = new RectOffset(5, 5, 4, 4);
            CreateButton(quickBar.transform, "Life", new Color(0.42f, 0.34f, 0.70f), OpenLifeStagePanel, 34f);
            CreateButton(quickBar.transform, "[P] Phone", new Color(0.16f, 0.56f, 0.58f), delegate { OpenSmartphonePanel("Contacts"); }, 34f);
            CreateButton(quickBar.transform, "[I] Bag", new Color(0.22f, 0.42f, 0.62f), OpenInventoryPanel, 34f);
            CreateButton(quickBar.transform, "[R] Bond", new Color(0.55f, 0.28f, 0.50f), OpenRelationshipsPanel, 34f);
            CreateButton(quickBar.transform, "[M] Map", new Color(0.20f, 0.54f, 0.42f), OpenMapPanel, 34f);
            CreateButton(quickBar.transform, "[C] Work", new Color(0.62f, 0.44f, 0.18f), OpenEducationCareerPanel, 34f);
            CreateButton(quickBar.transform, "[J] Log", new Color(0.34f, 0.36f, 0.48f), OpenJournalPanel, 34f);
            CreateButton(quickBar.transform, "Esc", new Color(0.52f, 0.22f, 0.24f), TogglePauseMenu, 34f);

            // Interaction Prompt Pill
            var promptBg = CreatePanel(_hudPanel.transform, "PromptBanner", new Color(0.04f, 0.06f, 0.12f, 0.90f), new Vector2(0.30f, 0.145f), new Vector2(0.70f, 0.205f));
            _hudPromptText = CreateAnchoredText(promptBg.transform, Vector2.zero, Vector2.one, 15, new Color(1f, 0.86f, 0.42f), TextAnchor.MiddleCenter);
            promptBg.SetActive(false);

            // Driving Speedometer Pill (bottom-right, visible while inside a DrivableVehicle)
            var speedoBg = CreatePanel(_hudPanel.transform, "SpeedometerHUD", new Color(0.05f, 0.08f, 0.14f, 0.90f), new Vector2(0.76f, 0.13f), new Vector2(0.985f, 0.22f));
            _speedoText = CreateAnchoredText(speedoBg.transform, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.96f), 14, new Color(0.55f, 0.92f, 1.0f), TextAnchor.MiddleCenter);
            speedoBg.SetActive(false);
        }

        private void BuildPausePanel()
        {
            _pausePanel = CreatePanel(_canvas.transform, "PausePanel", new Color(0.03f, 0.04f, 0.08f, 0.88f), Vector2.zero, Vector2.one);
            var box = CreateVerticalBox(_pausePanel.transform, 380f);
            CreateText(box, "PAUSED", 28, Color.white, TextAnchor.MiddleCenter);
            CreateButton(box, "Resume Life", new Color(0.18f, 0.58f, 0.40f), TogglePauseMenu, 44f);
            CreateButton(box, "Save / Load Slots", new Color(0.22f, 0.44f, 0.72f), delegate { _pausePanel.SetActive(false); OpenSaveLoadPanel(false); }, 44f);
            CreateButton(box, "Settings & Quality", new Color(0.28f, 0.34f, 0.44f), delegate { _pausePanel.SetActive(false); OpenSettingsPanel(); }, 44f);
            CreateButton(box, "Return to Main Menu", new Color(0.55f, 0.24f, 0.26f), ShowMainMenu, 44f);
        }

        private void BuildModalPanel()
        {
            _modalPanel = CreatePanel(_canvas.transform, "ModalPanel", new Color(0.02f, 0.03f, 0.06f, 0.90f), Vector2.zero, Vector2.one);
            var card = CreatePanel(_modalPanel.transform, "ModalCard", new Color(0.07f, 0.10f, 0.16f, 0.98f), new Vector2(0.12f, 0.09f), new Vector2(0.88f, 0.91f));

            var header = CreatePanel(card.transform, "ModalHeader", new Color(0.10f, 0.14f, 0.22f, 1f), new Vector2(0f, 0.88f), new Vector2(1f, 1f));
            _modalTitle = CreateAnchoredText(header.transform, new Vector2(0.03f, 0f), new Vector2(0.84f, 1f), 20, new Color(1f, 0.82f, 0.40f), TextAnchor.MiddleLeft);
            var closeBtn = CreatePanel(header.transform, "CloseBtn", new Color(0f, 0f, 0f, 0f), new Vector2(0.89f, 0.14f), new Vector2(0.98f, 0.86f));
            var closeButton = CreateButton(closeBtn.transform, "X", new Color(0.72f, 0.22f, 0.26f), CloseModal, 34f);
            var closeRt = closeButton.GetComponent<RectTransform>();
            if (closeRt != null)
            {
                closeRt.anchorMin = Vector2.zero;
                closeRt.anchorMax = Vector2.one;
                closeRt.offsetMin = Vector2.zero;
                closeRt.offsetMax = Vector2.zero;
            }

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
            var box = CreateVerticalBox(_deathPanel.transform, 480f);
            CreateText(box, "A LIFE REMEMBERED", 28, new Color(1f, 0.72f, 0.42f), TextAnchor.MiddleCenter);
            _deathSummaryText = CreateText(box, "", 16, Color.white, TextAnchor.MiddleCenter);
            CreateButton(box, "Start a New Life", new Color(0.20f, 0.48f, 0.74f), ShowMainMenu, 46f);
        }

        private void BuildToastBanner()
        {
            var toastBg = CreatePanel(_canvas.transform, "ToastBanner", new Color(0.06f, 0.14f, 0.24f, 0.95f), new Vector2(0.22f, 0.82f), new Vector2(0.78f, 0.885f));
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

        private static Transform CreateHorizontalRow(Transform parent, float height)
        {
            var go = new GameObject("Row");
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(0f, height);
            var le = go.AddComponent<LayoutElement>();
            le.minHeight = height;
            var hlg = go.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 6f;
            hlg.childControlHeight = true;
            hlg.childControlWidth = true;
            return go.transform;
        }

        private static Transform CreateVerticalBox(Transform parent, float width)
        {
            var go = new GameObject("Box");
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(width, 540f);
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
            trt.offsetMin = new Vector2(6f, 2f);
            trt.offsetMax = new Vector2(-6f, -2f);
            var txt = txtObj.AddComponent<Text>();
            txt.font = _font;
            txt.text = label;
            txt.fontSize = 13;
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
