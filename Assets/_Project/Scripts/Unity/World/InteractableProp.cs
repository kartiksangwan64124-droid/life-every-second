using UnityEngine;
using LifeEverySecond.Unity.Core;
using LifeEverySecond.Unity.Player;
using LifeEverySecond.Unity.UI;

namespace LifeEverySecond.Unity.World
{
    public enum PropActionKind
    {
        BedSleep = 0,
        KitchenMeal = 1,
        WashroomHygiene = 2,
        ParkBenchRelax = 3,
        SchoolStudyDesk = 4,
        ChairSit = 5,
        RestaurantMeal = 6,
        GymWorkout = 7,
        BankAtm = 8
    }

    public class InteractableProp : MonoBehaviour, IInteractable
    {
        public string promptText = "Use Object";
        public PropActionKind actionKind;

        public string GetInteractionPrompt()
        {
            return promptText;
        }

        public void Interact(GameManager gm, UIManager ui)
        {
            if (gm == null || gm.Simulation == null) return;
            string toast = string.Empty;

            switch (actionKind)
            {
                case PropActionKind.BedSleep:
                    toast = gm.Simulation.SleepForHours(8);
                    break;
                case PropActionKind.KitchenMeal:
                    gm.Simulation.Needs.ApplyDeltas(hunger: 45f, thirst: 40f, energy: 8f, mental: 5f);
                    gm.Simulation.AdvanceSimMinutes(25);
                    gm.Simulation.AddJournal("Ate a home-cooked meal in the kitchen.");
                    toast = "Ate a fresh home-cooked meal!";
                    break;
                case PropActionKind.WashroomHygiene:
                    toast = gm.Simulation.WashUpAtHome();
                    break;
                case PropActionKind.ParkBenchRelax:
                    gm.Simulation.Needs.ApplyDeltas(energy: 14f, mental: 14f);
                    gm.Simulation.AdvanceSimMinutes(30);
                    toast = "Relaxed under the Gulmohar trees.";
                    break;
                case PropActionKind.SchoolStudyDesk:
                    toast = gm.Simulation.Education.AttendClass(gm.Simulation.Stats.Intelligence);
                    gm.Simulation.AdvanceSimMinutes(45);
                    break;
                case PropActionKind.ChairSit:
                    gm.Simulation.Needs.ApplyDeltas(energy: 10f, stress: -6f);
                    gm.Simulation.AdvanceSimMinutes(15);
                    toast = "Sat down and rested briefly.";
                    break;
                case PropActionKind.RestaurantMeal:
                    float mealCost = gm.Simulation.Economy.AdjustForInflation(90f);
                    if (gm.Simulation.Economy.SpendMoney(mealCost, "Annapurna Dhaba meal"))
                    {
                        gm.Simulation.Needs.ApplyDeltas(hunger: 58f, thirst: 48f, mental: 10f, stress: -8f);
                        gm.Simulation.AdvanceSimMinutes(30);
                        toast = string.Format("Enjoyed hot dal-chawal & chai (Rs. {0:0})!", mealCost);
                    }
                    else
                    {
                        toast = string.Format("Need Rs. {0:0} for a meal at Annapurna Dhaba!", mealCost);
                    }
                    break;
                case PropActionKind.GymWorkout:
                    gm.Simulation.Needs.ApplyDeltas(fitness: 14f, energy: -12f, hygiene: -8f, stress: -10f);
                    gm.Simulation.AdvanceSimMinutes(45);
                    gm.Simulation.ReportTaskAction(LifeEverySecond.Simulation.Tasks.TaskActionKind.ExerciseFitness, 1);
                    toast = "Completed workout at Navjeevan Fitness & Gym (+Fitness)!";
                    break;
                case PropActionKind.BankAtm:
                    if (ui != null) ui.OpenSmartphonePanel("Finance");
                    toast = "Opened Bharat State Bank & Finance.";
                    break;
            }

            if (!string.IsNullOrEmpty(toast) && ui != null)
            {
                ui.ShowNotificationToast(toast);
            }
        }
    }
}
