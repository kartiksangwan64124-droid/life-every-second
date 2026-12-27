using System;
using System.Collections.Generic;
using LifeEverySecond.Simulation.Core;
using LifeEverySecond.Simulation.LifeCycle;
using LifeEverySecond.Simulation.World;

namespace LifeEverySecond.Simulation.Tasks
{
    public enum TaskActionKind
    {
        BabyCare = 0,
        ToddlerLearning = 1,
        AttendClass = 2,
        DoHomework = 3,
        TakeExam = 4,
        BuyGroceries = 5,
        TalkToNpc = 6,
        WorkShift = 7,
        SaveMoney = 8,
        HealthCheckup = 9,
        ExerciseFitness = 10,
        DriveVehicle = 11
    }

    public sealed class LifeTaskEntry
    {
        public string Id;
        public string Title;
        public string Description;
        public TaskActionKind ActionKind;
        public NavjeevanLocationId TargetLocation;
        public int Progress;
        public int Goal;
        public bool IsCompleted;
        public float RewardCashINR;
        public float RewardReputation;
        public string ConsequenceTag;
        public LifeStage Stage;

        public float ProgressRatio
        {
            get { return Goal <= 0 ? 1f : Math.Min(1f, (float)Progress / Goal); }
        }
    }

    /// <summary>
    /// Persistent age- and circumstance-aware life-task & objective engine.
    /// Tasks are generated per life stage and completed through actual gameplay actions,
    /// granting INR, reputation, and decision tags.
    /// </summary>
    public sealed class LifeTaskSystem
    {
        private readonly List<LifeTaskEntry> _tasks = new List<LifeTaskEntry>();
        private LifeStage _lastGeneratedStage = (LifeStage)(-1);

        public IList<LifeTaskEntry> Tasks { get { return _tasks; } }

        public int ActiveCount
        {
            get
            {
                int c = 0;
                for (int i = 0; i < _tasks.Count; i++)
                {
                    if (!_tasks[i].IsCompleted) c++;
                }
                return c;
            }
        }

        public LifeTaskEntry GetPrimaryActiveTask()
        {
            for (int i = 0; i < _tasks.Count; i++)
            {
                if (!_tasks[i].IsCompleted) return _tasks[i];
            }
            return null;
        }

        public void EnsureTasksForStage(LifeStage stage, int ageYears, bool isEmployed)
        {
            if (_lastGeneratedStage == stage && ActiveCount > 0) return;
            _lastGeneratedStage = stage;

            // Remove completed old tasks beyond 6 so log stays lean
            int keptCompleted = 0;
            for (int i = _tasks.Count - 1; i >= 0; i--)
            {
                if (_tasks[i].IsCompleted)
                {
                    keptCompleted++;
                    if (keptCompleted > 6) _tasks.RemoveAt(i);
                }
                else if (_tasks[i].Stage != stage)
                {
                    _tasks.RemoveAt(i);
                }
            }

            if (stage == LifeStage.Infancy)
            {
                AddIfMissing("task_baby_care", "First Care & Bonding", "Receive feeding, soothing, or tummy-time care at Navjeevan Hospital / Home.",
                    TaskActionKind.BabyCare, NavjeevanLocationId.Hospital, 2, 0f, 2f, "HealthyInfancy", stage);
            }
            else if (stage == LifeStage.EarlyChildhood)
            {
                AddIfMissing("task_toddler_learn", "First Words & Steps", "Practice walking, learning words, or bedtime stories.",
                    TaskActionKind.ToddlerLearning, NavjeevanLocationId.PlayerHome, 2, 0f, 3f, "CuriousChild", stage);
            }
            else if (stage == LifeStage.SchoolAge || stage == LifeStage.TeenageYears)
            {
                AddIfMissing("task_school_class", "Attend School Classes", "Attend Navjeevan Public School classes to build core skills.",
                    TaskActionKind.AttendClass, NavjeevanLocationId.School, 2, 100f, 4f, "DiligentStudent", stage);
                AddIfMissing("task_school_hw", "Complete Homework", "Finish study assignments to improve academic scores.",
                    TaskActionKind.DoHomework, NavjeevanLocationId.School, 2, 75f, 3f, "HardWorker", stage);
                AddIfMissing("task_friend_social", "Connect with Neighbours", "Talk to 2 citizens in Navjeevan City.",
                    TaskActionKind.TalkToNpc, NavjeevanLocationId.Park, 2, 0f, 5f, "FriendlyNeighbour", stage);
            }
            else if (stage == LifeStage.YoungAdulthood || stage == LifeStage.AdultLife || stage == LifeStage.MiddleAge)
            {
                AddIfMissing("task_work_shifts", isEmployed ? "Complete Work Shifts" : "Start Earning a Living",
                    "Complete work shifts at Navjeevan Tech & Civic Hub to earn INR.",
                    TaskActionKind.WorkShift, NavjeevanLocationId.Workplace, 2, 600f, 6f, "CareerBuilder", stage);
                AddIfMissing("task_groceries", "Buy Household Groceries", "Purchase groceries at Gupta Kirana & Tiffin.",
                    TaskActionKind.BuyGroceries, NavjeevanLocationId.GroceryShop, 1, 0f, 2f, "ResponsibleProvider", stage);
                AddIfMissing("task_fitness", "Stay Active & Fit", "Exercise or jog in Gulmohar Central Park.",
                    TaskActionKind.ExerciseFitness, NavjeevanLocationId.Park, 1, 0f, 4f, "FitnessMinded", stage);
            }
            else if (stage == LifeStage.OldAge)
            {
                AddIfMissing("task_health_check", "Senior Health Checkup", "Visit Navjeevan General Hospital for a preventive checkup.",
                    TaskActionKind.HealthCheckup, NavjeevanLocationId.Hospital, 1, 0f, 5f, "WiseElder", stage);
                AddIfMissing("task_elder_social", "Share Wisdom with Family", "Talk to friends or family in Navjeevan City.",
                    TaskActionKind.TalkToNpc, NavjeevanLocationId.PlayerHome, 2, 0f, 6f, "BelovedElder", stage);
            }
        }

