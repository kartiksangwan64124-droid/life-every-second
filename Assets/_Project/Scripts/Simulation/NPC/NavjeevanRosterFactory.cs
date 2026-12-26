using System.Collections.Generic;
using LifeEverySecond.Simulation.Core;
using LifeEverySecond.Simulation.World;

namespace LifeEverySecond.Simulation.NPC
{
    public static class NavjeevanRosterFactory
    {
        public static List<NPCProfile> CreateInitialRoster(WorldSystem world, RelationshipSystem relationships, DeterministicRng rng)
        {
            var roster = new List<NPCProfile>();

            // 1. Father
            roster.Add(BuildNpc("npc_father", "Rajesh Sharma", 40, "Father (Civil Engineer)", true,
                NavjeevanLocationId.PlayerHome, NavjeevanLocationId.Workplace,
                0.78f, 0.82f, 0.88f, 0.45f, 0.72f,
                0.55f, 0.80f, 0.90f, 0.78f, 0.22f, 0.62f, 0.48f, 0.40f, 45000f,
                "Middle-class stable", "Sharma family patriarch", "Ensure his children get a great education",
                new string[] { "Architecture", "Morning News", "Tea" },
                new string[] { "Discipline", "Honesty" }, new string[] { "Laziness", "Broken promises" },
                world, RelationshipType.Parent, 82f, 80f, 84f, 90f, relationships, rng));

            // 2. Mother
            roster.Add(BuildNpc("npc_mother", "Meera Sharma", 37, "Mother (Home Tutor)", true,
                NavjeevanLocationId.PlayerHome, NavjeevanLocationId.PlayerHome,
                0.92f, 0.64f, 0.90f, 0.65f, 0.85f,
                0.68f, 0.72f, 0.92f, 0.94f, 0.10f, 0.70f, 0.72f, 0.28f, 22000f,
                "Middle-class stable", "Sharma family matriarch", "Keep the family healthy and close",
                new string[] { "Cooking", "Gardening", "Classical Music" },
                new string[] { "Kindness", "Cleanliness" }, new string[] { "Disrespect", "Skipping meals" },
                world, RelationshipType.Parent, 88f, 92f, 85f, 92f, relationships, rng));

            // 3. Sister
            roster.Add(BuildNpc("npc_sister", "Ananya Sharma", 7, "Younger Sister", true,
                NavjeevanLocationId.PlayerHome, NavjeevanLocationId.School,
                0.80f, 0.50f, 0.70f, 0.88f, 0.48f,
                0.76f, 0.60f, 0.74f, 0.82f, 0.18f, 0.86f, 0.78f, 0.55f, 150f,
                "Middle-class stable", "Sharma family", "Learn drawing and win school race",
                new string[] { "Drawing", "Park Swings", "Sweets" },
                new string[] { "Stories", "Helping with homework" }, new string[] { "Teasing" },
                world, RelationshipType.Sibling, 74f, 82f, 65f, 88f, relationships, rng));

            // 4. Classmate / Neighbour Best Prospect
            roster.Add(BuildNpc("npc_kabir", "Kabir Verma", 10, "Classmate & Neighbour", false,
                NavjeevanLocationId.ResidentialSouth, NavjeevanLocationId.School,
                0.76f, 0.62f, 0.74f, 0.85f, 0.65f,
                0.84f, 0.74f, 0.76f, 0.80f, 0.24f, 0.72f, 0.54f, 0.68f, 220f,
                "Comfortable", "Verma family next door", "Make the school cricket team",
                new string[] { "Cricket", "Cycling", "Video Games" },
                new string[] { "Loyalty", "Sports" }, new string[] { "Snitching", "Insults" },
                world, RelationshipType.Classmate, 56f, 54f, 52f, 45f, relationships, rng));

            // 5. Classmate Scholar
            roster.Add(BuildNpc("npc_riya", "Riya Kapoor", 10, "Classmate", false,
                NavjeevanLocationId.ResidentialNorth, NavjeevanLocationId.School,
                0.68f, 0.88f, 0.86f, 0.52f, 0.75f,
                0.38f, 0.78f, 0.88f, 0.74f, 0.12f, 0.94f, 0.66f, 0.32f, 350f,
                "Upper-middle class", "Kapoor doctors & teachers", "Top the state science olympiad",
                new string[] { "Science", "Astronomy", "Reading" },
                new string[] { "Studying", "Politeness" }, new string[] { "Rudeness", "Cheating" },
                world, RelationshipType.Classmate, 48f, 46f, 58f, 38f, relationships, rng));

            // 6. Classmate Rival/Prankster
            roster.Add(BuildNpc("npc_arjun", "Arjun Patel", 11, "Classmate", false,
                NavjeevanLocationId.ResidentialSouth, NavjeevanLocationId.School,
                0.44f, 0.58f, 0.45f, 0.78f, 0.35f,
                0.82f, 0.72f, 0.42f, 0.40f, 0.62f, 0.58f, 0.45f, 0.88f, 180f,
                "Working class", "Lives near railway crossing", "Become the most popular kid at school",
                new string[] { "Pranks", "Kite Flying", "Street Food" },
                new string[] { "Boldness", "Samosas" }, new string[] { "Being lectured" },
                world, RelationshipType.Classmate, 36f, 34f, 38f, 30f, relationships, rng));

            // 7. Teacher
            roster.Add(BuildNpc("npc_sunita", "Mrs. Sunita Nair", 44, "School Teacher", false,
                NavjeevanLocationId.ResidentialNorth, NavjeevanLocationId.School,
                0.65f, 0.75f, 0.94f, 0.40f, 0.80f,
                0.52f, 0.82f, 0.95f, 0.76f, 0.16f, 0.78f, 0.50f, 0.20f, 28000f,
                "Stable educator", "Moved from Kerala 15 years ago", "Inspire curious thinkers in Navjeevan",
                new string[] { "Mathematics", "Debate", "Filter Coffee" },
                new string[] { "Homework", "Respect" }, new string[] { "Disruption", "Lying" },
                world, RelationshipType.Teacher, 52f, 45f, 70f, 35f, relationships, rng));

            // 8. Shopkeeper
            roster.Add(BuildNpc("npc_harish", "Harish Gupta", 56, "Kirana Shopkeeper", false,
                NavjeevanLocationId.GroceryShop, NavjeevanLocationId.GroceryShop,
                0.84f, 0.68f, 0.72f, 0.74f, 0.78f,
                0.88f, 0.70f, 0.75f, 0.86f, 0.15f, 0.60f, 0.52f, 0.46f, 32000f,
                "Small business owner", "Runs Gupta Kirana for 30 years", "Keep the neighbourhood well-stocked",
                new string[] { "Cricket Radio", "Chai", "City Gossip" },
                new string[] { "Polite kids", "Prompt payment" }, new string[] { "Shoplifting" },
                world, RelationshipType.Neighbour, 55f, 52f, 58f, 42f, relationships, rng));

            // 9. Doctor
            roster.Add(BuildNpc("npc_vikram", "Dr. Vikram Malhotra", 39, "Hospital Physician", false,
                NavjeevanLocationId.ResidentialNorth, NavjeevanLocationId.Hospital,
                0.72f, 0.86f, 0.92f, 0.46f, 0.86f,
                0.46f, 0.88f, 0.94f, 0.82f, 0.10f, 0.88f, 0.42f, 0.25f, 65000f,
                "Affluent professional", "Medical family", "Modernize Navjeevan General Hospital",
                new string[] { "Public Health", "Jogging", "Chess" },
                new string[] { "Healthy habits", "Hygiene" }, new string[] { "Neglecting health" },
                world, RelationshipType.Neighbour, 50f, 45f, 76f, 22f, relationships, rng));

            // 10. Young Tech Neighbour
            roster.Add(BuildNpc("npc_priya", "Priya Deshmukh", 24, "Software Engineer", false,
                NavjeevanLocationId.ResidentialNorth, NavjeevanLocationId.Workplace,
                0.70f, 0.90f, 0.82f, 0.62f, 0.68f,
                0.44f, 0.78f, 0.84f, 0.76f, 0.14f, 0.92f, 0.60f, 0.62f, 48000f,
                "Rising earner", "First engineer in her family", "Launch an indie tech startup",
                new string[] { "Coding", "Startups", "Badminton" },
                new string[] { "Curiosity", "Tech talk" }, new string[] { "Narrow-mindedness" },
                world, RelationshipType.Neighbour, 45f, 44f, 60f, 20f, relationships, rng));

            // 11. Grandmotherly Neighbour
            roster.Add(BuildNpc("npc_kamla", "Kamla Devi", 68, "Retired Elder Neighbour", false,
                NavjeevanLocationId.ResidentialSouth, NavjeevanLocationId.Park,
                0.95f, 0.30f, 0.92f, 0.64f, 0.90f,
                0.60f, 0.66f, 0.94f, 0.96f, 0.05f, 0.65f, 0.78f, 0.15f, 18000f,
                "Pensioner", "Lives alone, children abroad", "Share wisdom and warmth with neighbourhood kids",
                new string[] { "Storytelling", "Sweets", "Morning Walks" },
                new string[] { "Respectful visits", "Company" }, new string[] { "Loneliness" },
                world, RelationshipType.Neighbour, 62f, 70f, 75f, 38f, relationships, rng));

            // 12. Young Colleague / Banker
            roster.Add(BuildNpc("npc_rohan", "Rohan Khanna", 26, "Civic & Finance Officer", false,
                NavjeevanLocationId.ResidentialNorth, NavjeevanLocationId.Workplace,
                0.56f, 0.89f, 0.66f, 0.55f, 0.52f,
                0.78f, 0.85f, 0.64f, 0.52f, 0.34f, 0.68f, 0.44f, 0.76f, 42000f,
                "Ambitious earner", "Business family", "Climb Navjeevan financial circles",
                new string[] { "Markets", "Fitness", "Watches" },
                new string[] { "Ambition", "Punctuality" }, new string[] { "Poor hygiene" },
                world, RelationshipType.Acquaintance, 35f, 32f, 44f, 15f, relationships, rng));

            // Seed initial realistic NPC-to-NPC bonds & family links
            relationships.SetNpcPairBond("npc_father", "npc_mother", 92f);
            relationships.SetNpcPairBond("npc_father", "npc_sister", 86f);
            relationships.SetNpcPairBond("npc_mother", "npc_sister", 90f);
            relationships.SetNpcPairBond("npc_kabir", "npc_arjun", 42f);
            relationships.SetNpcPairBond("npc_kabir", "npc_riya", 62f);
            relationships.SetNpcPairBond("npc_priya", "npc_rohan", 68f);
            relationships.SetNpcPairBond("npc_vikram", "npc_sunita", 64f);
            relationships.SetNpcPairBond("npc_harish", "npc_kamla", 74f);

            // Wire initial married couple & parent-child links
            for (int i = 0; i < roster.Count; i++)
            {
                NPCProfile n = roster[i];
                if (n.Id == "npc_father" || n.Id == "npc_mother")
                {
                    n.IsMarried = true;
                    n.ChildrenNpcIds.Add("npc_sister");
                }
                else if (n.Id == "npc_sister")
                {
                    n.ParentNpcId = "npc_father";
                }
            }

            return roster;
        }

