using UnityEngine;
using UnityEngine.AI;
using LifeEverySecond.Simulation.NPC;
using LifeEverySecond.Unity.Character;
using LifeEverySecond.Unity.Core;
using LifeEverySecond.Unity.Player;
using LifeEverySecond.Unity.UI;

namespace LifeEverySecond.Unity.NPC
{
    [RequireComponent(typeof(NavMeshAgent))]
    public class NPCAgentController : MonoBehaviour, IInteractable
    {
        public string npcId;

        private NavMeshAgent _agent;
        private CharacterVisualPresenter _presenter;
        private TextMesh _namePlate;
        private Transform _cachedCamTransform;
        private NPCProfile _cachedProfile;
        private Vector3 _lastPos;
        private float _greetingCheckTimer = 1.2f;
        private float _greetingCooldown = 0f;

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            _agent.speed = 2.9f;
            _agent.stoppingDistance = 1.6f;
            _agent.radius = 0.35f;
            _agent.height = 1.6f;
        }

        public void Initialize(NPCProfile profile)
        {
            _cachedProfile = profile;
            npcId = profile.Id;
            gameObject.name = "NPC_" + profile.FullName.Replace(" ", "");
            transform.position = new Vector3(profile.Position.X, 0f, profile.Position.Z);
            _lastPos = transform.position;

            EnsureVisual(profile);
        }

        private void EnsureVisual(NPCProfile profile)
        {
            if (_presenter != null) return;

            Color outfitColor = profile.IsFamily
                ? new Color(0.86f, 0.45f, 0.20f)
                : (profile.RoleLabel.Contains("Doctor") ? new Color(0.92f, 0.94f, 0.96f)
                : (profile.RoleLabel.Contains("Teacher") ? new Color(0.55f, 0.25f, 0.65f)
                : (profile.AgeYears <= 12 ? new Color(0.20f, 0.65f, 0.45f) : new Color(0.30f, 0.44f, 0.68f))));
            Color skinColor = new Color(0.80f, 0.62f, 0.48f);
            Color pantsColor = profile.RoleLabel.Contains("Doctor")
                ? new Color(0.20f, 0.24f, 0.32f)
                : new Color(0.18f, 0.20f, 0.26f);

            var col = GetComponent<CapsuleCollider>();
            if (col == null)
            {
                col = gameObject.AddComponent<CapsuleCollider>();
                col.height = 1.65f;
                col.radius = 0.36f;
                col.center = new Vector3(0f, 0.85f, 0f);
            }

            _presenter = gameObject.AddComponent<CharacterVisualPresenter>();
            HairStyle style = (HairStyle)(Mathf.Abs(profile.Id.GetHashCode()) % 5);
            _presenter.Configure(outfitColor, skinColor, pantsColor, profile.AgeYears >= 6 && profile.AgeYears <= 17, profile.AgeYears, style);

            var labelObj = new GameObject("NamePlate");
            labelObj.transform.SetParent(transform, false);
            labelObj.transform.localPosition = new Vector3(0f, 2.08f, 0f);
            _namePlate = labelObj.AddComponent<TextMesh>();
            _namePlate.text = profile.FullName;
            _namePlate.characterSize = 0.042f;
            _namePlate.fontSize = 22;
            _namePlate.anchor = TextAnchor.MiddleCenter;
            _namePlate.color = Color.white;
        }

