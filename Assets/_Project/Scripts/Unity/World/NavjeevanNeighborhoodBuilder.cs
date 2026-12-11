using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;
using LifeEverySecond.Simulation.World;
using LifeEverySecond.Unity.Config;

namespace LifeEverySecond.Unity.World
{
    public class NavjeevanNeighborhoodBuilder : MonoBehaviour
    {
        public VisualThemeCatalogSO visualCatalog;
        public DayNightCycleController dayNightController;

        private NavMeshSurface _navMeshSurface;
        private bool _built;

        public void BuildIfNeeded()
        {
            if (_built) return;
            _built = true;

            var worldRoot = new GameObject("NavjeevanCity_World");
            worldRoot.transform.SetParent(transform, false);

            Material grassMat = visualCatalog != null ? visualCatalog.grassMaterial : null;
            Material roadMat = visualCatalog != null ? visualCatalog.roadMaterial : null;
            Material footMat = visualCatalog != null ? visualCatalog.footpathMaterial : null;
            Material homeMat = visualCatalog != null ? visualCatalog.homeWallMaterial : null;
            Material schoolMat = visualCatalog != null ? visualCatalog.schoolWallMaterial : null;
            Material shopMat = visualCatalog != null ? visualCatalog.shopWallMaterial : null;
            Material hospMat = visualCatalog != null ? visualCatalog.hospitalWallMaterial : null;
            Material workMat = visualCatalog != null ? visualCatalog.workplaceWallMaterial : null;

            // Ground terrain
            var ground = CreateBox(worldRoot.transform, "Ground", new Vector3(0f, -0.25f, 0f), new Vector3(160f, 0.5f, 160f), new Color(0.24f, 0.34f, 0.22f), grassMat);
            ground.isStatic = true;

            // Main paved roads (Crossroads)
            CreateBox(worldRoot.transform, "Road_EastWest", new Vector3(0f, 0.01f, 0f), new Vector3(130f, 0.04f, 10f), new Color(0.16f, 0.17f, 0.19f), roadMat);
            CreateBox(worldRoot.transform, "Road_NorthSouth", new Vector3(0f, 0.01f, 0f), new Vector3(10f, 0.04f, 130f), new Color(0.16f, 0.17f, 0.19f), roadMat);

            // Footpaths lining roads
            CreateBox(worldRoot.transform, "Footpath_North", new Vector3(0f, 0.05f, 6.4f), new Vector3(130f, 0.1f, 2.4f), new Color(0.58f, 0.56f, 0.52f), footMat);
            CreateBox(worldRoot.transform, "Footpath_South", new Vector3(0f, 0.05f, -6.4f), new Vector3(130f, 0.1f, 2.4f), new Color(0.58f, 0.56f, 0.52f), footMat);
            CreateBox(worldRoot.transform, "Footpath_East", new Vector3(6.4f, 0.05f, 0f), new Vector3(2.4f, 0.1f, 130f), new Color(0.58f, 0.56f, 0.52f), footMat);
            CreateBox(worldRoot.transform, "Footpath_West", new Vector3(-6.4f, 0.05f, 0f), new Vector3(2.4f, 0.1f, 130f), new Color(0.58f, 0.56f, 0.52f), footMat);

            // 1. Player Home (Sharma Residence)
            BuildCompound(worldRoot.transform, "SharmaResidence", new Vector3(-28f, 0f, -24f), new Vector3(12f, 5.5f, 10f),
                new Color(0.92f, 0.85f, 0.72f), new Color(0.68f, 0.28f, 0.22f),
                NavjeevanLocationId.PlayerHome, "Sharma Residence", BuildingActionType.HomeRestAndCare,
                new Vector3(0f, 0f, 6f), homeMat);

            // Outdoor veranda props at Player Home
            CreateInteractProp(worldRoot.transform, "Home_Bed_Window", new Vector3(-24f, 0.6f, -18.5f), new Vector3(1.6f, 1.0f, 1.2f),
                new Color(0.32f, 0.48f, 0.76f), "Sleep in Your Bed (8 hrs)", PropActionKind.BedSleep);
            CreateInteractProp(worldRoot.transform, "Home_Kitchen_Counter", new Vector3(-27f, 0.6f, -18.5f), new Vector3(1.6f, 1.0f, 1.2f),
                new Color(0.82f, 0.55f, 0.24f), "Eat Home-Cooked Meal", PropActionKind.KitchenMeal);
            CreateInteractProp(worldRoot.transform, "Home_Washroom", new Vector3(-30f, 0.6f, -18.5f), new Vector3(1.4f, 1.0f, 1.2f),
                new Color(0.36f, 0.78f, 0.82f), "Freshen Up / Take Shower", PropActionKind.WashroomHygiene);

            // 2. Gulmohar Central Park
            CreateBox(worldRoot.transform, "Park_Lawn", new Vector3(0f, 0.03f, 26f), new Vector3(24f, 0.08f, 18f), new Color(0.18f, 0.52f, 0.22f), grassMat);
            BuildTree(worldRoot.transform, new Vector3(-7f, 0f, 22f), new Color(0.86f, 0.30f, 0.14f)); // Gulmohar bloom
            BuildTree(worldRoot.transform, new Vector3(7f, 0f, 24f), new Color(0.20f, 0.56f, 0.22f));
            BuildTree(worldRoot.transform, new Vector3(-5f, 0f, 31f), new Color(0.20f, 0.56f, 0.22f));
            BuildTree(worldRoot.transform, new Vector3(6f, 0f, 32f), new Color(0.86f, 0.30f, 0.14f));
            CreateInteractProp(worldRoot.transform, "Park_Bench", new Vector3(0f, 0.45f, 25f), new Vector3(2.4f, 0.6f, 0.9f),
                new Color(0.45f, 0.28f, 0.16f), "Sit on Gulmohar Park Bench", PropActionKind.ParkBenchRelax);

            var parkPortal = new GameObject("Portal_Park");
            parkPortal.transform.SetParent(worldRoot.transform, false);
            parkPortal.transform.position = new Vector3(0f, 1f, 20f);
            var pCol = parkPortal.AddComponent<BoxCollider>();
            pCol.size = new Vector3(3f, 2f, 2f);
            pCol.isTrigger = true;
            var pp = parkPortal.AddComponent<BuildingPortal>();
            pp.locationId = NavjeevanLocationId.Park;
            pp.buildingDisplayName = "Gulmohar Central Park";
            pp.actionType = BuildingActionType.ParkRelax;

            // 3. Navjeevan Public School
            BuildCompound(worldRoot.transform, "NavjeevanSchool", new Vector3(40f, 0f, 24f), new Vector3(18f, 7.5f, 14f),
                new Color(0.95f, 0.89f, 0.68f), new Color(0.22f, 0.38f, 0.64f),
                NavjeevanLocationId.School, "Navjeevan Public School", BuildingActionType.SchoolStudy,
                new Vector3(-6f, 0f, -8f), schoolMat);

            CreateInteractProp(worldRoot.transform, "School_Study_Noticeboard", new Vector3(36f, 0.7f, 16f), new Vector3(1.6f, 1.3f, 0.8f),
                new Color(0.22f, 0.42f, 0.72f), "Attend Class / Study", PropActionKind.SchoolStudyDesk);

            // 4. Gupta Kirana & Tiffin (Grocery Shop)
            BuildCompound(worldRoot.transform, "GuptaKiranaShop", new Vector3(-26f, 0f, 18f), new Vector3(10f, 4.5f, 8f),
                new Color(0.88f, 0.76f, 0.56f), new Color(0.84f, 0.44f, 0.16f),
                NavjeevanLocationId.GroceryShop, "Gupta Kirana & Tiffin", BuildingActionType.ShopKirana,
                new Vector3(4f, 0f, -5f), shopMat);

            // 5. Navjeevan General Hospital
            BuildCompound(worldRoot.transform, "NavjeevanHospital", new Vector3(42f, 0f, -24f), new Vector3(16f, 8.5f, 12f),
                new Color(0.94f, 0.96f, 0.98f), new Color(0.82f, 0.18f, 0.22f),
                NavjeevanLocationId.Hospital, "Navjeevan General Hospital", BuildingActionType.HospitalCare,
                new Vector3(-6f, 0f, 7f), hospMat);

            // 6. Workplace (Navjeevan Tech & Civic Hub)
            BuildCompound(worldRoot.transform, "NavjeevanWorkplace", new Vector3(10f, 0f, -38f), new Vector3(16f, 11f, 12f),
                new Color(0.32f, 0.42f, 0.54f), new Color(0.14f, 0.20f, 0.30f),
                NavjeevanLocationId.Workplace, "Navjeevan Tech & Civic Hub", BuildingActionType.WorkplaceCareer,
                new Vector3(0f, 0f, 7f), workMat);

            // 7. NPC Residential Complexes (Ashoka Apartments & Surya Villas)
            BuildCompound(worldRoot.transform, "AshokaApartments", new Vector3(-4f, 0f, 48f), new Vector3(14f, 12f, 10f),
                new Color(0.82f, 0.74f, 0.66f), new Color(0.38f, 0.32f, 0.28f),
                NavjeevanLocationId.ResidentialNorth, "Ashoka Apartments", BuildingActionType.VisitResidential,
                new Vector3(0f, 0f, -6f), null);

            BuildCompound(worldRoot.transform, "SuryaVillas", new Vector3(-38f, 0f, 36f), new Vector3(12f, 6f, 10f),
                new Color(0.86f, 0.78f, 0.72f), new Color(0.55f, 0.30f, 0.24f),
                NavjeevanLocationId.ResidentialSouth, "Surya Villas", BuildingActionType.VisitResidential,
                new Vector3(5f, 0f, -4f), null);

            // Streetlamps along Main Road
            var lampCoords = new Vector3[]
            {
                new Vector3(-26f, 0f, 6f),
                new Vector3(-12f, 0f, -6f),
                new Vector3(12f, 0f, 6f),
                new Vector3(28f, 0f, -6f),
                new Vector3(-6f, 0f, 20f),
                new Vector3(6f, 0f, -20f)
            };
            var lamps = new List<Light>();
            for (int i = 0; i < lampCoords.Length; i++)
            {
                lamps.Add(BuildStreetLamp(worldRoot.transform, lampCoords[i]));
            }
            if (dayNightController != null)
            {
                dayNightController.streetLamps = lamps;
            }

            // Bake runtime NavMesh for all NPC NavMeshAgents
            _navMeshSurface = worldRoot.AddComponent<NavMeshSurface>();
            _navMeshSurface.collectObjects = CollectObjects.Children;
            _navMeshSurface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            _navMeshSurface.BuildNavMesh();
        }

