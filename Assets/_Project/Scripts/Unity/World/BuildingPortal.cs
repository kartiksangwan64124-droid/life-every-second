using UnityEngine;
using LifeEverySecond.Simulation.World;
using LifeEverySecond.Unity.Core;
using LifeEverySecond.Unity.Player;
using LifeEverySecond.Unity.UI;

namespace LifeEverySecond.Unity.World
{
    public enum BuildingActionType
    {
        HomeRestAndCare = 0,
        ShopKirana = 1,
        SchoolStudy = 2,
        HospitalCare = 3,
        WorkplaceCareer = 4,
        ParkRelax = 5,
        VisitResidential = 6
    }

    public class BuildingPortal : MonoBehaviour, IInteractable
    {
        public NavjeevanLocationId locationId;
        public string buildingDisplayName;
        public BuildingActionType actionType;
        public Vector3 teleportTargetOffset = new Vector3(0f, 0f, -3f);

        public string GetInteractionPrompt()
        {
            switch (actionType)
            {
                case BuildingActionType.HomeRestAndCare:
                    return "Sharma Residence (Sleep / Wash / Eat)";
                case BuildingActionType.ShopKirana:
                    return "Gupta Kirana Shop (Buy Food, Water & Items)";
                case BuildingActionType.SchoolStudy:
                    return "Navjeevan Public School (Study / Exam)";
                case BuildingActionType.HospitalCare:
                    return "Navjeevan General Hospital (Checkup)";
                case BuildingActionType.WorkplaceCareer:
                    return "Navjeevan Tech Hub (Career & Work)";
                case BuildingActionType.ParkRelax:
                    return "Gulmohar Park Bench (Relax & Recharge)";
                default:
                    return buildingDisplayName;
            }
        }

        public void Interact(GameManager gm, UIManager ui)
        {
            if (gm == null || gm.Simulation == null || ui == null) return;
            ui.OpenBuildingContextMenu(this);
        }
    }
}