        private void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Simulation == null) return;

            if (_cachedProfile == null)
                _cachedProfile = gm.Simulation.NPCs.GetById(npcId);
            if (_cachedProfile == null) return;

            // Keep visual proportions & hair synchronized as NPCs age over decades
            if (_presenter != null)
            {
                _presenter.ApplyAgeStageVisuals(_cachedProfile.AgeYears);
            }

            // Face camera for floating nameplate (cached transform to avoid per-frame tag lookup)
            if (_cachedCamTransform == null && Camera.main != null)
            {
                _cachedCamTransform = Camera.main.transform;
            }
            if (_namePlate != null && _cachedCamTransform != null)
            {
                _namePlate.transform.rotation = Quaternion.LookRotation(_namePlate.transform.position - _cachedCamTransform.position);
            }

            Vector3 simTarget = new Vector3(_cachedProfile.Position.X, 0f, _cachedProfile.Position.Z);

            if (_cachedProfile.Tier == NPCSimulationTier.Full)
            {
                if (!_agent.enabled) _agent.enabled = true;
                if (_agent.isOnNavMesh && Vector3.Distance(transform.position, simTarget) > 1.2f)
                {
                    _agent.SetDestination(simTarget);
                }
            }
            else
            {
                if (_agent.enabled) _agent.enabled = false;
                transform.position = Vector3.Lerp(transform.position, simTarget, 4f * Time.deltaTime);
            }

            float speed = (transform.position - _lastPos).magnitude / Mathf.Max(0.001f, Time.deltaTime);
            _lastPos = transform.position;
            if (_presenter != null)
            {
                if (speed < 0.15f && _cachedProfile.CurrentActivity != null)
                {
                    if (_cachedProfile.CurrentActivity.Contains("Sleeping")) _presenter.CurrentState = CharacterAnimState.Sleep;
                    else if (_cachedProfile.CurrentActivity.Contains("Working")) _presenter.CurrentState = CharacterAnimState.Work;
                    else _presenter.CurrentState = CharacterAnimState.Idle;
                }
                if (_presenter.CurrentState == CharacterAnimState.Talk)
                {
                    _presenter.CurrentExpression = FacialExpression.Talking;
                }
                else
                {
                    switch (_cachedProfile.Emotion)
                    {
                        case EmotionalState.Happy:
                        case EmotionalState.Excited:
                            _presenter.CurrentExpression = FacialExpression.Happy;
                            break;
                        case EmotionalState.Sad:
                            _presenter.CurrentExpression = FacialExpression.Sad;
                            break;
                        case EmotionalState.Angry:
                            _presenter.CurrentExpression = FacialExpression.Angry;
                            break;
                        case EmotionalState.Tired:
                        case EmotionalState.Stressed:
                            _presenter.CurrentExpression = FacialExpression.Tired;
                            break;
                        default:
                            _presenter.CurrentExpression = FacialExpression.Neutral;
                            break;
                    }
                }
                _presenter.TickAnimation(Time.deltaTime, speed);
            }

            // Proactive NPC-initiated greeting (throttled every 0.8s; 45s per-NPC cooldown)
            if (_greetingCooldown > 0f) _greetingCooldown -= Time.deltaTime;
            _greetingCheckTimer -= Time.deltaTime;
            if (_greetingCheckTimer <= 0f && _greetingCooldown <= 0f)
            {
                _greetingCheckTimer = 0.8f;
                if (gm.playerController != null && gm.playerController.ControlsEnabled
                    && (_cachedProfile.CurrentActivity == null || !_cachedProfile.CurrentActivity.Contains("Sleeping")))
                {
                    float dist = Vector3.Distance(transform.position, gm.playerController.transform.position);
                    if (dist <= 4.2f)
                    {
                        _greetingCooldown = 45f;
                        string greeting = gm.Simulation.NPCs.BuildProactiveGreeting(_cachedProfile.Id, gm.Simulation.Stats.FullName);
                        if (!string.IsNullOrEmpty(greeting) && gm.uiManager != null)
                        {
                            gm.uiManager.ShowNotificationToast(greeting);
                        }
                        if (_presenter != null) _presenter.CurrentState = CharacterAnimState.Talk;
                        Vector3 look = gm.playerController.transform.position - transform.position;
                        look.y = 0f;
                        if (look.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(look);
                    }
                }
            }
        }

        public string GetInteractionPrompt()
        {
            return _cachedProfile != null
                ? string.Format("Talk to {0} ({1})", _cachedProfile.FullName, _cachedProfile.RoleLabel)
                : "Talk to Citizen";
        }

        public void Interact(GameManager gm, UIManager ui)
        {
            if (_presenter != null) _presenter.CurrentState = CharacterAnimState.Talk;
            if (_cachedProfile != null && ui != null)
            {
                ui.OpenDialogue(_cachedProfile.Id);
            }
        }
    }
}