        private static GameObject CreateBox(Transform parent, string name, Vector3 pos, Vector3 scale, Color color, Material overrideMat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;

            var r = go.GetComponent<Renderer>();
            if (r != null)
            {
                if (overrideMat != null)
                {
                    r.material = overrideMat;
                }
                else
                {
                    var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                    if (shader != null)
                    {
                        r.material = new Material(shader);
                        r.material.color = color;
                    }
                }
            }
            return go;
        }

        private static void BuildCompound(
            Transform parent,
            string name,
            Vector3 center,
            Vector3 size,
            Color wallColor,
            Color roofColor,
            NavjeevanLocationId locId,
            string displayName,
            BuildingActionType actionType,
            Vector3 portalOffset,
            Material wallMat)
        {
            var holder = new GameObject(name);
            holder.transform.SetParent(parent, false);
            holder.transform.localPosition = center;

            CreateBox(holder.transform, "Structure", new Vector3(0f, size.y * 0.5f, 0f), size, wallColor, wallMat);
            CreateBox(holder.transform, "Roof", new Vector3(0f, size.y + 0.25f, 0f), new Vector3(size.x + 0.6f, 0.5f, size.z + 0.6f), roofColor, null);

            // Entrance Sign / Portal
            var portal = new GameObject("EntrancePortal");
            portal.transform.SetParent(holder.transform, false);
            portal.transform.localPosition = portalOffset + new Vector3(0f, 1.1f, 0f);
            var col = portal.AddComponent<BoxCollider>();
            col.size = new Vector3(2.8f, 2.2f, 2.0f);
            col.isTrigger = true;

            var bp = portal.AddComponent<BuildingPortal>();
            bp.locationId = locId;
            bp.buildingDisplayName = displayName;
            bp.actionType = actionType;

            var doorFrame = CreateBox(holder.transform, "DoorFrame", portalOffset + new Vector3(0f, 1.1f, 0f), new Vector3(1.8f, 2.2f, 0.25f), new Color(0.28f, 0.16f, 0.10f), null);
            var dfCol = doorFrame.GetComponent<Collider>();
            if (dfCol != null) Destroy(dfCol);
        }

