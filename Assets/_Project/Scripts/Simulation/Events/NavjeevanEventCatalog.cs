using System.Collections.Generic;
using LifeEverySecond.Simulation.World;

namespace LifeEverySecond.Simulation.Events
{
    public static class NavjeevanEventCatalog
    {
        public static List<GameEventDefinition> CreateCatalog()
        {
            var list = new List<GameEventDefinition>();

            // 1
            list.Add(new GameEventDefinition
            {
                Id = "evt_pocket_money_lost",
                Title = "Torn Pocket on Navjeevan Main Street",
                Description = "While walking near the crossing, you notice a hole in your pocket and Rs. 50 missing!",
                Category = EventCategory.Financial,
                MinAge = 6, MaxAge = 18, BaseProbability = 0.22f, CooldownDays = 10,
                Choices = new List<EventChoiceOption>
                {
                    new EventChoiceOption { Id = "search_carefully", Label = "Retrace your steps carefully", CashDelta = -10f, EnergyDelta = -8f, DisciplineDelta = 2f, OutcomeText = "You recovered most of your coins after searching calmly.", LongTermTag = "CarefulWithMoney" },
                    new EventChoiceOption { Id = "ask_harish", Label = "Tell Kaka Harish at the shop", CashDelta = 0f, CharismaDelta = 2f, TargetNpcId = "npc_harish", NpcTrustDelta = 4f, NpcAffectionDelta = 3f, OutcomeText = "Harish Kaka gives you water and reminds you to check your pockets." }
                }
            });

            // 2
            list.Add(new GameEventDefinition
            {
                Id = "evt_science_exhibition",
                Title = "Navjeevan School Science Fair",
                Description = "Mrs. Sunita Nair invites students to present a quick working project for extra merit points.",
                Category = EventCategory.School,
                MinAge = 6, MaxAge = 17, BaseProbability = 0.26f, CooldownDays = 12,
                Choices = new List<EventChoiceOption>
                {
                    new EventChoiceOption { Id = "team_riya", Label = "Team up with Riya Kapoor", EnergyDelta = -12f, IntelligenceDelta = 4f, ReputationDelta = 4f, TargetNpcId = "npc_riya", NpcTrustDelta = 8f, NpcAffectionDelta = 6f, OutcomeText = "Your water-filter model won applause from teachers!", LongTermTag = "ScienceFairWinner" },
                    new EventChoiceOption { Id = "solo_skip", Label = "Watch from the back row", EnergyDelta = 4f, MoodDelta = -2f, OutcomeText = "You saved energy, though you wished you had participated." }
                }
            });

            // 3
            list.Add(new GameEventDefinition
            {
                Id = "evt_gulmohar_cricket",
                Title = "Gulmohar Park Street Cricket",
                Description = "Kabir Verma waves you over for an impromptu 6-over tennis-ball match in the park.",
                Category = EventCategory.Friendship,
                MinAge = 6, MaxAge = 24, BaseProbability = 0.30f, CooldownDays = 5,
                Choices = new List<EventChoiceOption>
                {
                    new EventChoiceOption { Id = "play_hard", Label = "Join and open the batting!", EnergyDelta = -15f, MoodDelta = 14f, TargetNpcId = "npc_kabir", NpcTrustDelta = 7f, NpcAffectionDelta = 9f, OutcomeText = "You hit two boundaries and bonded closely with Kabir.", LongTermTag = "ParkCricketBuddy" },
                    new EventChoiceOption { Id = "cheer_only", Label = "Keep score from the bench", EnergyDelta = -3f, MoodDelta = 5f, TargetNpcId = "npc_kabir", NpcTrustDelta = 3f, OutcomeText = "Relaxed evening cheering on the neighbourhood kids." }
                }
            });

            // 4
            list.Add(new GameEventDefinition
            {
                Id = "evt_monsoon_downpour",
                Title = "Sudden Navjeevan Cloudburst",
                Description = "Dark clouds burst open over Navjeevan City, soaking roads in minutes.",
                Category = EventCategory.Health,
                MinAge = 6, MaxAge = 90, BaseProbability = 0.24f, CooldownDays = 9,
                Choices = new List<EventChoiceOption>
                {
                    new EventChoiceOption { Id = "dash_rain", Label = "Run straight through the rain", HealthDelta = -8f, EnergyDelta = -10f, MoodDelta = 6f, OutcomeText = "Thrilling run home, though your throat feels scratchy." },
                    new EventChoiceOption { Id = "shelter_wait", Label = "Wait safely under an awning", EnergyDelta = -2f, DisciplineDelta = 2f, OutcomeText = "You waited out the worst of the rain and stayed dry." }
                }
            });

            // 5
            list.Add(new GameEventDefinition
            {
                Id = "evt_family_conflict",
                Title = "Dinner Table Debate",
                Description = "Rajesh Sharma questions whether you are managing your time well between play and studies/work.",
                Category = EventCategory.Family,
                MinAge = 8, MaxAge = 25, BaseProbability = 0.22f, CooldownDays = 10,
                Choices = new List<EventChoiceOption>
                {
                    new EventChoiceOption { Id = "listen_calmly", Label = "Listen respectfully and share your plan", DisciplineDelta = 3f, MoodDelta = 2f, TargetNpcId = "npc_father", NpcTrustDelta = 6f, NpcAffectionDelta = 4f, OutcomeText = "Your father nods appreciatively at your maturity.", LongTermTag = "RespectfulChild" },
                    new EventChoiceOption { Id = "argue_back", Label = "Snap back and storm to your room", MoodDelta = -8f, TargetNpcId = "npc_father", NpcTrustDelta = -8f, NpcAffectionDelta = -6f, OutcomeText = "The house feels tense for the rest of the evening." }
                }
            });

            // 6
            list.Add(new GameEventDefinition
            {
                Id = "evt_diwali_mela",
                Title = "Navjeevan Enclave Evening Mela",
                Description = "String lights glow across Community Park with chaat stalls, lanterns, and music.",
                Category = EventCategory.Celebration,
                MinAge = 5, MaxAge = 95, BaseProbability = 0.25f, CooldownDays = 15,
                Choices = new List<EventChoiceOption>
                {
                    new EventChoiceOption { Id = "buy_sweets", Label = "Buy sweets to share (Rs. 80)", CashDelta = -80f, MoodDelta = 18f, ReputationDelta = 5f, TargetNpcId = "npc_mother", NpcAffectionDelta = 9f, OutcomeText = "Everyone beams as you share warm jalebis and sweets!", LongTermTag = "GenerousCelebrator" },
                    new EventChoiceOption { Id = "enjoy_lights", Label = "Walk around and enjoy the music", MoodDelta = 10f, EnergyDelta = -5f, OutcomeText = "A joyful evening under the glowing lanterns." }
                }
            });

            // 7
            list.Add(new GameEventDefinition
            {
                Id = "evt_arjun_dare",
                Title = "Arjun's Back-Gate Dare",
                Description = "Arjun Patel whispers a plan to slip out behind school for spicy street snacks.",
                Category = EventCategory.School,
                MinAge = 9, MaxAge = 17, BaseProbability = 0.22f, CooldownDays = 11,
                Choices = new List<EventChoiceOption>
                {
                    new EventChoiceOption { Id = "refuse_firmly", Label = "Refuse and stay in class", DisciplineDelta = 4f, ReputationDelta = 3f, TargetNpcId = "npc_sunita", NpcTrustDelta = 5f, OutcomeText = "Mrs. Nair notices your focus; Arjun shrugs and walks off.", LongTermTag = "RuleKeeper" },
                    new EventChoiceOption { Id = "sneak_out", Label = "Join Arjun for the dare", CashDelta = -30f, MoodDelta = 8f, DisciplineDelta = -4f, ReputationDelta = -4f, TargetNpcId = "npc_arjun", NpcTrustDelta = 7f, NpcAffectionDelta = 6f, OutcomeText = "The snacks were great, though your attendance took a hit!", LongTermTag = "RebelliousStreak" }
                }
            });

            // 8
            list.Add(new GameEventDefinition
            {
                Id = "evt_lost_wallet",
                Title = "Dropped Wallet Outside Gupta Kirana",
                Description = "You spot a thick leather wallet lying near the footpath with Rs. 500 and an ID card inside.",
                Category = EventCategory.Unexpected,
                MinAge = 8, MaxAge = 90, BaseProbability = 0.20f, CooldownDays = 14,
                Choices = new List<EventChoiceOption>
                {
                    new EventChoiceOption { Id = "return_wallet", Label = "Hand it straight to Harish Kaka to return", ReputationDelta = 10f, MoodDelta = 10f, TargetNpcId = "npc_harish", NpcTrustDelta = 12f, NpcAffectionDelta = 8f, OutcomeText = "The owner thanks you warmly and word of your honesty spreads!", LongTermTag = "HonestCitizen" },
                    new EventChoiceOption { Id = "pocket_cash", Label = "Quietly pocket the Rs. 500", CashDelta = 500f, ReputationDelta = -10f, MoodDelta = -6f, OutcomeText = "Your pocket is heavier, though guilt lingers whenever you pass the shop.", LongTermTag = "KeptLostWallet" }
                }
            });

            // 9
            list.Add(new GameEventDefinition
            {
                Id = "evt_dadi_wisdom",
                Title = "Bench Chat with Kamla Dadi",
                Description = "Dadi Kamla Devi sits alone in Gulmohar Park holding a box of homemade laddoos.",
                Category = EventCategory.Friendship,
                MinAge = 6, MaxAge = 90, BaseProbability = 0.25f, CooldownDays = 8,
                Choices = new List<EventChoiceOption>
                {
                    new EventChoiceOption { Id = "sit_listen", Label = "Sit and listen to her stories", MoodDelta = 12f, CharismaDelta = 2f, TargetNpcId = "npc_kamla", NpcTrustDelta = 8f, NpcAffectionDelta = 12f, OutcomeText = "She smiles brightly and insists you take two laddoos!", LongTermTag = "KindToElders" },
                    new EventChoiceOption { Id = "wave_hurry", Label = "Wave politely and keep walking", TargetNpcId = "npc_kamla", NpcAffectionDelta = 1f, OutcomeText = "You exchange warm waves as you pass." }
                }
            });

            // 10
            list.Add(new GameEventDefinition
            {
                Id = "evt_footpath_slip",
                Title = "Unexpected Footpath Accident",
                Description = "A loose paving stone near the market road catches your foot and you take a tumble.",
                Category = EventCategory.Health,
                MinAge = 6, MaxAge = 90, BaseProbability = 0.16f, CooldownDays = 14,
                Choices = new List<EventChoiceOption>
                {
                    new EventChoiceOption { Id = "visit_doctor", Label = "Get bandaged by Dr. Vikram (Rs. 120)", CashDelta = -120f, HealthDelta = 4f, TargetNpcId = "npc_vikram", NpcTrustDelta = 5f, OutcomeText = "Dr. Vikram cleans the scrape cleanly and checks your reflexes." },
                    new EventChoiceOption { Id = "walk_off", Label = "Brush dust off and walk it off", HealthDelta = -10f, EnergyDelta = -6f, OutcomeText = "Your knee aches for the rest of the day." }
                }
            });

            // 11
            list.Add(new GameEventDefinition
            {
                Id = "evt_coding_mentorship",
                Title = "Weekend Tech Session with Priya",
                Description = "Priya Deshmukh offers to show neighbours how to build apps and logic puzzles.",
                Category = EventCategory.Career,
                MinAge = 10, MaxAge = 45, BaseProbability = 0.22f, CooldownDays = 12,
                Choices = new List<EventChoiceOption>
                {
                    new EventChoiceOption { Id = "attend_workshop", Label = "Join Priya's coding workshop", EnergyDelta = -10f, IntelligenceDelta = 5f, TargetNpcId = "npc_priya", NpcTrustDelta = 8f, NpcAffectionDelta = 6f, OutcomeText = "You picked up sharp problem-solving tricks!", LongTermTag = "TechMentee" },
                    new EventChoiceOption { Id = "skip_workshop", Label = "Save your afternoon for rest", EnergyDelta = 8f, OutcomeText = "You took an easy afternoon instead." }
                }
            });

            // 12
            list.Add(new GameEventDefinition
            {
                Id = "evt_emergency_expense",
                Title = "Unexpected Household Repair",
                Description = "A sudden water-pump breakdown requires urgent funds today.",
                Category = EventCategory.Financial,
                MinAge = 18, MaxAge = 90, BaseProbability = 0.22f, CooldownDays = 14,
                Choices = new List<EventChoiceOption>
                {
                    new EventChoiceOption { Id = "pay_repair", Label = "Pay technician immediately (Rs. 900)", CashDelta = -900f, MoodDelta = -4f, ReputationDelta = 3f, OutcomeText = "Water supply restored smoothly without borrowing." },
                    new EventChoiceOption { Id = "diy_fix", Label = "Attempt DIY fix with basic tools", EnergyDelta = -18f, CashDelta = -200f, IntelligenceDelta = 2f, OutcomeText = "Took hours of sweat, but you saved Rs. 700!" }
                }
            });

            // 13
            list.Add(new GameEventDefinition
            {
                Id = "evt_merit_scholarship",
                Title = "Navjeevan Merit Scholarship Award",
                Description = "Your consistent effort earns a surprise academic recognition prize!",
                Category = EventCategory.School,
                MinAge = 8, MaxAge = 24, BaseProbability = 0.18f, CooldownDays = 20,
                Choices = new List<EventChoiceOption>
                {
                    new EventChoiceOption { Id = "accept_prize", Label = "Accept certificate & Rs. 500 stipend", CashDelta = 500f, MoodDelta = 16f, ReputationDelta = 8f, TargetNpcId = "npc_mother", NpcAffectionDelta = 10f, OutcomeText = "Your parents couldn't be prouder of your achievement!", LongTermTag = "MeritScholar" }
                }
            });

            // 14
            list.Add(new GameEventDefinition
            {
                Id = "evt_career_side_gig",
                Title = "Local Business Opportunity",
                Description = "Rohan Khanna knows a Navjeevan trader looking for someone sharp to organize weekend accounts.",
                Category = EventCategory.Career,
                MinAge = 16, MaxAge = 65, BaseProbability = 0.20f, CooldownDays = 14,
                Choices = new List<EventChoiceOption>
                {
                    new EventChoiceOption { Id = "take_gig", Label = "Take the weekend contract (+Rs. 1,500)", CashDelta = 1500f, EnergyDelta = -20f, DisciplineDelta = 3f, TargetNpcId = "npc_rohan", NpcTrustDelta = 6f, OutcomeText = "Hard weekend work paid off with a tidy bonus!", LongTermTag = "Hustler" },
                    new EventChoiceOption { Id = "decline_gig", Label = "Focus on personal time instead", MoodDelta = 6f, OutcomeText = "You protected your work-life balance." }
                }
            });

            return list;
        }
    }
}
