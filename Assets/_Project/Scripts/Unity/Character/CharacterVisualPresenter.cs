using UnityEngine;
using LifeEverySecond.Unity.World;

namespace LifeEverySecond.Unity.Character
{
    public enum CharacterAnimState
    {
        Idle = 0,
        Walk = 1,
        Run = 2,
        Sprint = 3,
        Jump = 4,
        Sit = 5,
        Eat = 6,
        Sleep = 7,
        Talk = 8,
        Work = 9,
        Interact = 10
    }

    /// <summary>
    /// Scalable procedural humanoid presenter supporting Baby, Child, Teen, Adult, and Elderly
    /// proportions, hair/clothing palettes, and smooth procedural locomotion/action animations.
    /// Ready to be swapped for skinned Animator prefabs via VisualThemeCatalogSO.
    /// </summary>
    public class CharacterVisualPresenter : MonoBehaviour
    {
        private Transform _rigRoot;
        private Transform _torso;
        private Transform _head;
        private Transform _hair;
        private Transform _leftArm;
        private Transform _rightArm;
        private Transform _leftLeg;
        private Transform _rightLeg;
        private Transform _backpack;
        private Transform _walkingCane;

        private bool _built;
        private int _lastAgeYears = -1;
        private Color _outfitColor = new Color(0.18f, 0.45f, 0.82f);
        private Color _skinColor = new Color(0.84f, 0.66f, 0.52f);
        private Color _pantsColor = new Color(0.16f, 0.19f, 0.26f);
        private bool _hasBackpack;
        private float _animTime;
        private CharacterAnimState _animState = CharacterAnimState.Idle;

        public CharacterAnimState CurrentState
        {
            get { return _animState; }
            set { _animState = value; }
        }

        public void Configure(Color outfitColor, Color skinColor, Color pantsColor, bool hasBackpack, int initialAgeYears)
        {
            _outfitColor = outfitColor;
            _skinColor = skinColor;
            _pantsColor = pantsColor;
            _hasBackpack = hasBackpack;
            EnsureBuilt();
            ApplyAgeStageVisuals(initialAgeYears, true);
        }