        private static void CreateInteractProp(Transform parent, string name, Vector3 pos, Vector3 scale, Color color, string prompt, PropActionKind kind)
        {
            var box = CreateBox(parent, name, pos, scale, color, null);
            var prop = box.AddComponent<InteractableProp>();
            prop.promptText = prompt;
            prop.actionKind = kind;
        }

        private static void BuildTree(Transform parent, Vector3 pos, Color canopyColor)
        {
            var tree = new GameObject("Tree");
            tree.transform.SetParent(parent, false);
            tree.transform.localPosition = pos;
            CreateBox(tree.transform, "Trunk", new Vector3(0f, 1.4f, 0f), new Vector3(0.45f, 2.8f, 0.45f), new Color(0.36f, 0.22f, 0.12f), null);

            var canopy = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            canopy.name = "Canopy";
            canopy.transform.SetParent(tree.transform, false);
            canopy.transform.localPosition = new Vector3(0f, 3.6f, 0f);
            canopy.transform.localScale = new Vector3(3.4f, 2.6f, 3.4f);
            var r = canopy.GetComponent<Renderer>();
            if (r != null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                if (shader != null)
                {
                    r.material = new Material(shader);
                    r.material.color = canopyColor;
                }
            }
        }

        private static Light BuildStreetLamp(Transform parent, Vector3 pos)
        {
            var lamp = new GameObject("StreetLamp");
            lamp.transform.SetParent(parent, false);
            lamp.transform.localPosition = pos;
            CreateBox(lamp.transform, "Pole", new Vector3(0f, 2.2f, 0f), new Vector3(0.16f, 4.4f, 0.16f), new Color(0.22f, 0.24f, 0.28f), null);

            var bulb = new GameObject("BulbLight");
            bulb.transform.SetParent(lamp.transform, false);
            bulb.transform.localPosition = new Vector3(0f, 4.3f, 0f);
            var light = bulb.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = 16f;
            light.intensity = 2.6f;
            light.color = new Color(1.0f, 0.86f, 0.58f);
            light.enabled = false;
            return light;
        }
    }
}
