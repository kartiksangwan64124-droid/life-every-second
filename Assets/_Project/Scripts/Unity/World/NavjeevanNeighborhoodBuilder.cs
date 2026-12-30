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
            var ground = CreateBox(worldRoot.transform, "Ground", new Vector3(0f, -0.25f, 0f), new Vector3(170f, 0.5f, 170f), new Color(0.24f, 0.36f, 0.22f), grassMat, 0.12f);
            ground.isStatic = true;

            // Main paved roads + dashed lane markings + crosswalks
            var roadEW = CreateBox(worldRoot.transform, "Road_EastWest", new Vector3(0f, 0.01f, 0f), new Vector3(140f, 0.04f, 10f), new Color(0.15f, 0.16f, 0.18f), roadMat, 0.18f);
            var roadNS = CreateBox(worldRoot.transform, "Road_NorthSouth", new Vector3(0f, 0.01f, 0f), new Vector3(10f, 0.04f, 140f), new Color(0.15f, 0.16f, 0.18f), roadMat, 0.18f);
            if (dayNightController != null)
            {
                dayNightController.roadRenderers.Add(roadEW.GetComponent<Renderer>());
                dayNightController.roadRenderers.Add(roadNS.GetComponent<Renderer>());
            }
            BuildRoadMarkings(worldRoot.transform);
            BuildCrosswalksAndSigns(worldRoot.transform);

            // Sidewalks / Footpaths with curbs
            CreateBox(worldRoot.transform, "Footpath_North", new Vector3(0f, 0.05f, 6.4f), new Vector3(140f, 0.10f, 2.4f), new Color(0.62f, 0.60f, 0.56f), footMat, 0.15f);
            CreateBox(worldRoot.transform, "Footpath_South", new Vector3(0f, 0.05f, -6.4f), new Vector3(140f, 0.10f, 2.4f), new Color(0.62f, 0.60f, 0.56f), footMat, 0.15f);
            CreateBox(worldRoot.transform, "Footpath_East", new Vector3(6.4f, 0.05f, 0f), new Vector3(2.4f, 0.10f, 140f), new Color(0.62f, 0.60f, 0.56f), footMat, 0.15f);
            CreateBox(worldRoot.transform, "Footpath_West", new Vector3(-6.4f, 0.05f, 0f), new Vector3(2.4f, 0.10f, 140f), new Color(0.62f, 0.60f, 0.56f), footMat, 0.15f);

            // 1. Enterable Sharma Residence (Home) with Interior Furniture
            var home = BuildEnterableCompound(worldRoot.transform, "SharmaResidence", new Vector3(-28f, 0f, -24f), new Vector3(12f, 4.6f, 10f),
                new Color(0.93f, 0.86f, 0.74f), new Color(0.70f, 0.28f, 0.20f),
                NavjeevanLocationId.PlayerHome, "Sharma Residence", BuildingActionType.HomeRestAndCare,
                homeMat, true);
            CreateInteractProp(home.transform, "Home_Bed", new Vector3(-3.6f, 0.45f, -2.5f), new Vector3(2.0f, 0.65f, 1.3f),
                new Color(0.28f, 0.46f, 0.76f), "Sleep in Your Bed (8 hrs)", PropActionKind.BedSleep);
            CreateInteractProp(home.transform, "Home_Kitchen_Counter", new Vector3(3.2f, 0.5f, -2.8f), new Vector3(2.4f, 0.9f, 1.0f),
                new Color(0.76f, 0.48f, 0.22f), "Eat Home-Cooked Meal", PropActionKind.KitchenMeal);
            CreateInteractProp(home.transform, "Home_Washroom", new Vector3(3.8f, 0.6f, 2.2f), new Vector3(1.5f, 1.1f, 1.3f),
                new Color(0.36f, 0.78f, 0.82f), "Freshen Up / Take Shower", PropActionKind.WashroomHygiene);
            CreateDecorBox(home.transform, "DiningTable", new Vector3(-0.2f, 0.4f, 0.2f), new Vector3(2.2f, 0.75f, 1.2f), new Color(0.42f, 0.26f, 0.14f));
            CreateInteractProp(home.transform, "Home_Chair", new Vector3(-0.2f, 0.28f, -0.8f), new Vector3(0.65f, 0.55f, 0.65f),
                new Color(0.48f, 0.30f, 0.18f), "Sit on Dining Chair [E]", PropActionKind.ChairSit);
            CreateDecorBox(home.transform, "Sofa", new Vector3(-3.4f, 0.35f, 1.8f), new Vector3(2.4f, 0.65f, 0.9f), new Color(0.62f, 0.22f, 0.24f));

            // 2. Gulmohar Central Park (fountain, benches, trees, walking loop)
            CreateBox(worldRoot.transform, "Park_Lawn", new Vector3(0f, 0.03f, 26f), new Vector3(26f, 0.08f, 20f), new Color(0.18f, 0.52f, 0.22f), grassMat, 0.1f);
            CreateDecorBox(worldRoot.transform, "Park_Plaza", new Vector3(0f, 0.07f, 26f), new Vector3(8f, 0.08f, 8f), new Color(0.72f, 0.68f, 0.62f));
            var pond = CreateDecorCylinder(worldRoot.transform, "Park_FountainWater", new Vector3(0f, 0.18f, 26f), new Vector3(3.8f, 0.18f, 3.8f), new Color(0.22f, 0.62f, 0.85f));
            MaterialPalette.Apply(pond, new Color(0.22f, 0.62f, 0.85f), 0.88f, 0.1f);
            BuildTree(worldRoot.transform, new Vector3(-8f, 0f, 21f), new Color(0.88f, 0.30f, 0.14f));
            BuildTree(worldRoot.transform, new Vector3(8f, 0f, 22f), new Color(0.20f, 0.56f, 0.22f));
            BuildTree(worldRoot.transform, new Vector3(-6f, 0f, 32f), new Color(0.20f, 0.56f, 0.22f));
            BuildTree(worldRoot.transform, new Vector3(7f, 0f, 32f), new Color(0.88f, 0.30f, 0.14f));
            BuildTree(worldRoot.transform, new Vector3(-18f, 0f, -12f), new Color(0.22f, 0.58f, 0.24f));
            BuildTree(worldRoot.transform, new Vector3(22f, 0f, -12f), new Color(0.22f, 0.58f, 0.24f));
            BuildTree(worldRoot.transform, new Vector3(22f, 0f, 12f), new Color(0.86f, 0.32f, 0.14f));
            CreateInteractProp(worldRoot.transform, "Park_Bench", new Vector3(0f, 0.40f, 21.5f), new Vector3(2.6f, 0.55f, 0.85f),
                new Color(0.45f, 0.28f, 0.16f), "Sit on Gulmohar Park Bench", PropActionKind.ParkBenchRelax);
            BuildPlayground(worldRoot.transform, new Vector3(-8.5f, 0f, 28.5f));

            var parkPortal = new GameObject("Portal_Park");
            parkPortal.transform.SetParent(worldRoot.transform, false);
            parkPortal.transform.position = new Vector3(0f, 1f, 18.5f);
            var pCol = parkPortal.AddComponent<BoxCollider>();
            pCol.size = new Vector3(3f, 2f, 2f);
            pCol.isTrigger = true;
            var pp = parkPortal.AddComponent<BuildingPortal>();
            pp.locationId = NavjeevanLocationId.Park;
            pp.buildingDisplayName = "Gulmohar Central Park";
            pp.actionType = BuildingActionType.ParkRelax;

            // 3. Enterable Navjeevan Public School
            var school = BuildEnterableCompound(worldRoot.transform, "NavjeevanSchool", new Vector3(40f, 0f, 24f), new Vector3(16f, 5.2f, 12f),
                new Color(0.95f, 0.89f, 0.68f), new Color(0.22f, 0.38f, 0.64f),
                NavjeevanLocationId.School, "Navjeevan Public School", BuildingActionType.SchoolStudy,
                schoolMat, false);
            CreateInteractProp(school.transform, "School_Study_Desk", new Vector3(0f, 0.5f, 2.2f), new Vector3(2.4f, 0.8f, 1.1f),
                new Color(0.22f, 0.42f, 0.72f), "Attend Class / Study", PropActionKind.SchoolStudyDesk);
            CreateDecorBox(school.transform, "Chalkboard", new Vector3(0f, 2.4f, 5.6f), new Vector3(5.2f, 1.8f, 0.18f), new Color(0.12f, 0.30f, 0.18f));
            CreateDecorBox(school.transform, "StudentDesk_L", new Vector3(-3.4f, 0.42f, -1.2f), new Vector3(1.8f, 0.75f, 0.9f), new Color(0.56f, 0.38f, 0.22f));
            CreateDecorBox(school.transform, "StudentDesk_R", new Vector3(3.4f, 0.42f, -1.2f), new Vector3(1.8f, 0.75f, 0.9f), new Color(0.56f, 0.38f, 0.22f));

            // 4. Enterable Gupta Kirana & Tiffin (Grocery Shop) with Physical Product Shelves
            var shop = BuildEnterableCompound(worldRoot.transform, "GuptaKiranaShop", new Vector3(-26f, 0f, 18f), new Vector3(10f, 4.2f, 8f),
                new Color(0.90f, 0.78f, 0.56f), new Color(0.84f, 0.44f, 0.16f),
                NavjeevanLocationId.GroceryShop, "Gupta Kirana & Tiffin", BuildingActionType.ShopKirana,
                shopMat, false);
            CreateDecorBox(shop.transform, "Shop_Counter", new Vector3(0f, 0.55f, 1.8f), new Vector3(4.8f, 1.0f, 0.9f), new Color(0.46f, 0.28f, 0.16f));
            CreateDecorBox(shop.transform, "Shop_Shelf_L", new Vector3(-3.8f, 1.1f, -0.5f), new Vector3(0.8f, 2.0f, 3.6f), new Color(0.72f, 0.58f, 0.36f));
            CreateShelfProduct(shop.transform, new Vector3(-3.35f, 1.35f, -1.6f), new Color(0.94f, 0.80f, 0.26f), "samosa_snack", "Samosa & Chai", 20f);
            CreateShelfProduct(shop.transform, new Vector3(-3.35f, 1.35f, -0.6f), new Color(0.95f, 0.96f, 0.98f), "milk_pack", "Fresh Milk Pack", 35f);
            CreateShelfProduct(shop.transform, new Vector3(-3.35f, 1.35f, 0.4f), new Color(0.86f, 0.32f, 0.46f), "mithai_box", "Mithai Sweets Box", 180f);
            CreateShelfProduct(shop.transform, new Vector3(-3.35f, 0.75f, -0.6f), new Color(0.28f, 0.52f, 0.82f), "notebook", "School Notebook", 55f);

            // 4b. Enterable Annapurna Dhaba & Chai (Restaurant)
            var dhaba = BuildEnterableCompound(worldRoot.transform, "AnnapurnaDhaba", new Vector3(-42f, 0f, 18f), new Vector3(11f, 4.4f, 9f),
                new Color(0.92f, 0.72f, 0.48f), new Color(0.76f, 0.24f, 0.16f),
                NavjeevanLocationId.GroceryShop, "Annapurna Dhaba & Chai", BuildingActionType.VisitResidential,
                shopMat, false);
            CreateDecorBox(dhaba.transform, "Dhaba_Counter", new Vector3(0f, 0.55f, 2.4f), new Vector3(5.2f, 1.0f, 0.9f), new Color(0.42f, 0.24f, 0.12f));
            CreateInteractProp(dhaba.transform, "Dhaba_Table_1", new Vector3(-2.6f, 0.42f, -0.8f), new Vector3(1.8f, 0.75f, 1.1f),
                new Color(0.68f, 0.44f, 0.22f), "Order Hot Dal-Chawal & Chai [E]", PropActionKind.RestaurantMeal);
            CreateInteractProp(dhaba.transform, "Dhaba_Seat_1", new Vector3(-2.6f, 0.28f, -1.9f), new Vector3(0.7f, 0.55f, 0.65f),
                new Color(0.45f, 0.28f, 0.16f), "Sit at Dhaba Table [E]", PropActionKind.ChairSit);

            // 5. Enterable Navjeevan General Hospital
            var hosp = BuildEnterableCompound(worldRoot.transform, "NavjeevanHospital", new Vector3(42f, 0f, -24f), new Vector3(14f, 5.4f, 10f),
                new Color(0.94f, 0.96f, 0.98f), new Color(0.82f, 0.18f, 0.22f),
                NavjeevanLocationId.Hospital, "Navjeevan General Hospital", BuildingActionType.HospitalCare,
                hospMat, true);
            CreateDecorBox(hosp.transform, "Hospital_Cross_H", new Vector3(0f, 4.6f, 5.15f), new Vector3(1.6f, 0.45f, 0.15f), new Color(0.85f, 0.14f, 0.18f));
            CreateDecorBox(hosp.transform, "Hospital_Cross_V", new Vector3(0f, 4.6f, 5.15f), new Vector3(0.45f, 1.6f, 0.15f), new Color(0.85f, 0.14f, 0.18f));
            CreateDecorBox(hosp.transform, "Clinic_Bed", new Vector3(-3.8f, 0.45f, -2.0f), new Vector3(2.2f, 0.7f, 1.2f), new Color(0.88f, 0.94f, 0.98f));
            CreateDecorBox(hosp.transform, "ReceptionDesk", new Vector3(2.5f, 0.55f, -1.6f), new Vector3(3.0f, 1.0f, 0.9f), new Color(0.28f, 0.52f, 0.68f));

            // 6. Enterable Navjeevan Tech & Civic Hub (Workplace)
            var work = BuildEnterableCompound(worldRoot.transform, "NavjeevanWorkplace", new Vector3(10f, 0f, -38f), new Vector3(16f, 7.2f, 12f),
                new Color(0.32f, 0.42f, 0.54f), new Color(0.14f, 0.20f, 0.30f),
                NavjeevanLocationId.Workplace, "Navjeevan Tech & Civic Hub", BuildingActionType.WorkplaceCareer,
                workMat, true);
            CreateDecorBox(work.transform, "Workstation_L", new Vector3(-4.0f, 0.48f, -1.5f), new Vector3(3.2f, 0.85f, 1.2f), new Color(0.20f, 0.24f, 0.30f));
            CreateDecorBox(work.transform, "Workstation_R", new Vector3(4.0f, 0.48f, -1.5f), new Vector3(3.2f, 0.85f, 1.2f), new Color(0.20f, 0.24f, 0.30f));

            // 7. Residential Complexes (Ashoka Apartments & Surya Villas)
            BuildEnterableCompound(worldRoot.transform, "AshokaApartments", new Vector3(-4f, 0f, 48f), new Vector3(14f, 9.0f, 10f),
                new Color(0.82f, 0.74f, 0.66f), new Color(0.38f, 0.32f, 0.28f),
                NavjeevanLocationId.ResidentialNorth, "Ashoka Apartments", BuildingActionType.VisitResidential,
                null, false);

            BuildEnterableCompound(worldRoot.transform, "SuryaVillas", new Vector3(-38f, 0f, 36f), new Vector3(12f, 5.2f, 10f),
                new Color(0.86f, 0.78f, 0.72f), new Color(0.55f, 0.30f, 0.24f),
                NavjeevanLocationId.ResidentialSouth, "Surya Villas", BuildingActionType.VisitResidential,
                null, false);

            // 8. Additional Named Navjeevan City Buildings & Interiors
            var bank = BuildEnterableCompound(worldRoot.transform, "BharatStateBank", new Vector3(-13f, 0f, -24f), new Vector3(11f, 4.8f, 9f),
                new Color(0.88f, 0.90f, 0.94f), new Color(0.16f, 0.34f, 0.60f),
                NavjeevanLocationId.Workplace, "Bharat State Bank", BuildingActionType.VisitResidential,
                null, true);
            CreateInteractProp(bank.transform, "Bank_ATM", new Vector3(-3.2f, 0.9f, 2.2f), new Vector3(0.9f, 1.8f, 0.6f),
                new Color(0.14f, 0.42f, 0.74f), "Use Bharat State Bank ATM [E]", PropActionKind.BankAtm);
            CreateDecorBox(bank.transform, "TellerCounter", new Vector3(1.2f, 0.55f, -1.8f), new Vector3(4.5f, 1.0f, 0.9f), new Color(0.38f, 0.26f, 0.16f));

            var pharm = BuildEnterableCompound(worldRoot.transform, "ShantiPharmacy", new Vector3(24f, 0f, -24f), new Vector3(10f, 4.2f, 8f),
                new Color(0.94f, 0.96f, 0.94f), new Color(0.18f, 0.62f, 0.42f),
                NavjeevanLocationId.Hospital, "Shanti Pharmacy & Clinic", BuildingActionType.HospitalCare,
                hospMat, true);
            CreateDecorBox(pharm.transform, "MedicineCounter", new Vector3(0f, 0.55f, -1.8f), new Vector3(4.4f, 1.0f, 0.8f), new Color(0.22f, 0.54f, 0.44f));

            var chai = BuildEnterableCompound(worldRoot.transform, "ChaiSnacksCorner", new Vector3(-13f, 0f, 18f), new Vector3(9f, 4.0f, 8f),
                new Color(0.94f, 0.84f, 0.64f), new Color(0.72f, 0.34f, 0.14f),
                NavjeevanLocationId.GroceryShop, "Chai & Snacks Corner", BuildingActionType.ShopKirana,
                shopMat, false);
            CreateInteractProp(chai.transform, "Chai_Table", new Vector3(0f, 0.42f, 0f), new Vector3(1.8f, 0.75f, 1.1f),
                new Color(0.56f, 0.36f, 0.18f), "Order Hot Chai & Snacks [E]", PropActionKind.RestaurantMeal);

            var mart = BuildEnterableCompound(worldRoot.transform, "MetroMart", new Vector3(24f, 0f, 42f), new Vector3(14f, 5.0f, 10f),
                new Color(0.86f, 0.90f, 0.95f), new Color(0.18f, 0.42f, 0.76f),
                NavjeevanLocationId.GroceryShop, "Metro Mart Supermarket", BuildingActionType.ShopKirana,
                null, false);
            CreateShelfProduct(mart.transform, new Vector3(-4.2f, 1.1f, 0f), new Color(0.94f, 0.80f, 0.26f), "samosa_snack", "Tiffin Snack Pack", 20f);
            CreateShelfProduct(mart.transform, new Vector3(4.2f, 1.1f, 0f), new Color(0.86f, 0.32f, 0.46f), "mithai_box", "Festive Mithai Box", 180f);

            var college = BuildEnterableCompound(worldRoot.transform, "NavjeevanCollege", new Vector3(42f, 0f, 46f), new Vector3(16f, 6.2f, 12f),
                new Color(0.92f, 0.86f, 0.74f), new Color(0.46f, 0.22f, 0.22f),
                NavjeevanLocationId.School, "Navjeevan College & Library", BuildingActionType.SchoolStudy,
                schoolMat, false);
            CreateInteractProp(college.transform, "College_Desk", new Vector3(0f, 0.48f, 0f), new Vector3(2.8f, 0.8f, 1.2f),
                new Color(0.32f, 0.46f, 0.68f), "Study at College Library [E]", PropActionKind.SchoolStudyDesk);

            var police = BuildEnterableCompound(worldRoot.transform, "NavjeevanPoliceStation", new Vector3(-46f, 0f, -24f), new Vector3(12f, 4.8f, 10f),
                new Color(0.84f, 0.86f, 0.90f), new Color(0.16f, 0.24f, 0.44f),
                NavjeevanLocationId.Workplace, "Navjeevan Police Station", BuildingActionType.VisitResidential,
                null, true);
            CreateDecorBox(police.transform, "DutyDesk", new Vector3(0f, 0.55f, -2.0f), new Vector3(4.6f, 1.0f, 1.0f), new Color(0.24f, 0.28f, 0.36f));

            var gym = BuildEnterableCompound(worldRoot.transform, "NavjeevanGym", new Vector3(-46f, 0f, 52f), new Vector3(12f, 4.6f, 10f),
                new Color(0.30f, 0.34f, 0.40f), new Color(0.84f, 0.34f, 0.16f),
                NavjeevanLocationId.Park, "Navjeevan Fitness & Gym", BuildingActionType.ParkRelax,
                null, false);
            CreateInteractProp(gym.transform, "Gym_Bench", new Vector3(0f, 0.45f, 0f), new Vector3(2.2f, 0.65f, 1.0f),
                new Color(0.86f, 0.28f, 0.22f), "Work Out at Gym (+Fitness) [E]", PropActionKind.GymWorkout);

            var busStand = BuildEnterableCompound(worldRoot.transform, "NavjeevanBusStand", new Vector3(18f, 0f, 14f), new Vector3(9f, 3.6f, 6f),
                new Color(0.76f, 0.78f, 0.82f), new Color(0.16f, 0.48f, 0.76f),
                NavjeevanLocationId.Park, "Navjeevan Bus Depot", BuildingActionType.ParkRelax,
                null, false);
            CreateInteractProp(busStand.transform, "Depot_Bench", new Vector3(0f, 0.35f, 0f), new Vector3(3.4f, 0.55f, 0.8f),
                new Color(0.22f, 0.42f, 0.66f), "Wait at Navjeevan Bus Depot [E]", PropActionKind.ChairSit);

            // Functional drivable Indian city vehicles (8 varied models — press [E] to enter/exit, WASD to drive)
            RealisticVehicleBuilder.BuildCar(worldRoot.transform, new Vector3(-16f, 0f, -3.2f), new Color(0.82f, 0.18f, 0.16f), 90f, "Navjeevan Hatchback", IndianCarModelType.Hatchback);
            RealisticVehicleBuilder.BuildCar(worldRoot.transform, new Vector3(18f, 0f, 3.2f), new Color(0.92f, 0.93f, 0.95f), -90f, "City White Sedan", IndianCarModelType.Sedan);
            RealisticVehicleBuilder.BuildCar(worldRoot.transform, new Vector3(-3.2f, 0f, -18f), new Color(0.16f, 0.34f, 0.62f), 0f, "Navjeevan Compact SUV", IndianCarModelType.CompactSUV);
            RealisticVehicleBuilder.BuildCar(worldRoot.transform, new Vector3(3.2f, 0f, 14f), new Color(0.92f, 0.72f, 0.12f), 180f, "Kaali-Peeli City Taxi", IndianCarModelType.Sedan);
            RealisticVehicleBuilder.BuildCar(worldRoot.transform, new Vector3(34f, 0f, -3.2f), new Color(0.68f, 0.72f, 0.76f), -90f, "Silver Executive Sedan", IndianCarModelType.Sedan);
            RealisticVehicleBuilder.BuildCar(worldRoot.transform, new Vector3(-34f, 0f, 3.2f), new Color(0.16f, 0.44f, 0.30f), 90f, "Emerald Family SUV", IndianCarModelType.CompactSUV);
            RealisticVehicleBuilder.BuildCar(worldRoot.transform, new Vector3(3.2f, 0f, -34f), new Color(0.90f, 0.42f, 0.14f), 0f, "Sunset Sport Hatch", IndianCarModelType.Hatchback);
            RealisticVehicleBuilder.BuildCar(worldRoot.transform, new Vector3(-42f, 0f, -14f), new Color(0.12f, 0.22f, 0.48f), 90f, "Navjeevan Patrol SUV", IndianCarModelType.CompactSUV);

            // Streetlamps along Main Road
            var lampCoords = new Vector3[]
            {
                new Vector3(-28f, 0f, 6.2f),
                new Vector3(-12f, 0f, -6.2f),
                new Vector3(12f, 0f, 6.2f),
                new Vector3(28f, 0f, -6.2f),
                new Vector3(-6.2f, 0f, 20f),
                new Vector3(6.2f, 0f, -20f)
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

            // Reflection Probe configured for runtime capture on procedural world
            var probeObj = new GameObject("Navjeevan_ReflectionProbe");
            probeObj.transform.SetParent(worldRoot.transform, false);
            probeObj.transform.position = new Vector3(0f, 6f, 0f);
            var probe = probeObj.AddComponent<ReflectionProbe>();
            probe.mode = UnityEngine.Rendering.ReflectionProbeMode.Realtime;
            probe.refreshMode = UnityEngine.Rendering.ReflectionProbeRefreshMode.OnAwake;
            probe.timeSlicingMode = UnityEngine.Rendering.ReflectionProbeTimeSlicingMode.AllFacesAtOnce;
            probe.size = new Vector3(140f, 40f, 140f);
            probe.resolution = 128;

            // Bake runtime NavMesh for all NPC NavMeshAgents
            _navMeshSurface = worldRoot.AddComponent<NavMeshSurface>();
            _navMeshSurface.collectObjects = CollectObjects.Children;
            _navMeshSurface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            _navMeshSurface.BuildNavMesh();
        }

        private static void BuildRoadMarkings(Transform parent)
        {
            Color white = new Color(0.92f, 0.92f, 0.90f);
            for (int x = -60; x <= 60; x += 8)
            {
                if (Mathf.Abs(x) < 7) continue;
                CreateDecorBox(parent, "DashEW_" + x, new Vector3(x, 0.035f, 0f), new Vector3(3.4f, 0.01f, 0.22f), white);
            }
            for (int z = -60; z <= 60; z += 8)
            {
                if (Mathf.Abs(z) < 7) continue;
                CreateDecorBox(parent, "DashNS_" + z, new Vector3(0f, 0.035f, z), new Vector3(0.22f, 0.01f, 3.4f), white);
            }
        }

        private static void BuildCrosswalksAndSigns(Transform parent)
        {
            Color white = new Color(0.94f, 0.94f, 0.92f);
            for (float offset = -3.4f; offset <= 3.5f; offset += 1.35f)
            {
                CreateDecorBox(parent, "ZebraN_" + offset, new Vector3(offset, 0.036f, 6.2f), new Vector3(0.65f, 0.012f, 2.2f), white);
                CreateDecorBox(parent, "ZebraS_" + offset, new Vector3(offset, 0.036f, -6.2f), new Vector3(0.65f, 0.012f, 2.2f), white);
                CreateDecorBox(parent, "ZebraE_" + offset, new Vector3(6.2f, 0.036f, offset), new Vector3(2.2f, 0.012f, 0.65f), white);
                CreateDecorBox(parent, "ZebraW_" + offset, new Vector3(-6.2f, 0.036f, offset), new Vector3(2.2f, 0.012f, 0.65f), white);
            }

            // Indian road direction / speed-limit style signs near main intersection
            BuildTrafficSign(parent, new Vector3(7.6f, 0f, 7.6f), new Color(0.14f, 0.44f, 0.78f));
            BuildTrafficSign(parent, new Vector3(-7.6f, 0f, -7.6f), new Color(0.84f, 0.22f, 0.18f));
            BuildTrafficSign(parent, new Vector3(24f, 0f, 7.6f), new Color(0.92f, 0.76f, 0.18f)); // School zone amber sign
        }

        private static void BuildTrafficSign(Transform parent, Vector3 pos, Color boardColor)
        {
            var sign = new GameObject("TrafficSign");
            sign.transform.SetParent(parent, false);
            sign.transform.localPosition = pos;
            CreateDecorBox(sign.transform, "Pole", new Vector3(0f, 1.3f, 0f), new Vector3(0.10f, 2.6f, 0.10f), new Color(0.32f, 0.34f, 0.36f));
            CreateDecorBox(sign.transform, "Board", new Vector3(0f, 2.65f, 0f), new Vector3(0.75f, 0.75f, 0.08f), boardColor);
        }

        private static void BuildPlayground(Transform parent, Vector3 pos)
        {
            var pg = new GameObject("ParkPlayground");
            pg.transform.SetParent(parent, false);
            pg.transform.localPosition = pos;

            // Simple swing frame
            Color frameColor = new Color(0.18f, 0.44f, 0.78f);
            CreateDecorBox(pg.transform, "SwingPostL", new Vector3(-1.4f, 1.2f, 0f), new Vector3(0.16f, 2.4f, 0.16f), frameColor);
            CreateDecorBox(pg.transform, "SwingPostR", new Vector3(1.4f, 1.2f, 0f), new Vector3(0.16f, 2.4f, 0.16f), frameColor);
            CreateDecorBox(pg.transform, "SwingBar", new Vector3(0f, 2.4f, 0f), new Vector3(3.1f, 0.16f, 0.16f), frameColor);
            CreateDecorBox(pg.transform, "SwingSeat1", new Vector3(-0.55f, 0.6f, 0f), new Vector3(0.5f, 0.08f, 0.35f), new Color(0.86f, 0.34f, 0.14f));
            CreateDecorBox(pg.transform, "SwingSeat2", new Vector3(0.55f, 0.6f, 0f), new Vector3(0.5f, 0.08f, 0.35f), new Color(0.86f, 0.34f, 0.14f));

            // Kids slide
            CreateDecorBox(pg.transform, "SlidePlatform", new Vector3(3.2f, 1.1f, 0f), new Vector3(1.0f, 0.15f, 1.0f), new Color(0.92f, 0.74f, 0.18f));
            CreateDecorBox(pg.transform, "SlideLeg", new Vector3(3.2f, 0.55f, 0f), new Vector3(0.8f, 1.1f, 0.2f), frameColor);
            var chute = CreateDecorBox(pg.transform, "SlideChute", new Vector3(3.2f, 0.55f, 1.1f), new Vector3(0.7f, 0.1f, 2.1f), new Color(0.86f, 0.26f, 0.22f));
            chute.transform.localRotation = Quaternion.Euler(30f, 0f, 0f);
        }

        private static GameObject BuildEnterableCompound(
            Transform parent,
            string name,
            Vector3 center,
            Vector3 size,
            Color wallColor,
            Color roofColor,
            NavjeevanLocationId locId,
            string displayName,
            BuildingActionType actionType,
            Material wallMat,
            bool doorFacesPositiveZ)
        {
            var holder = new GameObject(name);
            holder.transform.SetParent(parent, false);
            holder.transform.localPosition = center;

            float wallThick = 0.35f;
            float halfX = size.x * 0.5f;
            float halfZ = size.z * 0.5f;
            float doorWidth = 2.6f;

            // Interior floor
            CreateBox(holder.transform, "Floor", new Vector3(0f, 0.04f, 0f), new Vector3(size.x, 0.08f, size.z), new Color(0.76f, 0.72f, 0.66f), null, 0.28f);

            // Back, Left, Right walls
            float doorDir = doorFacesPositiveZ ? 1f : -1f;
            CreateBox(holder.transform, "Wall_Back", new Vector3(0f, size.y * 0.5f, -doorDir * halfZ), new Vector3(size.x, size.y, wallThick), wallColor, wallMat, 0.16f);
            CreateBox(holder.transform, "Wall_Left", new Vector3(-halfX, size.y * 0.5f, 0f), new Vector3(wallThick, size.y, size.z), wallColor, wallMat, 0.16f);
            CreateBox(holder.transform, "Wall_Right", new Vector3(halfX, size.y * 0.5f, 0f), new Vector3(wallThick, size.y, size.z), wallColor, wallMat, 0.16f);

            // Front wall split for an enterable doorway
            float sideSpan = (size.x - doorWidth) * 0.5f;
            CreateBox(holder.transform, "Wall_Front_L", new Vector3(-(doorWidth * 0.5f + sideSpan * 0.5f), size.y * 0.5f, doorDir * halfZ), new Vector3(sideSpan, size.y, wallThick), wallColor, wallMat, 0.16f);
            CreateBox(holder.transform, "Wall_Front_R", new Vector3((doorWidth * 0.5f + sideSpan * 0.5f), size.y * 0.5f, doorDir * halfZ), new Vector3(sideSpan, size.y, wallThick), wallColor, wallMat, 0.16f);
            CreateBox(holder.transform, "Wall_DoorHeader", new Vector3(0f, size.y - 0.8f, doorDir * halfZ), new Vector3(doorWidth, 1.6f, wallThick), wallColor, wallMat, 0.16f);

            // Roof
            CreateBox(holder.transform, "Roof", new Vector3(0f, size.y + 0.25f, 0f), new Vector3(size.x + 0.8f, 0.5f, size.z + 0.8f), roofColor, null, 0.22f);

            // Windows along side walls (decorative glass)
            CreateDecorBox(holder.transform, "Window_L", new Vector3(-halfX - 0.05f, 2.2f, 0f), new Vector3(0.25f, 1.4f, 2.2f), new Color(0.55f, 0.78f, 0.92f));
            CreateDecorBox(holder.transform, "Window_R", new Vector3(halfX + 0.05f, 2.2f, 0f), new Vector3(0.25f, 1.4f, 2.2f), new Color(0.55f, 0.78f, 0.92f));

            // Entrance Trigger Portal
            var portal = new GameObject("EntrancePortal");
            portal.transform.SetParent(holder.transform, false);
            portal.transform.localPosition = new Vector3(0f, 1.2f, doorDir * (halfZ + 0.6f));
            var col = portal.AddComponent<BoxCollider>();
            col.size = new Vector3(3.0f, 2.4f, 2.2f);
            col.isTrigger = true;

            var bp = portal.AddComponent<BuildingPortal>();
            bp.locationId = locId;
            bp.buildingDisplayName = displayName;
            bp.actionType = actionType;

            // Signboard awning & high-contrast street-facing signboard above entrance
            CreateDecorBox(holder.transform, "Awning", new Vector3(0f, 3.0f, doorDir * (halfZ + 0.85f)), new Vector3(3.8f, 0.18f, 1.6f), roofColor);

            float boardWidth = Mathf.Clamp(displayName.Length * 0.24f + 0.9f, 3.6f, 7.6f);
            float boardZ = doorDir * (halfZ + 0.96f);
            CreateDecorBox(holder.transform, "SignboardBack", new Vector3(0f, 3.62f, boardZ), new Vector3(boardWidth, 0.86f, 0.12f), new Color(0.08f, 0.11f, 0.16f));
            CreateDecorBox(holder.transform, "SignboardTrim", new Vector3(0f, 4.08f, boardZ), new Vector3(boardWidth + 0.12f, 0.08f, 0.14f), new Color(0.92f, 0.72f, 0.26f));

            var signObj = new GameObject("BuildingSignText");
            signObj.transform.SetParent(holder.transform, false);
            // Offset slightly outward from backing box to prevent z-fighting/clipping
            signObj.transform.localPosition = new Vector3(0f, 3.62f, boardZ + doorDir * 0.08f);
            signObj.transform.localRotation = Quaternion.Euler(0f, doorFacesPositiveZ ? 180f : 0f, 0f);
            var tm = signObj.AddComponent<TextMesh>();
            tm.text = displayName;
            tm.characterSize = 0.082f;
            tm.fontSize = 36;
            tm.fontStyle = FontStyle.Bold;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.color = new Color(0.98f, 0.96f, 0.90f);
            return holder;
        }

        private static GameObject CreateBox(Transform parent, string name, Vector3 pos, Vector3 scale, Color color, Material overrideMat = null, float smoothness = 0.22f)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            MaterialPalette.Apply(go, color, smoothness, 0f, overrideMat);
            return go;
        }

        private static GameObject CreateDecorBox(Transform parent, string name, Vector3 pos, Vector3 scale, Color color)
        {
            var go = CreateBox(parent, name, pos, scale, color, null, 0.3f);
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            return go;
        }

        private static GameObject CreateDecorCylinder(Transform parent, string name, Vector3 pos, Vector3 scale, Color color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            MaterialPalette.Apply(go, color, 0.7f);
            return go;
        }

        private static void CreateInteractProp(Transform parent, string name, Vector3 pos, Vector3 scale, Color color, string prompt, PropActionKind kind)
        {
            var box = CreateBox(parent, name, pos, scale, color, null, 0.28f);
            var prop = box.AddComponent<InteractableProp>();
            prop.promptText = prompt;
            prop.actionKind = kind;
        }

        private static void CreateShelfProduct(Transform parent, Vector3 pos, Color color, string itemId, string displayName, float basePrice)
        {
            var box = CreateBox(parent, "Product_" + itemId, pos, new Vector3(0.42f, 0.36f, 0.42f), color, null, 0.35f);
            var item = box.AddComponent<ShopShelfItem>();
            item.itemId = itemId;
            item.displayName = displayName;
            item.basePriceINR = basePrice;
        }

        private static void BuildTree(Transform parent, Vector3 pos, Color canopyColor)
        {
            var tree = new GameObject("Tree");
            tree.transform.SetParent(parent, false);
            tree.transform.localPosition = pos;
            CreateBox(tree.transform, "Trunk", new Vector3(0f, 1.5f, 0f), new Vector3(0.45f, 3.0f, 0.45f), new Color(0.36f, 0.22f, 0.12f), null, 0.1f);

            var c1 = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            c1.name = "CanopyMain";
            c1.transform.SetParent(tree.transform, false);
            c1.transform.localPosition = new Vector3(0f, 3.6f, 0f);
            c1.transform.localScale = new Vector3(3.6f, 2.5f, 3.6f);
            MaterialPalette.Apply(c1, canopyColor, 0.14f);

            var c2 = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            c2.name = "CanopyTop";
            var c2Col = c2.GetComponent<Collider>();
            if (c2Col != null) Destroy(c2Col);
            c2.transform.SetParent(tree.transform, false);
            c2.transform.localPosition = new Vector3(0.7f, 4.4f, 0.4f);
            c2.transform.localScale = new Vector3(2.2f, 1.8f, 2.2f);
            MaterialPalette.Apply(c2, Color.Lerp(canopyColor, Color.yellow, 0.12f), 0.14f);
        }

        private static void BuildParkedCar(Transform parent, Vector3 pos, Color bodyColor, float yaw, string vehicleName = "Navjeevan Car")
        {
            var car = new GameObject("DrivableCar_" + vehicleName.Replace(" ", ""));
            car.transform.SetParent(parent, false);
            car.transform.localPosition = pos;
            car.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);

            var col = car.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.8f, 0f);
            col.size = new Vector3(2.0f, 1.5f, 4.0f);

            var dv = car.AddComponent<DrivableVehicle>();
            dv.vehicleDisplayName = vehicleName;

            var chassis = CreateBox(car.transform, "Chassis", new Vector3(0f, 0.55f, 0f), new Vector3(1.85f, 0.65f, 3.8f), bodyColor, null, 0.72f);
            var chCol = chassis.GetComponent<Collider>();
            if (chCol != null) Destroy(chCol);
            MaterialPalette.Apply(chassis, bodyColor, 0.72f, 0.45f);
            var cabin = CreateDecorBox(car.transform, "Cabin", new Vector3(0f, 1.10f, -0.15f), new Vector3(1.55f, 0.58f, 2.0f), new Color(0.22f, 0.30f, 0.38f));
            MaterialPalette.Apply(cabin, new Color(0.22f, 0.30f, 0.38f), 0.85f, 0.25f);

            // Interior Dashboard, Steering Wheel & Seats (Phase E6)
            CreateDecorBox(car.transform, "Dashboard", new Vector3(0f, 0.86f, 0.65f), new Vector3(1.38f, 0.24f, 0.36f), new Color(0.12f, 0.13f, 0.15f));
            var wheel = CreateDecorCylinder(car.transform, "SteeringWheel", new Vector3(-0.34f, 0.96f, 0.42f), new Vector3(0.32f, 0.04f, 0.32f), new Color(0.08f, 0.08f, 0.09f));
            wheel.transform.localRotation = Quaternion.Euler(70f, 0f, 0f);
            dv.steeringWheelTransform = wheel.transform;
            CreateDecorBox(car.transform, "Seat_FrontL", new Vector3(-0.34f, 0.68f, -0.05f), new Vector3(0.52f, 0.46f, 0.50f), new Color(0.28f, 0.24f, 0.22f));
            CreateDecorBox(car.transform, "Seat_FrontR", new Vector3(0.34f, 0.68f, -0.05f), new Vector3(0.52f, 0.46f, 0.50f), new Color(0.28f, 0.24f, 0.22f));
            CreateDecorBox(car.transform, "Seat_Rear", new Vector3(0f, 0.68f, -0.78f), new Vector3(1.26f, 0.46f, 0.48f), new Color(0.28f, 0.24f, 0.22f));

            // Headlights & Taillights for readable front/back
            CreateDecorBox(car.transform, "Headlight_L", new Vector3(-0.62f, 0.60f, 1.91f), new Vector3(0.32f, 0.16f, 0.06f), new Color(1f, 0.96f, 0.78f));
            CreateDecorBox(car.transform, "Headlight_R", new Vector3(0.62f, 0.60f, 1.91f), new Vector3(0.32f, 0.16f, 0.06f), new Color(1f, 0.96f, 0.78f));
            CreateDecorBox(car.transform, "Taillight_L", new Vector3(-0.62f, 0.60f, -1.91f), new Vector3(0.32f, 0.16f, 0.06f), new Color(0.88f, 0.12f, 0.12f));
            CreateDecorBox(car.transform, "Taillight_R", new Vector3(0.62f, 0.60f, -1.91f), new Vector3(0.32f, 0.16f, 0.06f), new Color(0.88f, 0.12f, 0.12f));

            Color wheelColor = new Color(0.08f, 0.08f, 0.09f);
            Vector3[] wPos = new Vector3[]
            {
                new Vector3(-0.92f, 0.28f, 1.25f), new Vector3(0.92f, 0.28f, 1.25f),
                new Vector3(-0.92f, 0.28f, -1.25f), new Vector3(0.92f, 0.28f, -1.25f)
            };
            var wheelList = new Transform[wPos.Length];
            for (int i = 0; i < wPos.Length; i++)
            {
                var w = CreateDecorCylinder(car.transform, "Wheel_" + i, wPos[i], new Vector3(0.55f, 0.16f, 0.55f), wheelColor);
                w.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                wheelList[i] = w.transform;
            }
            dv.wheelTransforms = wheelList;
        }

        private static Light BuildStreetLamp(Transform parent, Vector3 pos)
        {
            var lamp = new GameObject("StreetLamp");
            lamp.transform.SetParent(parent, false);
            lamp.transform.localPosition = pos;
            CreateBox(lamp.transform, "Pole", new Vector3(0f, 2.2f, 0f), new Vector3(0.16f, 4.4f, 0.16f), new Color(0.22f, 0.24f, 0.28f), null, 0.45f);

            var bulb = new GameObject("BulbLight");
            bulb.transform.SetParent(lamp.transform, false);
            bulb.transform.localPosition = new Vector3(0f, 4.35f, 0f);
            var light = bulb.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = 16f;
            light.intensity = 2.8f;
            light.color = new Color(1.0f, 0.86f, 0.58f);
            light.enabled = false;
            return light;
        }
    }
}
