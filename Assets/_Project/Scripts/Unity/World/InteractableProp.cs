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
        SchoolStudyDesk = 4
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
            }

            if (!string.IsNullOrEmpty(toast) && ui != null)
            {
                ui.ShowNotificationToast(toast);
            }
        }
    }
}