        public static NPCProfile CreateChildNpc(string id, string fullName, WorldSystem world, RelationshipSystem relationships)
        {
            var schedule = new List<ScheduleSlot>
            {
                new ScheduleSlot { StartHour = 0, EndHour = 7, Location = NavjeevanLocationId.PlayerHome, ActivityLabel = "Sleeping" },
                new ScheduleSlot { StartHour = 7, EndHour = 13, Location = NavjeevanLocationId.PlayerHome, ActivityLabel = "Playing & Learning at Home" },
                new ScheduleSlot { StartHour = 13, EndHour = 17, Location = NavjeevanLocationId.Park, ActivityLabel = "Afternoon Playtime" },
                new ScheduleSlot { StartHour = 17, EndHour = 24, Location = NavjeevanLocationId.PlayerHome, ActivityLabel = "Family Evening & Sleep" }
            };

            WorldPosition pos = world.GetLocation(NavjeevanLocationId.PlayerHome).EntrancePosition;
            relationships.EnsureRelationship(id, RelationshipType.Child, 85f, 95f, 70f, 80f, 85f);

            return new NPCProfile
            {
                Id = id,
                FullName = fullName,
                AgeYears = 0,
                RoleLabel = "Your Child",
                IsFamily = true,
                HomeLocation = NavjeevanLocationId.PlayerHome,
                PrimaryDayLocation = NavjeevanLocationId.PlayerHome,
                Personality = new PersonalityProfile
                {
                    Warmth = 0.88f, Ambition = 0.60f, Integrity = 0.80f, Humor = 0.82f, Patience = 0.58f,
                    Extraversion = 0.72f, Confidence = 0.62f, Honesty = 0.82f, Kindness = 0.88f,
                    Aggression = 0.12f, Curiosity = 0.90f, EmotionalSensitivity = 0.75f, RiskTolerance = 0.48f,
                    FinancialCondition = "Dependent", FamilyBackground = "Raised in Navjeevan City",
                    PersonalGoal = "Grow up happy and curious",
                    Interests = new List<string> { "Stories", "Games", "Drawing" },
                    Likes = new List<string> { "Family time", "Sweets" },
                    Dislikes = new List<string> { "Loud arguments" }
                },
                DailySchedule = schedule,
                Emotion = EmotionalState.Happy,
                CurrentLocation = NavjeevanLocationId.PlayerHome,
                Position = pos,
                CurrentActivity = "Playing at Home",
                Tier = NPCSimulationTier.Full,
                LastAutonomousChatDay = -1,
                LastAutonomousLifeTickDay = -1,
                WalletINR = 0f,
                Hunger = 88f,
                Energy = 92f,
                Stress = 5f,
                SocialNeed = 82f,
                CurrentGoalProgress = 10f,
                EducationLevel = NPCEducationLevel.None,
                SchoolGrade = 0,
                SkillScore = 10f,
                CareerTitle = "Child",
                CareerLevel = 0,
                IsEmployed = false,
                MonthlySalaryINR = 0f,
                SocialReputation = 55f,
                Loyalty = 85f,
                PartnerNpcId = string.Empty,
                IsMarried = false,
                ParentNpcId = "Player",
                ChildrenNpcIds = new List<string>(),
                RecentConversationLines = new List<string>()
            };
        }