        public void EnsureBuilt()
        {
            if (_built) return;
            _built = true;

            _rigRoot = new GameObject("VisualRig").transform;
            _rigRoot.SetParent(transform, false);

            // Torso
            var torsoObj = CreatePart("Torso", PrimitiveType.Capsule, _rigRoot, new Vector3(0f, 0.96f, 0f), new Vector3(0.46f, 0.38f, 0.32f), _outfitColor, 0.22f);
            _torso = torsoObj.transform;

            // Head
            var headObj = CreatePart("Head", PrimitiveType.Sphere, _rigRoot, new Vector3(0f, 1.50f, 0f), new Vector3(0.32f, 0.34f, 0.32f), _skinColor, 0.18f);
            _head = headObj.transform;

            // Hair cap
            var hairObj = CreatePart("Hair", PrimitiveType.Sphere, _head, new Vector3(0f, 0.22f, -0.05f), new Vector3(1.04f, 0.68f, 1.04f), new Color(0.10f, 0.08f, 0.07f), 0.3f);
            _hair = hairObj.transform;

            // Facial details (eyes, brows, nose, subtle smile) for readable facing direction
            CreatePart("EyeL", PrimitiveType.Sphere, _head, new Vector3(-0.20f, 0.04f, 0.42f), new Vector3(0.11f, 0.11f, 0.11f), new Color(0.08f, 0.08f, 0.10f), 0.6f);
            CreatePart("EyeR", PrimitiveType.Sphere, _head, new Vector3(0.20f, 0.04f, 0.42f), new Vector3(0.11f, 0.11f, 0.11f), new Color(0.08f, 0.08f, 0.10f), 0.6f);
            CreatePart("BrowL", PrimitiveType.Cube, _head, new Vector3(-0.20f, 0.15f, 0.43f), new Vector3(0.16f, 0.04f, 0.05f), new Color(0.12f, 0.09f, 0.08f), 0.2f);
            CreatePart("BrowR", PrimitiveType.Cube, _head, new Vector3(0.20f, 0.15f, 0.43f), new Vector3(0.16f, 0.04f, 0.05f), new Color(0.12f, 0.09f, 0.08f), 0.2f);
            CreatePart("Nose", PrimitiveType.Sphere, _head, new Vector3(0f, -0.04f, 0.46f), new Vector3(0.09f, 0.10f, 0.10f), _skinColor * 0.94f, 0.16f);
            CreatePart("Mouth", PrimitiveType.Cube, _head, new Vector3(0f, -0.17f, 0.43f), new Vector3(0.22f, 0.04f, 0.04f), new Color(0.62f, 0.30f, 0.28f), 0.22f);

            // Arms (pivots at shoulders)
            _leftArm = new GameObject("LeftArmPivot").transform;
            _leftArm.SetParent(_rigRoot, false);
            _leftArm.localPosition = new Vector3(-0.29f, 1.18f, 0f);
            CreatePart("LeftArmMesh", PrimitiveType.Capsule, _leftArm, new Vector3(0f, -0.24f, 0f), new Vector3(0.14f, 0.24f, 0.14f), _outfitColor, 0.2f);

            _rightArm = new GameObject("RightArmPivot").transform;
            _rightArm.SetParent(_rigRoot, false);
            _rightArm.localPosition = new Vector3(0.29f, 1.18f, 0f);
            CreatePart("RightArmMesh", PrimitiveType.Capsule, _rightArm, new Vector3(0f, -0.24f, 0f), new Vector3(0.14f, 0.24f, 0.14f), _outfitColor, 0.2f);

            // Legs (pivots at hips)
            _leftLeg = new GameObject("LeftLegPivot").transform;
            _leftLeg.SetParent(_rigRoot, false);
            _leftLeg.localPosition = new Vector3(-0.12f, 0.62f, 0f);
            CreatePart("LeftLegMesh", PrimitiveType.Capsule, _leftLeg, new Vector3(0f, -0.31f, 0f), new Vector3(0.16f, 0.30f, 0.16f), _pantsColor, 0.18f);

            _rightLeg = new GameObject("RightLegPivot").transform;
            _rightLeg.SetParent(_rigRoot, false);
            _rightLeg.localPosition = new Vector3(0.12f, 0.62f, 0f);
            CreatePart("RightLegMesh", PrimitiveType.Capsule, _rightLeg, new Vector3(0f, -0.31f, 0f), new Vector3(0.16f, 0.30f, 0.16f), _pantsColor, 0.18f);

            // Optional Backpack
            if (_hasBackpack)
            {
                var bpObj = CreatePart("Backpack", PrimitiveType.Cube, _rigRoot, new Vector3(0f, 0.98f, -0.22f), new Vector3(0.32f, 0.38f, 0.16f), new Color(0.84f, 0.34f, 0.16f), 0.2f);
                _backpack = bpObj.transform;
            }

            // Optional Elderly Walking Cane (toggled on at age 68+)
            var caneObj = CreatePart("WalkingCane", PrimitiveType.Cylinder, _rightArm, new Vector3(0.08f, -0.52f, 0.12f), new Vector3(0.045f, 0.45f, 0.045f), new Color(0.34f, 0.20f, 0.10f), 0.35f);
            _walkingCane = caneObj.transform;
            _walkingCane.gameObject.SetActive(false);
        }

        public void ApplyAgeStageVisuals(int ageYears, bool force = false)
        {
            if (!_built) EnsureBuilt();
            if (!force && ageYears == _lastAgeYears) return;
            _lastAgeYears = ageYears;

            float heightScale;
            float widthScale;
            if (ageYears <= 2) { heightScale = 0.48f; widthScale = 0.62f; }
            else if (ageYears <= 5) { heightScale = 0.64f; widthScale = 0.72f; }
            else if (ageYears <= 12) { heightScale = 0.80f; widthScale = 0.84f; }
            else if (ageYears <= 17) { heightScale = 0.93f; widthScale = 0.92f; }
            else if (ageYears <= 65) { heightScale = 1.00f; widthScale = 1.00f; }
            else { heightScale = 0.95f; widthScale = 0.98f; }

            if (_rigRoot != null)
            {
                _rigRoot.localScale = new Vector3(widthScale, heightScale, widthScale);
            }

            if (_hair != null)
            {
                Color hairColor = ageYears >= 60
                    ? new Color(0.76f, 0.77f, 0.80f)
                    : (ageYears >= 46 ? new Color(0.32f, 0.31f, 0.30f) : new Color(0.10f, 0.08f, 0.07f));
                MaterialPalette.Apply(_hair.gameObject, hairColor, 0.28f);
            }

            if (_backpack != null)
            {
                _backpack.gameObject.SetActive(ageYears >= 6 && ageYears <= 24);
            }

            if (_walkingCane != null)
            {
                _walkingCane.gameObject.SetActive(ageYears >= 68);
            }
        }

