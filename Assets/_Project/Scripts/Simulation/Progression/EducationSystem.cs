using System;
using System.Collections.Generic;
using LifeEverySecond.Simulation.Core;

namespace LifeEverySecond.Simulation.Progression
{
    public enum CollegeDegree
    {
        None = 0,
        BTech = 1,
        MBBS = 2,
        BCom = 3,
        BA = 4,
        BEd = 5
    }

    public sealed class EducationSystem
    {
        public string SchoolName { get; private set; }
        public int SchoolGradeLevel { get; private set; } // 1..12
        public bool IsEnrolledSchool { get; private set; }
        public float AttendanceScore { get; private set; }
        public float HomeworkScore { get; private set; }
        public float ExamAverage { get; private set; }
        public bool GraduatedHighSchool { get; private set; }

        public bool IsEnrolledCollege { get; private set; }
        public CollegeDegree ActiveDegree { get; private set; }
        public int CollegeYearsCompleted { get; private set; }
        public CollegeDegree CompletedDegree { get; private set; }

        private readonly Dictionary<string, float> _skills;

        public EducationSystem(int startingAgeYears)
        {
            SchoolName = "Navjeevan Public School";
            _skills = new Dictionary<string, float>();
            InitSkills();

            if (startingAgeYears >= 6 && startingAgeYears <= 17)
            {
                IsEnrolledSchool = true;
                SchoolGradeLevel = Math.Max(1, Math.Min(12, startingAgeYears - 5));
            }
            else if (startingAgeYears > 17)
            {
                SchoolGradeLevel = 12;
                GraduatedHighSchool = true;
            }

            AttendanceScore = 78f;
            HomeworkScore = 70f;
            ExamAverage = 72f;
        }

        private void InitSkills()
        {
            _skills["Mathematics"] = 25f;
            _skills["Science"] = 25f;
            _skills["Communication"] = 30f;
            _skills["Coding"] = 10f;
            _skills["Finance"] = 10f;
            _skills["Medicine"] = 5f;
            _skills["Leadership"] = 15f;
        }

        public float GetSkill(string skillName)
        {
            float v;
            return _skills.TryGetValue(skillName, out v) ? v : 0f;
        }

        public Dictionary<string, float> GetAllSkills()
        {
            return new Dictionary<string, float>(_skills);
        }

        public void TrainSkill(string skillName, float delta)
        {
            float cur = GetSkill(skillName);
            float next = cur + delta;
            if (next < 0f) next = 0f;
            if (next > 100f) next = 100f;
            _skills[skillName] = next;
        }

        public string AttendClass(float intelligence)
        {
            if (!IsEnrolledSchool && !IsEnrolledCollege)
                return "You are not currently enrolled in school or college.";

            AttendanceScore = Math.Min(100f, AttendanceScore + 3.5f);
            float gain = 1.8f + (intelligence / 100f) * 1.5f;
            TrainSkill("Mathematics", gain * 0.7f);
            TrainSkill("Science", gain * 0.7f);
            TrainSkill("Communication", gain * 0.5f);
            return "Attended class and took sharp notes.";
        }

        public string DoHomework(float discipline)
        {
            HomeworkScore = Math.Min(100f, HomeworkScore + 6f + discipline * 0.05f);
            TrainSkill("Mathematics", 1.2f);
            TrainSkill("Communication", 0.8f);
            return "Completed homework assignments.";
        }

        public float TakeExam(float intelligence, DeterministicRng rng)
        {
            float score = (AttendanceScore * 0.25f) + (HomeworkScore * 0.30f) + (intelligence * 0.45f) + rng.RangeFloat(-6f, 6f);
            if (score < 0f) score = 0f;
            if (score > 100f) score = 100f;
            ExamAverage = (ExamAverage * 0.6f) + (score * 0.4f);
            return score;
        }

        public bool EnrollCollege(CollegeDegree degree)
        {
            if (!GraduatedHighSchool || degree == CollegeDegree.None) return false;
            IsEnrolledCollege = true;
            ActiveDegree = degree;
            CollegeYearsCompleted = 0;
            return true;
        }