        private static NPCProfile BuildNpc(
            string id, string name, int age, string role, bool isFamily,
            NavjeevanLocationId home, NavjeevanLocationId dayLoc,
            float warmth, float ambition, float integrity, float humor, float patience,
            float extraversion, float confidence, float honesty, float kindness,
            float aggression, float curiosity, float emoSensitivity, float riskTolerance,
            float walletInr, string fin, string bg, string goal,
            string[] interests, string[] likes, string[] dislikes,
            WorldSystem world, RelationshipType relType,
            float trust, float affection, float respect, float fam,
            RelationshipSystem relationships, DeterministicRng rng)
        {
            var schedule = new List<ScheduleSlot>
            {
                new ScheduleSlot { StartHour = 0, EndHour = 7, Location = home, ActivityLabel = "Sleeping" },
                new ScheduleSlot { StartHour = 7, EndHour = 8, Location = home, ActivityLabel = "Morning Routine & Breakfast" },
                new ScheduleSlot { StartHour = 8, EndHour = 15, Location = dayLoc, ActivityLabel = dayLoc == NavjeevanLocationId.School ? "Attending School" : (dayLoc == home ? "Managing Home" : "Working") },
                new ScheduleSlot { StartHour = 15, EndHour = 17, Location = age <= 15 || age >= 65 ? NavjeevanLocationId.Park : NavjeevanLocationId.GroceryShop, ActivityLabel = "Evening Walk & Socializing" },
                new ScheduleSlot { StartHour = 17, EndHour = 21, Location = home, ActivityLabel = "Evening Family Time & Dinner" },
                new ScheduleSlot { StartHour = 21, EndHour = 24, Location = home, ActivityLabel = "Resting & Sleeping" }
            };

            WorldPosition startPos = world.GetLocation(home).EntrancePosition;
            startPos.X += rng.RangeFloat(-2.5f, 2.5f);
            startPos.Z += rng.RangeFloat(-2.5f, 2.5f);

            relationships.EnsureRelationship(id, relType, trust, affection, respect, fam, 55f);

            return new NPCProfile
            {
                Id = id,
                FullName = name,
                AgeYears = age,
                RoleLabel = role,
                IsFamily = isFamily,
                HomeLocation = home,
                PrimaryDayLocation = dayLoc,
                Personality = new PersonalityProfile
                {
                    Warmth = warmth,
                    Ambition = ambition,
                    Integrity = integrity,
                    Humor = humor,
                    Patience = patience,
                    Extraversion = extraversion,
                    Confidence = confidence,
                    Honesty = honesty,
                    Kindness = kindness,
                    Aggression = aggression,
                    Curiosity = curiosity,
                    EmotionalSensitivity = emoSensitivity,
                    RiskTolerance = riskTolerance,
                    FinancialCondition = fin,
                    FamilyBackground = bg,
                    PersonalGoal = goal,
                    Interests = new List<string>(interests),
                    Likes = new List<string>(likes),
                    Dislikes = new List<string>(dislikes)
                },
                DailySchedule = schedule,
                Emotion = EmotionalState.Content,
                CurrentLocation = home,
                Position = startPos,
                CurrentActivity = "Morning Routine",
                Tier = NPCSimulationTier.Full,
                LastAutonomousChatDay = -1,
                LastAutonomousLifeTickDay = -1,
                WalletINR = walletInr,
                Hunger = 84f,
                Energy = 85f,
                Stress = 18f,
                SocialNeed = 72f,
                CurrentGoalProgress = 25f,
                EducationLevel = age <= 17 && age >= 6 ? NPCEducationLevel.School : (age <= 22 && age >= 18 ? NPCEducationLevel.College : (age >= 23 ? NPCEducationLevel.Graduated : NPCEducationLevel.None)),
                SchoolGrade = age >= 6 && age <= 17 ? age - 5 : (age >= 18 ? 12 : 0),
                SkillScore = age <= 12 ? 22f : (age <= 17 ? 42f : 65f + ambition * 20f),
                CareerTitle = role,
                CareerLevel = age >= 18 && age < 65 ? 2 : 0,
                IsEmployed = age >= 18 && age < 65,
                MonthlySalaryINR = age >= 18 && age < 65 ? (18000f + ambition * 42000f) : 0f,
                SocialReputation = 50f + integrity * 25f,
                Loyalty = 45f + integrity * 35f,
                PartnerNpcId = id == "npc_father" ? "npc_mother" : (id == "npc_mother" ? "npc_father" : string.Empty),
                IsMarried = id == "npc_father" || id == "npc_mother",
                ParentNpcId = string.Empty,
                ChildrenNpcIds = new List<string>(),
                RecentConversationLines = new List<string>()
            };
        }
    }
}
