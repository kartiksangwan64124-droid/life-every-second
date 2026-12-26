using System;
using System.Collections.Generic;
using LifeEverySecond.Simulation.Core;

namespace LifeEverySecond.Simulation.Character
{
    public enum GenderOption
    {
        Male = 0,
        Female = 1,
        NonBinary = 2
    }

    public enum AcademicStream
    {
        None = 0,
        ScienceSTEM = 1,
        BiologyMedical = 2,
        CommerceFinance = 3,
        ArtsHumanities = 4,
        VocationalTech = 5
    }

    public sealed class CharacterStatsSystem
    {
        public string FullName { get; set; }
        public GenderOption Gender { get; set; }
        public int Seed { get; set; }
        public string HomeDistrict { get; set; }

        public float Intelligence { get; private set; }
        public float Charisma { get; private set; }
        public float Discipline { get; private set; }
        public float Creativity { get; private set; }
        public float Strength { get; private set; }
        public float EmotionalResilience { get; private set; }
        public float Reputation { get; private set; }

        public string PrimaryHobby { get; set; }
        public string LifeAspiration { get; set; }
        public AcademicStream ChosenStream { get; set; }
        public int LegacyPoints { get; private set; }

        public CharacterStatsSystem(string fullName, GenderOption gender, int seed, DeterministicRng rng)
        {
            FullName = string.IsNullOrEmpty(fullName) ? "Aarav Sharma" : fullName;
            Gender = gender;
            Seed = seed;
            HomeDistrict = "Navjeevan Enclave, Navjeevan City";

            Intelligence = rng.Range(42, 68);
            Charisma = rng.Range(40, 68);
            Discipline = rng.Range(38, 65);
            Creativity = rng.Range(40, 70);
            Strength = rng.Range(42, 66);
            EmotionalResilience = rng.Range(42, 68);
            Reputation = 50f;

            PrimaryHobby = "Undecided";
            LifeAspiration = "Build a meaningful life in Navjeevan City";
            ChosenStream = AcademicStream.None;
            LegacyPoints = 0;
        }

        public void ModifyIntelligence(float delta) { Intelligence = Clamp(Intelligence + delta); }
        public void ModifyCharisma(float delta) { Charisma = Clamp(Charisma + delta); }
        public void ModifyDiscipline(float delta) { Discipline = Clamp(Discipline + delta); }
        public void ModifyCreativity(float delta) { Creativity = Clamp(Creativity + delta); }
        public void ModifyStrength(float delta) { Strength = Clamp(Strength + delta); }
        public void ModifyEmotionalResilience(float delta) { EmotionalResilience = Clamp(EmotionalResilience + delta); }
        public void ModifyReputation(float delta) { Reputation = Clamp(Reputation + delta); }
        public void AddLegacyPoints(int delta) { LegacyPoints = Math.Max(0, LegacyPoints + delta); }

        private static float Clamp(float v)
        {
            if (v < 0f) return 0f;
            if (v > 100f) return 100f;
            return v;
        }

        public Dictionary<string, object> ToDict()
        {
            var d = new Dictionary<string, object>();
            d["fullName"] = FullName;
            d["gender"] = (int)Gender;
            d["seed"] = Seed;
            d["homeDistrict"] = HomeDistrict;
            d["intelligence"] = Intelligence;
            d["charisma"] = Charisma;
            d["discipline"] = Discipline;
            d["creativity"] = Creativity;
            d["strength"] = Strength;
            d["emotionalResilience"] = EmotionalResilience;
            d["reputation"] = Reputation;
            d["hobby"] = PrimaryHobby;
            d["aspiration"] = LifeAspiration;
            d["stream"] = (int)ChosenStream;
            d["legacy"] = LegacyPoints;
            return d;
        }

        public void LoadFromDict(Dictionary<string, object> d)
        {
            if (d == null) return;
            FullName = JsonCodec.GetString(d, "fullName", "Aarav Sharma");
            Gender = (GenderOption)JsonCodec.GetInt(d, "gender", 0);
            Seed = JsonCodec.GetInt(d, "seed", 101);
            HomeDistrict = JsonCodec.GetString(d, "homeDistrict", "Navjeevan Enclave, Navjeevan City");
            Intelligence = JsonCodec.GetFloat(d, "intelligence", 50f);
            Charisma = JsonCodec.GetFloat(d, "charisma", 50f);
            Discipline = JsonCodec.GetFloat(d, "discipline", 50f);
            Creativity = JsonCodec.GetFloat(d, "creativity", 50f);
            Strength = JsonCodec.GetFloat(d, "strength", 50f);
            EmotionalResilience = JsonCodec.GetFloat(d, "emotionalResilience", 50f);
            Reputation = JsonCodec.GetFloat(d, "reputation", 50f);
            PrimaryHobby = JsonCodec.GetString(d, "hobby", "Undecided");
            LifeAspiration = JsonCodec.GetString(d, "aspiration", "Build a meaningful life in Navjeevan City");
            ChosenStream = (AcademicStream)JsonCodec.GetInt(d, "stream", 0);
            LegacyPoints = JsonCodec.GetInt(d, "legacy", 0);
        }
    }
}
