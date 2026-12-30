using UnityEngine;

namespace LifeEverySecond.Unity.World
{
    public enum IndianCarModelType
    {
        Hatchback = 0,
        Sedan = 1,
        CompactSUV = 2
    }

    /// <summary>
    /// Builds multi-part realistic Indian street cars (Hatchback, Sedan, Compact SUV)
    /// with sculpted hood, wheel arches/fenders, door seams & handles, B/C pillars,
    /// tinted glass windows, side mirrors, chrome grille, fog lights, dual exhausts,
    /// Indian license plates, alloy rims + tires, interior dashboard/speedometer/screen/
    /// steering wheel/seats, and active brake lights wired to DrivableVehicle.
    /// </summary>
    public static class RealisticVehicleBuilder
    {
        public static GameObject BuildCar(Transform parent, Vector3 pos, Color bodyColor, float yaw, string vehicleName, IndianCarModelType modelType)
        {
            var car = new GameObject("DrivableCar_" + vehicleName.Replace(" ", ""));
            car.transform.SetParent(parent, false);
            car.transform.localPosition = pos;
            car.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);

            float bodyLen = modelType == IndianCarModelType.Sedan ? 4.45f : (modelType == IndianCarModelType.CompactSUV ? 4.25f : 3.85f);
            float cabinHeight = modelType == IndianCarModelType.CompactSUV ? 0.68f : 0.56f;
            float cabinZ = modelType == IndianCarModelType.Sedan ? -0.14f : -0.24f;
            float cabinLen = modelType == IndianCarModelType.Sedan ? 2.10f : 2.20f;

            var col = car.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.78f, 0f);
            col.size = new Vector3(1.94f, 1.44f, bodyLen + 0.12f);

            var dv = car.AddComponent<DrivableVehicle>();
            dv.vehicleDisplayName = vehicleName;
            dv.maxForwardSpeed = modelType == IndianCarModelType.Sedan ? 22.0f
                               : (modelType == IndianCarModelType.CompactSUV ? 20.5f : 18.5f);
            dv.engineForce = modelType == IndianCarModelType.Sedan ? 16.5f : 14.5f;

            // Lower body & side skirts
            AddPart(car.transform, "LowerChassis", PrimitiveType.Cube, new Vector3(0f, 0.52f, 0f), new Vector3(1.84f, 0.46f, bodyLen), bodyColor, 0.80f, 0.58f);
            Color trimCol = new Color(0.11f, 0.12f, 0.14f);
            AddPart(car.transform, "SideSkirt_L", PrimitiveType.Cube, new Vector3(-0.93f, 0.27f, 0f), new Vector3(0.06f, 0.12f, bodyLen * 0.72f), trimCol, 0.3f, 0.1f);
            AddPart(car.transform, "SideSkirt_R", PrimitiveType.Cube, new Vector3(0.93f, 0.27f, 0f), new Vector3(0.06f, 0.12f, bodyLen * 0.72f), trimCol, 0.3f, 0.1f);

            // Sloped hood (front)
            var hood = AddPart(car.transform, "SlopedHood", PrimitiveType.Cube, new Vector3(0f, 0.77f, bodyLen * 0.29f), new Vector3(1.74f, 0.15f, bodyLen * 0.35f), bodyColor, 0.82f, 0.58f);
            hood.transform.localRotation = Quaternion.Euler(7.5f, 0f, 0f);

            // Door handles & side crease trim
            Color chromeCol = new Color(0.82f, 0.84f, 0.88f);
            AddPart(car.transform, "Handle_FL", PrimitiveType.Cube, new Vector3(-0.93f, 0.66f, 0.22f), new Vector3(0.04f, 0.05f, 0.18f), chromeCol, 0.85f, 0.85f);
            AddPart(car.transform, "Handle_FR", PrimitiveType.Cube, new Vector3(0.93f, 0.66f, 0.22f), new Vector3(0.04f, 0.05f, 0.18f), chromeCol, 0.85f, 0.85f);
            AddPart(car.transform, "Handle_RL", PrimitiveType.Cube, new Vector3(-0.93f, 0.66f, -0.58f), new Vector3(0.04f, 0.05f, 0.18f), chromeCol, 0.85f, 0.85f);
            AddPart(car.transform, "Handle_RR", PrimitiveType.Cube, new Vector3(0.93f, 0.66f, -0.58f), new Vector3(0.04f, 0.05f, 0.18f), chromeCol, 0.85f, 0.85f);

