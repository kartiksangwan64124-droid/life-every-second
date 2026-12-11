using UnityEngine;
using LifeEverySecond.Unity.Core;
using LifeEverySecond.Unity.UI;

namespace LifeEverySecond.Unity.Player
{
    public interface IInteractable
    {
        string GetInteractionPrompt();
        void Interact(GameManager gameManager, UIManager uiManager);
    }

    public class PlayerInteractor : MonoBehaviour
    {
        public float interactRadius = 3.4f;
        public PlayerController playerController;
        public UIManager uiManager;

        private IInteractable _currentTarget;
        private readonly Collider[] _hitBuffer = new Collider[24];

        private void Start()
        {
            if (playerController != null)
            {
                playerController.OnInteractPressed += HandleInteractPressed;
            }
        }

        private void OnDestroy()
        {
            if (playerController != null)
            {
                playerController.OnInteractPressed -= HandleInteractPressed;
            }
        }

        private void Update()
        {
            if (playerController == null || !playerController.ControlsEnabled)
            {
                _currentTarget = null;
                if (uiManager != null) uiManager.SetInteractionPrompt(string.Empty);
                return;
            }

            int count = Physics.OverlapSphereNonAlloc(
                transform.position + Vector3.up * 0.8f,
                interactRadius,
                _hitBuffer,
                ~0,
                QueryTriggerInteraction.Collide);
            IInteractable best = null;
            float bestDist = float.MaxValue;

            for (int i = 0; i < count; i++)
            {
                var col = _hitBuffer[i];
                if (col == null) continue;
                var candidate = col.GetComponentInParent<IInteractable>();
                if (candidate == null) continue;

                float d = Vector3.Distance(transform.position, col.transform.position);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = candidate;
                }
            }

            _currentTarget = best;
            if (uiManager != null) uiManager.SetInteractionPrompt(_currentTarget != null ? "[E] " + _currentTarget.GetInteractionPrompt() : string.Empty);
        }

        private void HandleInteractPressed()
        {
            if (_currentTarget != null && GameManager.Instance != null)
            {
                _currentTarget.Interact(GameManager.Instance, uiManager);
            }
        }
    }
}
