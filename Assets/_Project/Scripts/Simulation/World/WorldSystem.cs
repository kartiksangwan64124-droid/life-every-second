using System.Collections.Generic;
using LifeEverySecond.Simulation.Core;

namespace LifeEverySecond.Simulation.World
{
    public sealed class WorldSystem
    {
        private readonly Dictionary<NavjeevanLocationId, WorldLocationInfo> _locations;

        public WorldPosition PlayerPosition { get; set; }
        public NavjeevanLocationId PlayerCurrentZone { get; private set; }
        public bool IsPlayerIndoors { get; private set; }

        public WorldSystem()
        {
            _locations = new Dictionary<NavjeevanLocationId, WorldLocationInfo>();
            BuildNavjeevanMap();
            PlayerPosition = GetLocation(NavjeevanLocationId.PlayerHome).EntrancePosition;
            PlayerCurrentZone = NavjeevanLocationId.PlayerHome;
            IsPlayerIndoors = false;
        }

        private void BuildNavjeevanMap()
        {
            Register(NavjeevanLocationId.PlayerHome, "Sharma Residence (Home)", "Residential", new WorldPosition(-28f, 0f, -18f), new WorldPosition(-28f, 0f, -24f));
            Register(NavjeevanLocationId.MainRoad, "Navjeevan Main Street", "Road", new WorldPosition(0f, 0f, 0f), new WorldPosition(0f, 0f, 0f));
            Register(NavjeevanLocationId.Park, "Gulmohar Central Park", "Public", new WorldPosition(0f, 0f, 22f), new WorldPosition(0f, 0f, 26f));
            Register(NavjeevanLocationId.School, "Navjeevan Public School", "Education", new WorldPosition(34f, 0f, 18f), new WorldPosition(40f, 0f, 22f));
            Register(NavjeevanLocationId.GroceryShop, "Gupta Kirana & Tiffin", "Shop", new WorldPosition(-22f, 0f, 14f), new WorldPosition(-26f, 0f, 18f));
            Register(NavjeevanLocationId.Hospital, "Navjeevan General Hospital", "Medical", new WorldPosition(36f, 0f, -20f), new WorldPosition(42f, 0f, -24f));
            Register(NavjeevanLocationId.Workplace, "Navjeevan Tech & Civic Hub", "Workplace", new WorldPosition(10f, 0f, -32f), new WorldPosition(10f, 0f, -38f));
            Register(NavjeevanLocationId.ResidentialNorth, "Ashoka Apartments", "Residential", new WorldPosition(-4f, 0f, 44f), new WorldPosition(-4f, 0f, 48f));
            Register(NavjeevanLocationId.ResidentialSouth, "Surya Villas", "Residential", new WorldPosition(-34f, 0f, 34f), new WorldPosition(-38f, 0f, 36f));
        }

        private void Register(NavjeevanLocationId id, string name, string cat, WorldPosition entrance, WorldPosition interior)
        {
            _locations[id] = new WorldLocationInfo
            {
                Id = id,
                DisplayName = name,
                Category = cat,
                EntrancePosition = entrance,
                InteriorCenter = interior
            };
        }

        public WorldLocationInfo GetLocation(NavjeevanLocationId id)
        {
            return _locations[id];
        }

        public List<WorldLocationInfo> GetAllLocations()
        {
            return new List<WorldLocationInfo>(_locations.Values);
        }

        public void UpdatePlayerZone(WorldPosition pos, bool indoors)
        {
            PlayerPosition = pos;
            IsPlayerIndoors = indoors;

            NavjeevanLocationId closest = NavjeevanLocationId.MainRoad;
            float bestDist = float.MaxValue;
            foreach (WorldLocationInfo loc in _locations.Values)
            {
                float d = WorldPosition.Distance(pos, loc.EntrancePosition);
                if (d < bestDist)
                {
                    bestDist = d;
                    closest = loc.Id;
                }
            }
            PlayerCurrentZone = bestDist <= 16f ? closest : NavjeevanLocationId.MainRoad;
        }

        public Dictionary<string, object> ToDict()
        {
            var d = new Dictionary<string, object>();
            d["px"] = PlayerPosition.X;
            d["py"] = PlayerPosition.Y;
            d["pz"] = PlayerPosition.Z;
            d["zone"] = (int)PlayerCurrentZone;
            d["indoors"] = IsPlayerIndoors;
            return d;
        }

        public void LoadFromDict(Dictionary<string, object> d)
        {
            if (d == null) return;
            PlayerPosition = new WorldPosition(
                JsonCodec.GetFloat(d, "px", -28f),
                JsonCodec.GetFloat(d, "py", 0f),
                JsonCodec.GetFloat(d, "pz", -18f)
            );
            PlayerCurrentZone = (NavjeevanLocationId)JsonCodec.GetInt(d, "zone", 0);
            IsPlayerIndoors = JsonCodec.GetBool(d, "indoors", false);
        }
    }
}