            // Front & Rear bumpers + chrome grille + fog lights + dual exhausts
            AddPart(car.transform, "FrontBumper", PrimitiveType.Cube, new Vector3(0f, 0.32f, bodyLen * 0.50f), new Vector3(1.86f, 0.22f, 0.18f), trimCol, 0.35f, 0.12f);
            AddPart(car.transform, "RearBumper", PrimitiveType.Cube, new Vector3(0f, 0.32f, -bodyLen * 0.50f), new Vector3(1.86f, 0.22f, 0.18f), trimCol, 0.35f, 0.12f);
            AddPart(car.transform, "FrontGrille", PrimitiveType.Cube, new Vector3(0f, 0.50f, bodyLen * 0.506f), new Vector3(0.90f, 0.24f, 0.06f), new Color(0.07f, 0.08f, 0.09f), 0.5f, 0.6f);
            AddPart(car.transform, "GrilleChromeBar", PrimitiveType.Cube, new Vector3(0f, 0.52f, bodyLen * 0.52f), new Vector3(0.86f, 0.04f, 0.03f), chromeCol, 0.9f, 0.9f);
            AddPart(car.transform, "FogLight_L", PrimitiveType.Sphere, new Vector3(-0.68f, 0.33f, bodyLen * 0.515f), new Vector3(0.14f, 0.10f, 0.06f), new Color(1f, 0.94f, 0.72f), 0.9f, 0.2f);
            AddPart(car.transform, "FogLight_R", PrimitiveType.Sphere, new Vector3(0.68f, 0.33f, bodyLen * 0.515f), new Vector3(0.14f, 0.10f, 0.06f), new Color(1f, 0.94f, 0.72f), 0.9f, 0.2f);
            AddPart(car.transform, "Exhaust_L", PrimitiveType.Cylinder, new Vector3(-0.52f, 0.22f, -bodyLen * 0.51f), new Vector3(0.10f, 0.08f, 0.10f), chromeCol, 0.85f, 0.9f).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            AddPart(car.transform, "Exhaust_R", PrimitiveType.Cylinder, new Vector3(0.52f, 0.22f, -bodyLen * 0.51f), new Vector3(0.10f, 0.08f, 0.10f), chromeCol, 0.85f, 0.9f).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            // Indian white license plates
            Color plateCol = new Color(0.95f, 0.95f, 0.93f);
            AddPart(car.transform, "PlateFront", PrimitiveType.Cube, new Vector3(0f, 0.34f, bodyLen * 0.522f), new Vector3(0.46f, 0.11f, 0.02f), plateCol, 0.3f, 0f);
            AddPart(car.transform, "PlateRear", PrimitiveType.Cube, new Vector3(0f, 0.42f, -bodyLen * 0.516f), new Vector3(0.46f, 0.11f, 0.02f), plateCol, 0.3f, 0f);

            // Roof, B-Pillars & Tinted Glass Cabin
            float roofY = 0.78f + cabinHeight;
            AddPart(car.transform, "RoofPanel", PrimitiveType.Cube, new Vector3(0f, roofY, cabinZ - 0.08f), new Vector3(1.52f, 0.08f, cabinLen * 0.84f), bodyColor, 0.80f, 0.58f);
            AddPart(car.transform, "BPillar_L", PrimitiveType.Cube, new Vector3(-0.78f, 0.78f + cabinHeight * 0.46f, cabinZ - 0.04f), new Vector3(0.06f, cabinHeight * 0.86f, 0.14f), trimCol, 0.4f, 0.2f);
            AddPart(car.transform, "BPillar_R", PrimitiveType.Cube, new Vector3(0.78f, 0.78f + cabinHeight * 0.46f, cabinZ - 0.04f), new Vector3(0.06f, cabinHeight * 0.86f, 0.14f), trimCol, 0.4f, 0.2f);

