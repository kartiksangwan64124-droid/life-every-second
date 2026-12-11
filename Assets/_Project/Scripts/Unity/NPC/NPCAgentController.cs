using UnityEngine;
using UnityEngine.AI;
using LifeEverySecond.Simulation.NPC;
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
        private TextMesh _namePlate;
        private NPCProfile _cachedProfile;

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

            EnsureVisual(profile);
        }

        private void EnsureVisual(NPCProfile profile)
        {
            if (transform.childCount > 0) return;

            float heightScale = profile.AgeYears < 10 ? 0.78f : (profile.AgeYears < 14 ? 0.88f : 1.0f);
            Color outfitColor = profile.IsFamily
                ? new Color(0.86f, 0.45f, 0.20f)
                : (profile.RoleLabel.Contains("Doctor") ? Color.white
                : (profile.RoleLabel.Contains("Teacher") ? new Color(0.55f, 0.25f, 0.65f)
                : (profile.AgeYears <= 12 ? new Color(0.20f, 0.65f, 0.45f) : new Color(0.32f, 0.45f, 0.68f))));

            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Body";
            body.transform.SetParent(transform, false);
            body.transform.localPosition = new Vector3(0f, 0.85f * heightScale, 0f);
            body.transform.localScale = new Vector3(0.52f * heightScale, 0.65f * heightScale, 0.52f * heightScale);
            SetColor(body, outfitColor);

            var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            head.name = "Head";
            Destroy(head.GetComponent<Collider>());
            head.transform.SetParent(transform, false);
            head.transform.localPosition = new Vector3(0f, 1.52f * heightScale, 0f);
            head.transform.localScale = new Vector3(0.34f * heightScale, 0.34f * heightScale, 0.34f * heightScale);
            SetColor(head, new Color(0.80f, 0.62f, 0.48f));

            var labelObj = new GameObject("NamePlate");
            labelObj.transform.SetParent(transform, false);
            labelObj.transform.localPosition = new Vector3(0f, 2.05f * heightScale, 0f);
            _namePlate = labelObj.AddComponent<TextMesh>();
            _namePlate.text = profile.FullName;
            _namePlate.characterSize = 0.08f;
            _namePlate.fontSize = 26;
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

            // Face camera for floating nameplate
            if (_namePlate != null && Camera.main != null)
            {
                _namePlate.transform.rotation = Quaternion.LookRotation(_namePlate.transform.position - Camera.main.transform.position);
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
                // Tiered optimization: disable NavMesh pathing for mid/distant NPCs
                if (_agent.enabled) _agent.enabled = false;
                transform.position = Vector3.Lerp(transform.position, simTarget, 4f * Time.deltaTime);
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
            if (_cachedProfile != null && ui != null)
            {
                ui.OpenDialogue(_cachedProfile.Id);
            }
        }

        private static void SetColor(GameObject go, Color c)
        {
            var r = go.GetComponent<Renderer>();
            if (r != null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                if (shader != null)
                {
                    r.material = new Material(shader);
                    r.material.color = c;
                }
            }
        }
    }
}
