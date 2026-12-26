using System;

namespace LifeEverySecond.Simulation.World
{
    public enum NavjeevanLocationId
    {
        PlayerHome = 0,
        MainRoad = 1,
        Park = 2,
        School = 3,
        GroceryShop = 4,
        Hospital = 5,
        Workplace = 6,
        ResidentialNorth = 7,
        ResidentialSouth = 8
    }

    public enum WeatherType
    {
        Clear = 0,
        SunnyHeat = 1,
        LightRain = 2,
        MonsoonStorm = 3,
        WinterFog = 4
    }

    public enum VehicleType
    {
        None = 0,
        Bicycle = 1,
        Scooter = 2
    }

    [Serializable]
    public struct WorldPosition
    {
        public float X;
        public float Y;
        public float Z;

        public WorldPosition(float x, float y, float z)
        {
            X = x;
            Y = y;
            Z = z;
        }

        public static float Distance(WorldPosition a, WorldPosition b)
        {
            float dx = a.X - b.X;
            float dy = a.Y - b.Y;
            float dz = a.Z - b.Z;
            return (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
        }

        public static WorldPosition MoveTowards(WorldPosition current, WorldPosition target, float maxStep)
        {
            float dist = Distance(current, target);
            if (dist <= maxStep || dist < 0.0001f) return target;
            float ratio = maxStep / dist;
            return new WorldPosition(
                current.X + (target.X - current.X) * ratio,
                current.Y + (target.Y - current.Y) * ratio,
                current.Z + (target.Z - current.Z) * ratio
            );
        }
    }

    public sealed class WorldLocationInfo
    {
        public NavjeevanLocationId Id;
        public string CustomKey;
        public string DisplayName;
        public string Category;
        public string Description;
        public bool IsEnterable;
        public WorldPosition EntrancePosition;
        public WorldPosition InteriorCenter;
    }
}