        private void AddIfMissing(string id, string title, string desc, TaskActionKind kind, NavjeevanLocationId loc,
            int goal, float rewardCash, float rewardRep, string tag, LifeStage stage)
        {
            for (int i = 0; i < _tasks.Count; i++)
            {
                if (_tasks[i].Id == id) return;
            }
            _tasks.Add(new LifeTaskEntry
            {
                Id = id,
                Title = title,
                Description = desc,
                ActionKind = kind,
                TargetLocation = loc,
                Progress = 0,
                Goal = Math.Max(1, goal),
                IsCompleted = false,
                RewardCashINR = rewardCash,
                RewardReputation = rewardRep,
                ConsequenceTag = tag,
                Stage = stage
            });
        }

        /// <summary>
        /// Reports a real gameplay action and returns any tasks completed by this action.
        /// </summary>
        public List<LifeTaskEntry> ReportAction(TaskActionKind kind, int amount = 1)
        {
            var completedNow = new List<LifeTaskEntry>();
            if (amount <= 0) return completedNow;

            for (int i = 0; i < _tasks.Count; i++)
            {
                LifeTaskEntry t = _tasks[i];
                if (t.IsCompleted || t.ActionKind != kind) continue;
                t.Progress = Math.Min(t.Goal, t.Progress + amount);
                if (t.Progress >= t.Goal)
                {
                    t.IsCompleted = true;
                    completedNow.Add(t);
                }
            }
            return completedNow;
        }

        public List<object> ToList()
        {
            var list = new List<object>();
            for (int i = 0; i < _tasks.Count; i++)
            {
                var t = _tasks[i];
                list.Add(new Dictionary<string, object>
                {
                    { "id", t.Id },
                    { "title", t.Title },
                    { "desc", t.Description },
                    { "kind", (int)t.ActionKind },
                    { "loc", (int)t.TargetLocation },
                    { "prog", t.Progress },
                    { "goal", t.Goal },
                    { "done", t.IsCompleted },
                    { "cash", t.RewardCashINR },
                    { "rep", t.RewardReputation },
                    { "tag", t.ConsequenceTag ?? string.Empty },
                    { "stage", (int)t.Stage }
                });
            }
            return list;
        }

        public void LoadFromList(List<object> list)
        {
            _tasks.Clear();
            if (list == null) return;
            for (int i = 0; i < list.Count; i++)
            {
                var d = list[i] as Dictionary<string, object>;
                if (d == null) continue;
                _tasks.Add(new LifeTaskEntry
                {
                    Id = JsonCodec.GetString(d, "id", ""),
                    Title = JsonCodec.GetString(d, "title", "Task"),
                    Description = JsonCodec.GetString(d, "desc", ""),
                    ActionKind = (TaskActionKind)JsonCodec.GetInt(d, "kind", 0),
                    TargetLocation = (NavjeevanLocationId)JsonCodec.GetInt(d, "loc", 0),
                    Progress = JsonCodec.GetInt(d, "prog", 0),
                    Goal = Math.Max(1, JsonCodec.GetInt(d, "goal", 1)),
                    IsCompleted = JsonCodec.GetBool(d, "done", false),
                    RewardCashINR = JsonCodec.GetFloat(d, "cash", 0f),
                    RewardReputation = JsonCodec.GetFloat(d, "rep", 0f),
                    ConsequenceTag = JsonCodec.GetString(d, "tag", ""),
                    Stage = (LifeStage)JsonCodec.GetInt(d, "stage", 0)
                });
            }
        }
    }
}