            if (modelType == IndianCarModelType.CompactSUV)
            {
                AddPart(car.transform, "RoofRail_L", PrimitiveType.Cube, new Vector3(-0.62f, roofY + 0.08f, cabinZ - 0.08f), new Vector3(0.06f, 0.06f, cabinLen * 0.76f), chromeCol, 0.8f, 0.8f);
                AddPart(car.transform, "RoofRail_R", PrimitiveType.Cube, new Vector3(0.62f, roofY + 0.08f, cabinZ - 0.08f), new Vector3(0.06f, 0.06f, cabinLen * 0.76f), chromeCol, 0.8f, 0.8f);
            }
            else if (modelType == IndianCarModelType.Hatchback)
            {
                AddPart(car.transform, "RearSpoiler", PrimitiveType.Cube, new Vector3(0f, roofY + 0.02f, cabinZ - cabinLen * 0.50f), new Vector3(1.42f, 0.06f, 0.22f), bodyColor, 0.8f, 0.5f);
            }

            Color glassCol = new Color(0.14f, 0.20f, 0.28f);
            var windshield = AddPart(car.transform, "Windshield", PrimitiveType.Cube, new Vector3(0f, 0.78f + cabinHeight * 0.48f, cabinZ + cabinLen * 0.46f), new Vector3(1.48f, cabinHeight * 0.95f, 0.07f), glassCol, 0.92f, 0.2f);
            windshield.transform.localRotation = Quaternion.Euler(-28f, 0f, 0f);
            var rearGlass = AddPart(car.transform, "RearGlass", PrimitiveType.Cube, new Vector3(0f, 0.78f + cabinHeight * 0.48f, cabinZ - cabinLen * 0.50f), new Vector3(1.46f, cabinHeight * 0.90f, 0.07f), glassCol, 0.92f, 0.2f);
            rearGlass.transform.localRotation = Quaternion.Euler(modelType == IndianCarModelType.Sedan ? 24f : 14f, 0f, 0f);

            AddPart(car.transform, "SideGlass_L", PrimitiveType.Cube, new Vector3(-0.77f, 0.78f + cabinHeight * 0.45f, cabinZ - 0.04f), new Vector3(0.04f, cabinHeight * 0.78f, cabinLen * 0.80f), glassCol, 0.90f, 0.15f);
            AddPart(car.transform, "SideGlass_R", PrimitiveType.Cube, new Vector3(0.77f, 0.78f + cabinHeight * 0.45f, cabinZ - 0.04f), new Vector3(0.04f, cabinHeight * 0.78f, cabinLen * 0.80f), glassCol, 0.90f, 0.15f);

            // Side mirrors
            AddPart(car.transform, "Mirror_L", PrimitiveType.Cube, new Vector3(-0.98f, 0.84f, cabinZ + cabinLen * 0.34f), new Vector3(0.20f, 0.10f, 0.12f), bodyColor, 0.75f, 0.45f);
            AddPart(car.transform, "Mirror_R", PrimitiveType.Cube, new Vector3(0.98f, 0.84f, cabinZ + cabinLen * 0.34f), new Vector3(0.20f, 0.10f, 0.12f), bodyColor, 0.75f, 0.45f);

            // Headlights & Taillights (brake lights wired to DrivableVehicle)
            Color headCol = new Color(1.0f, 0.96f, 0.82f);
            Color tailCol = new Color(0.78f, 0.10f, 0.10f);
            AddPart(car.transform, "Headlight_L", PrimitiveType.Cube, new Vector3(-0.66f, 0.56f, bodyLen * 0.504f), new Vector3(0.32f, 0.14f, 0.05f), headCol, 0.95f, 0.2f);
            AddPart(car.transform, "Headlight_R", PrimitiveType.Cube, new Vector3(0.66f, 0.56f, bodyLen * 0.504f), new Vector3(0.32f, 0.14f, 0.05f), headCol, 0.95f, 0.2f);
            var tlL = AddPart(car.transform, "Taillight_L", PrimitiveType.Cube, new Vector3(-0.66f, 0.58f, -bodyLen * 0.504f), new Vector3(0.34f, 0.15f, 0.05f), tailCol, 0.85f, 0.2f);
            var tlR = AddPart(car.transform, "Taillight_R", PrimitiveType.Cube, new Vector3(0.66f, 0.58f, -bodyLen * 0.504f), new Vector3(0.34f, 0.15f, 0.05f), tailCol, 0.85f, 0.2f);
            dv.brakeLightRenderers = new Renderer[] { tlL.GetComponent<Renderer>(), tlR.GetComponent<Renderer>() };