        public void EnsureEnrolledForAge(int ageYears)
        {
            if (ageYears >= 6 && ageYears <= 17 && !GraduatedHighSchool)
            {
                IsEnrolledSchool = true;
                SchoolGradeLevel = Math.Max(1, Math.Min(12, ageYears - 5));
            }
        }

        public void OnAcademicYearPassed(int newAgeYears)
        {
            if (newAgeYears >= 6 && !IsEnrolledSchool && !GraduatedHighSchool)
            {
                IsEnrolledSchool = true;
                SchoolGradeLevel = 1;
            }
            else if (IsEnrolledSchool)
            {
                if (SchoolGradeLevel < 12)
                {
                    SchoolGradeLevel++;
                }
                else
                {
                    IsEnrolledSchool = false;
                    GraduatedHighSchool = ExamAverage >= 35f;
                }
            }
            else if (IsEnrolledCollege)
            {
                CollegeYearsCompleted++;
                if (ActiveDegree == CollegeDegree.MBBS) TrainSkill("Medicine", 18f);
                if (ActiveDegree == CollegeDegree.BTech) TrainSkill("Coding", 18f);
                if (ActiveDegree == CollegeDegree.BCom) TrainSkill("Finance", 18f);
                if (ActiveDegree == CollegeDegree.BEd || ActiveDegree == CollegeDegree.BA) TrainSkill("Communication", 16f);

                int requiredYears = (ActiveDegree == CollegeDegree.MBBS || ActiveDegree == CollegeDegree.BTech) ? 4 : 3;
                if (CollegeYearsCompleted >= requiredYears)
                {
                    CompletedDegree = ActiveDegree;
                    IsEnrolledCollege = false;
                    ActiveDegree = CollegeDegree.None;
                }
            }
        }

        public Dictionary<string, object> ToDict()
        {
            var d = new Dictionary<string, object>();
            d["schoolName"] = SchoolName;
            d["grade"] = SchoolGradeLevel;
            d["enrolledSchool"] = IsEnrolledSchool;
            d["attendance"] = AttendanceScore;
            d["homework"] = HomeworkScore;
            d["examAvg"] = ExamAverage;
            d["gradHighSchool"] = GraduatedHighSchool;
            d["enrolledCollege"] = IsEnrolledCollege;
            d["activeDegree"] = (int)ActiveDegree;
            d["collegeYears"] = CollegeYearsCompleted;
            d["completedDegree"] = (int)CompletedDegree;

            var sk = new Dictionary<string, object>();
            foreach (KeyValuePair<string, float> kv in _skills) sk[kv.Key] = kv.Value;
            d["skills"] = sk;
            return d;
        }

        public void LoadFromDict(Dictionary<string, object> d)
        {
            if (d == null) return;
            SchoolName = JsonCodec.GetString(d, "schoolName", "Navjeevan Public School");
            SchoolGradeLevel = JsonCodec.GetInt(d, "grade", 5);
            IsEnrolledSchool = JsonCodec.GetBool(d, "enrolledSchool", true);
            AttendanceScore = JsonCodec.GetFloat(d, "attendance", 75f);
            HomeworkScore = JsonCodec.GetFloat(d, "homework", 70f);
            ExamAverage = JsonCodec.GetFloat(d, "examAvg", 70f);
            GraduatedHighSchool = JsonCodec.GetBool(d, "gradHighSchool", false);
            IsEnrolledCollege = JsonCodec.GetBool(d, "enrolledCollege", false);
            ActiveDegree = (CollegeDegree)JsonCodec.GetInt(d, "activeDegree", 0);
            CollegeYearsCompleted = JsonCodec.GetInt(d, "collegeYears", 0);
            CompletedDegree = (CollegeDegree)JsonCodec.GetInt(d, "completedDegree", 0);

            var sk = JsonCodec.GetDict(d, "skills");
            if (sk != null)
            {
                foreach (KeyValuePair<string, object> kv in sk)
                {
                    _skills[kv.Key] = Convert.ToSingle(kv.Value);
                }
            }
        }
    }
}
