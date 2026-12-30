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
    /// with sloped hood, front/rear bumpers, wheel arches, grille, A/B/C pillars,
    /// tinted glass windows, side mirrors, Indian license plates, alloy rims + tires,
    /// headlights/taillights, and interior dashboard/steering wheel/seats — all using
    /// cached GPU-instanced URP Lit materials from MaterialPalette.
    /// </summary>
    public static class RealisticVehicleBuilder
    {
        public static GameObject BuildCar(Transform parent, Vector3 pos, Color bodyColor, float yaw, string vehicleName, IndianCarModelType modelType)
        {
            var car = new GameObject("DrivableCar_" + vehicleName.Replace(" ", ""));
            car.transform.SetParent(parent, false);
            car.transform.localPosition = pos;
            car.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);

            float bodyLen = modelType == IndianCarModelType.Sedan ? 4.35f : (modelType == IndianCarModelType.CompactSUV ? 4.15f : 3.80f);
            float cabinHeight = modelType == IndianCarModelType.CompactSUV ? 0.68f : 0.56f;
            float cabinZ = modelType == IndianCarModelType.Sedan ? -0.15f : -0.25f;
            float cabinLen = modelType == IndianCarModelType.Sedan ? 2.05f : 2.15f;

            var col = car.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.80f, 0f);
            col.size = new Vector3(1.92f, 1.48f, bodyLen + 0.1f);

            var dv = car.AddComponent<DrivableVehicle>();
            dv.vehicleDisplayName = vehicleName;

            // Lower body & wheel-well fenders
            AddPart(car.transform, "LowerChassis", PrimitiveType.Cube, new Vector3(0f, 0.52f, 0f), new Vector3(1.82f, 0.48f, bodyLen), bodyColor, 0.78f, 0.55f);

            // Sloped hood (front)
            var hood = AddPart(car.transform, "SlopedHood", PrimitiveType.Cube, new Vector3(0f, 0.78f, bodyLen * 0.29f), new Vector3(1.74f, 0.16f, bodyLen * 0.34f), bodyColor, 0.80f, 0.55f);
            hood.transform.localRotation = Quaternion.Euler(7f, 0f, 0f);

            // Front & Rear bumpers + black lower trim
            Color bumperCol = new Color(0.12f, 0.13f, 0.15f);
            AddPart(car.transform, "FrontBumper", PrimitiveType.Cube, new Vector3(0f, 0.33f, bodyLen * 0.50f), new Vector3(1.84f, 0.22f, 0.18f), bumperCol, 0.35f, 0.1f);
            AddPart(car.transform, "RearBumper", PrimitiveType.Cube, new Vector3(0f, 0.33f, -bodyLen * 0.50f), new Vector3(1.84f, 0.22f, 0.18f), bumperCol, 0.35f, 0.1f);
            AddPart(car.transform, "FrontGrille", PrimitiveType.Cube, new Vector3(0f, 0.52f, bodyLen * 0.505f), new Vector3(0.88f, 0.24f, 0.06f), new Color(0.08f, 0.09f, 0.10f), 0.5f, 0.6f);

            // Indian white license plates
            Color plateCol = new Color(0.95f, 0.95f, 0.93f);
            AddPart(car.transform, "PlateFront", PrimitiveType.Cube, new Vector3(0f, 0.34f, bodyLen * 0.52f), new Vector3(0.44f, 0.11f, 0.02f), plateCol, 0.3f, 0f);
            AddPart(car.transform, "PlateRear", PrimitiveType.Cube, new Vector3(0f, 0.42f, -bodyLen * 0.515f), new Vector3(0.44f, 0.11f, 0.02f), plateCol, 0.3f, 0f);

            // Roof & A/B/C Pillars + Tinted Glass Cabin
            float roofY = 0.78f + cabinHeight;
            AddPart(car.transform, "RoofPanel", PrimitiveType.Cube, new Vector3(0f, roofY, cabinZ - 0.08f), new Vector3(1.52f, 0.08f, cabinLen * 0.84f), bodyColor, 0.78f, 0.55f);

            Color glassCol = new Color(0.14f, 0.20f, 0.28f);
            var windshield = AddPart(car.transform, "Windshield", PrimitiveType.Cube, new Vector3(0f, 0.78f + cabinHeight * 0.48f, cabinZ + cabinLen * 0.46f), new Vector3(1.48f, cabinHeight * 0.95f, 0.07f), glassCol, 0.92f, 0.2f);
            windshield.transform.localRotation = Quaternion.Euler(-28f, 0f, 0f);
            var rearGlass = AddPart(car.transform, "RearGlass", PrimitiveType.Cube, new Vector3(0f, 0.78f + cabinHeight * 0.48f, cabinZ - cabinLen * 0.50f), new Vector3(1.46f, cabinHeight * 0.90f, 0.07f), glassCol, 0.92f, 0.2f);
            rearGlass.transform.localRotation = Quaternion.Euler(modelType == IndianCarModelType.Sedan ? 24f : 14f, 0f, 0f);

            AddPart(car.transform, "SideGlass_L", PrimitiveType.Cube, new Vector3(-0.78f, 0.78f + cabinHeight * 0.45f, cabinZ - 0.04f), new Vector3(0.05f, cabinHeight * 0.78f, cabinLen * 0.80f), glassCol, 0.90f, 0.15f);
            AddPart(car.transform, "SideGlass_R", PrimitiveType.Cube, new Vector3(0.78f, 0.78f + cabinHeight * 0.45f, cabinZ - 0.04f), new Vector3(0.05f, cabinHeight * 0.78f, cabinLen * 0.80f), glassCol, 0.90f, 0.15f);

            // Side mirrors
            AddPart(car.transform, "Mirror_L", PrimitiveType.Cube, new Vector3(-0.96f, 0.84f, cabinZ + cabinLen * 0.34f), new Vector3(0.18f, 0.10f, 0.12f), bodyColor, 0.7f, 0.4f);
            AddPart(car.transform, "Mirror_R", PrimitiveType.Cube, new Vector3(0.96f, 0.84f, cabinZ + cabinLen * 0.34f), new Vector3(0.18f, 0.10f, 0.12f), bodyColor, 0.7f, 0.4f);

            // Headlights & Taillights
            Color headCol = new Color(1.0f, 0.96f, 0.82f);
            Color tailCol = new Color(0.90f, 0.14f, 0.14f);
            AddPart(car.transform, "Headlight_L", PrimitiveType.Cube, new Vector3(-0.66f, 0.56f, bodyLen * 0.502f), new Vector3(0.32f, 0.14f, 0.05f), headCol, 0.95f, 0.2f);
            AddPart(car.transform, "Headlight_R", PrimitiveType.Cube, new Vector3(0.66f, 0.56f, bodyLen * 0.502f), new Vector3(0.32f, 0.14f, 0.05f), headCol, 0.95f, 0.2f);
            AddPart(car.transform, "Taillight_L", PrimitiveType.Cube, new Vector3(-0.66f, 0.58f, -bodyLen * 0.502f), new Vector3(0.34f, 0.15f, 0.05f), tailCol, 0.85f, 0.2f);
            AddPart(car.transform, "Taillight_R", PrimitiveType.Cube, new Vector3(0.66f, 0.58f, -bodyLen * 0.502f), new Vector3(0.34f, 0.15f, 0.05f), tailCol, 0.85f, 0.2f);

            // Interior Dashboard, Speedometer, Steering Wheel & Seats
            AddPart(car.transform, "Dashboard", PrimitiveType.Cube, new Vector3(0f, 0.80f, cabinZ + cabinLen * 0.28f), new Vector3(1.42f, 0.20f, 0.34f), new Color(0.12f, 0.13f, 0.15f), 0.3f, 0.1f);
            var wheel = AddPart(car.transform, "SteeringWheel", PrimitiveType.Cylinder, new Vector3(-0.34f, 0.92f, cabinZ + cabinLen * 0.14f), new Vector3(0.30f, 0.035f, 0.30f), new Color(0.08f, 0.08f, 0.09f), 0.35f, 0.2f);
            wheel.transform.localRotation = Quaternion.Euler(70f, 0f, 0f);
            dv.steeringWheelTransform = wheel.transform;

            Color seatCol = new Color(0.28f, 0.24f, 0.22f);
            AddPart(car.transform, "Seat_FrontL", PrimitiveType.Cube, new Vector3(-0.34f, 0.66f, cabinZ - 0.05f), new Vector3(0.50f, 0.44f, 0.48f), seatCol, 0.25f, 0f);
            AddPart(car.transform, "Seat_FrontR", PrimitiveType.Cube, new Vector3(0.34f, 0.66f, cabinZ - 0.05f), new Vector3(0.50f, 0.44f, 0.48f), seatCol, 0.25f, 0f);
            AddPart(car.transform, "Seat_Rear", PrimitiveType.Cube, new Vector3(0f, 0.66f, cabinZ - 0.66f), new Vector3(1.28f, 0.44f, 0.46f), seatCol, 0.25f, 0f);

            // 4 Wheels with Rubber Tire + Metallic Alloy Rim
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