            // Interior Dashboard, Gauge Cluster, Infotainment Screen, Steering Wheel & Seats
            AddPart(car.transform, "Dashboard", PrimitiveType.Cube, new Vector3(0f, 0.80f, cabinZ + cabinLen * 0.28f), new Vector3(1.42f, 0.20f, 0.34f), new Color(0.12f, 0.13f, 0.15f), 0.3f, 0.1f);
            AddPart(car.transform, "SpeedoCluster", PrimitiveType.Cube, new Vector3(-0.34f, 0.92f, cabinZ + cabinLen * 0.26f), new Vector3(0.32f, 0.12f, 0.05f), new Color(0.10f, 0.38f, 0.58f), 0.85f, 0.2f);
            AddPart(car.transform, "Infotainment", PrimitiveType.Cube, new Vector3(0.02f, 0.90f, cabinZ + cabinLen * 0.25f), new Vector3(0.26f, 0.16f, 0.05f), new Color(0.14f, 0.22f, 0.30f), 0.9f, 0.1f);
            var wheel = AddPart(car.transform, "SteeringWheel", PrimitiveType.Cylinder, new Vector3(-0.34f, 0.92f, cabinZ + cabinLen * 0.14f), new Vector3(0.30f, 0.035f, 0.30f), new Color(0.08f, 0.08f, 0.09f), 0.35f, 0.2f);
            wheel.transform.localRotation = Quaternion.Euler(70f, 0f, 0f);
            dv.steeringWheelTransform = wheel.transform;

            Color seatCol = new Color(0.28f, 0.24f, 0.22f);
            AddPart(car.transform, "Seat_FrontL", PrimitiveType.Cube, new Vector3(-0.34f, 0.66f, cabinZ - 0.05f), new Vector3(0.50f, 0.44f, 0.48f), seatCol, 0.25f, 0f);
            AddPart(car.transform, "Seat_FrontR", PrimitiveType.Cube, new Vector3(0.34f, 0.66f, cabinZ - 0.05f), new Vector3(0.50f, 0.44f, 0.48f), seatCol, 0.25f, 0f);
            AddPart(car.transform, "Seat_Rear", PrimitiveType.Cube, new Vector3(0f, 0.66f, cabinZ - 0.66f), new Vector3(1.28f, 0.44f, 0.46f), seatCol, 0.25f, 0f);

            // 4 Wheels with Wheel Arch Fenders, Rubber Tire + Metallic Alloy Rim
            float wheelZ = bodyLen * 0.33f;
            Vector3[] wPos = new Vector3[]
            {
                new Vector3(-0.88f, 0.31f, wheelZ), new Vector3(0.88f, 0.31f, wheelZ),
                new Vector3(-0.88f, 0.31f, -wheelZ), new Vector3(0.88f, 0.31f, -wheelZ)
            };
            var wheelList = new Transform[4];
            Color tireCol = new Color(0.07f, 0.07f, 0.08f);
            Color alloyCol = new Color(0.76f, 0.78f, 0.82f);
            for (int i = 0; i < 4; i++)
            {
                float archX = wPos[i].x < 0f ? -0.92f : 0.92f;
                AddPart(car.transform, "WheelArch_" + i, PrimitiveType.Cube, new Vector3(archX, 0.62f, wPos[i].z), new Vector3(0.09f, 0.14f, 0.82f), trimCol, 0.3f, 0.1f);

                var wRoot = new GameObject("WheelRoot_" + i);
                wRoot.transform.SetParent(car.transform, false);
                wRoot.transform.localPosition = wPos[i];
                wRoot.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

                AddPart(wRoot.transform, "Tire", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.62f, 0.13f, 0.62f), tireCol, 0.22f, 0.05f);
                AddPart(wRoot.transform, "AlloyRim", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.38f, 0.142f, 0.38f), alloyCol, 0.85f, 0.85f);
                wheelList[i] = wRoot.transform;
            }
            dv.wheelTransforms = wheelList;

            return car;
        }

        private static GameObject AddPart(Transform parent, string name, PrimitiveType type, Vector3 pos, Vector3 scale, Color color, float smoothness, float metallic)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            var col = go.GetComponent<Collider>();
            if (col != null) Object.Destroy(col);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            MaterialPalette.Apply(go, color, smoothness, metallic);
            return go;
        }
    }
}
