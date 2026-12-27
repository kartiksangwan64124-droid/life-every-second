using UnityEngine;
using LifeEverySecond.Simulation.Tasks;
using LifeEverySecond.Unity.Core;
using LifeEverySecond.Unity.Player;
using LifeEverySecond.Unity.UI;

namespace LifeEverySecond.Unity.World
{
    /// <summary>
    /// Physical product placed on a shop shelf inside Gupta Kirana & Tiffin.
    /// Interacting deducts inflation-adjusted INR, adds the item to inventory,
    /// and advances any active BuyGroceries life task.
    /// </summary>
    public class ShopShelfItem : MonoBehaviour, IInteractable
    {
        public string itemId = "samosa_snack";
        public string displayName = "Samosa Snack";
        public float basePriceINR = 20f;

        public string GetInteractionPrompt()
        {
            var gm = GameManager.Instance;
            float price = (gm != null && gm.Simulation != null)
                ? gm.Simulation.Economy.AdjustForInflation(basePriceINR)
                : basePriceINR;
            return string.Format("Buy {0} (Rs. {1:0}) [E]", displayName, price);
        }

        public void Interact(GameManager gm, UIManager ui)
        {
            if (gm == null || gm.Simulation == null) return;
            bool bought = gm.Simulation.BuyItem(itemId);
            if (bought)
            {
                gm.Simulation.ReportTaskAction(TaskActionKind.BuyGroceries, 1);
                if (ui != null) ui.ShowNotificationToast("Bought " + displayName + " from shelf!");
            }
            else if (ui != null)
            {
                ui.ShowNotificationToast("Not enough INR for " + displayName + "!");
            }
        }
    }
}