        public void TickAnimation(float deltaTime, float horizontalSpeed)
        {
            if (!_built || _rigRoot == null) return;

            if (horizontalSpeed > 5.8f) _animState = CharacterAnimState.Sprint;
            else if (horizontalSpeed > 4.0f) _animState = CharacterAnimState.Run;
            else if (horizontalSpeed > 0.2f) _animState = CharacterAnimState.Walk;
            else if (_animState == CharacterAnimState.Walk || _animState == CharacterAnimState.Run || _animState == CharacterAnimState.Sprint)
                _animState = CharacterAnimState.Idle;

            _animTime += deltaTime;

            float legSwing = 0f;
            float armSwing = 0f;
            float bob = 0f;
            float torsoTilt = 0f;

            switch (_animState)
            {
                case CharacterAnimState.Walk:
                    legSwing = Mathf.Sin(_animTime * 8f) * 28f;
                    armSwing = -legSwing * 0.85f;
                    bob = Mathf.Abs(Mathf.Sin(_animTime * 8f)) * 0.03f;
                    break;
                case CharacterAnimState.Run:
                    legSwing = Mathf.Sin(_animTime * 12f) * 42f;
                    armSwing = -legSwing * 0.95f;
                    bob = Mathf.Abs(Mathf.Sin(_animTime * 12f)) * 0.06f;
                    torsoTilt = 6f;
                    break;
                case CharacterAnimState.Sprint:
                    legSwing = Mathf.Sin(_animTime * 15f) * 52f;
                    armSwing = -legSwing;
                    bob = Mathf.Abs(Mathf.Sin(_animTime * 15f)) * 0.08f;
                    torsoTilt = 11f;
                    break;
                case CharacterAnimState.Talk:
                    armSwing = Mathf.Sin(_animTime * 5f) * 18f;
                    bob = Mathf.Sin(_animTime * 3.5f) * 0.015f;
                    break;
                case CharacterAnimState.Work:
                    armSwing = -28f + Mathf.Sin(_animTime * 6f) * 12f;
                    torsoTilt = 8f;
                    break;
                case CharacterAnimState.Sit:
                    bob = -0.28f;
                    break;
                case CharacterAnimState.Sleep:
                    torsoTilt = 88f;
                    bob = -0.60f;
                    break;
                default: // Idle breathing
                    bob = Mathf.Sin(_animTime * 2.2f) * 0.012f;
                    break;
            }

            if (_leftLeg != null) _leftLeg.localRotation = Quaternion.Euler(legSwing, 0f, 0f);
            if (_rightLeg != null) _rightLeg.localRotation = Quaternion.Euler(-legSwing, 0f, 0f);
            if (_leftArm != null) _leftArm.localRotation = Quaternion.Euler(armSwing, 0f, 0f);
            if (_rightArm != null) _rightArm.localRotation = Quaternion.Euler(-armSwing, 0f, 0f);
            if (_rigRoot != null)
            {
                _rigRoot.localPosition = new Vector3(0f, bob, 0f);
                _rigRoot.localRotation = Quaternion.Euler(torsoTilt, 0f, 0f);
            }
        }

        private static GameObject CreatePart(string name, PrimitiveType type, Transform parent, Vector3 localPos, Vector3 localScale, Color color, float smoothness)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            MaterialPalette.Apply(go, color, smoothness);
            return go;
        }
    }
}
