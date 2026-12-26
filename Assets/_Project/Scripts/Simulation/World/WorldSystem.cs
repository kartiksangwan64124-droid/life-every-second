using System.Collections.Generic;
using LifeEverySecond.Simulation.Core;
using LifeEverySecond.Simulation.Time;

namespace LifeEverySecond.Simulation.World
{
    public sealed class WorldSystem
    {
        private readonly Dictionary<NavjeevanLocationId, WorldLocationInfo> _locations;
        private readonly Dictionary<string, WorldLocationInfo> _customLocations;

        public WorldPosition PlayerPosition { get; set; }
        public NavjeevanLocationId PlayerCurrentZone { get; private set; }
        public bool IsPlayerIndoors { get; private set; }
        public WeatherType CurrentWeather { get; private set; }
        public VehicleType EquippedVehicle { get; private set; }
        public bool IsVehicleActive { get; private set; }

        public WorldSystem()
        {
            _locations = new Dictionary<NavjeevanLocationId, WorldLocationInfo>();
            _customLocations = new Dictionary<string, WorldLocationInfo>();
            BuildNavjeevanMap();
            PlayerPosition = GetLocation(NavjeevanLocationId.PlayerHome).EntrancePosition;
            PlayerCurrentZone = NavjeevanLocationId.PlayerHome;
            IsPlayerIndoors = false;
            CurrentWeather = WeatherType.Clear;
            EquippedVehicle = VehicleType.None;
            IsVehicleActive = false;
        }

        private void BuildNavjeevanMap()
        {
            Register(NavjeevanLocationId.PlayerHome, "Sharma Residence (Home)", "Residential",
                "Warm family home with bedrooms, kitchen, study corner, and courtyard.", true,
                new WorldPosition(-28f, 0f, -17.5f), new WorldPosition(-28f, 0f, -24f));

            Register(NavjeevanLocationId.MainRoad, "Navjeevan Main Street", "Road",
                "Tree-lined neighbourhood avenue connecting every district.", false,
                new WorldPosition(0f, 0f, 0f), new WorldPosition(0f, 0f, 0f));

            Register(NavjeevanLocationId.Park, "Gulmohar Central Park", "Public",
                "Shaded park with Gulmohar trees, benches, jogging track, and community pavilion.", false,
                new WorldPosition(0f, 0f, 20f), new WorldPosition(0f, 0f, 26f));

            Register(NavjeevanLocationId.School, "Navjeevan Public School", "Education",
                "Classrooms, chalkboard hall, science corner, and study noticeboard.", true,
                new WorldPosition(40f, 0f, 16.8f), new WorldPosition(40f, 0f, 24f));

            Register(NavjeevanLocationId.GroceryShop, "Gupta Kirana & Tiffin", "Shop",
                "Neighbourhood general store stocked with tiffins, snacks, chai, and supplies.", true,
                new WorldPosition(-26f, 0f, 12.8f), new WorldPosition(-26f, 0f, 18f));

            Register(NavjeevanLocationId.Hospital, "Navjeevan General Hospital", "Medical",
                "Reception, clinic ward, and Dr. Vikram Malhotra's consultation room.", true,
                new WorldPosition(42f, 0f, -17.8f), new WorldPosition(42f, 0f, -24f));

            Register(NavjeevanLocationId.Workplace, "Navjeevan Tech & Civic Hub", "Workplace",
                "Workstations, banking counter, and civic career hub.", true,
                new WorldPosition(10f, 0f, -31f), new WorldPosition(10f, 0f, -38f));

            Register(NavjeevanLocationId.ResidentialNorth, "Ashoka Apartments", "Residential",
                "Multi-storey apartment block with rental flats for young professionals.", true,
                new WorldPosition(-4f, 0f, 42f), new WorldPosition(-4f, 0f, 48f));

            Register(NavjeevanLocationId.ResidentialSouth, "Surya Villas", "Residential",
                "Quiet villa enclave for growing families.", true,
                new WorldPosition(-38f, 0f, 29.8f), new WorldPosition(-38f, 0f, 36f));
        }

        private void Register(NavjeevanLocationId id, string name, string cat, string desc, bool enterable, WorldPosition entrance, WorldPosition interior)
        {
            var info = new WorldLocationInfo
            {
                Id = id,
                CustomKey = id.ToString(),
                DisplayName = name,
                Category = cat,
                Description = desc,
                IsEnterable = enterable,
                EntrancePosition = entrance,
                InteriorCenter = interior
            };
            _locations[id] = info;
            _customLocations[info.CustomKey] = info;
        }

        /// <summary>
        /// Scalable data-driven registration for adding extra districts/buildings without duplicating code.
        /// </summary>
        public void RegisterCustomLocation(WorldLocationInfo info)
        {
            if (info == null || string.IsNullOrEmpty(info.CustomKey)) return;
            _customLocations[info.CustomKey] = info;
        }

        public WorldLocationInfo GetLocation(NavjeevanLocationId id)
        {
            return _locations[id];
        }

        public WorldLocationInfo GetCustomLocation(string key)
        {
            WorldLocationInfo info;
            return !string.IsNullOrEmpty(key) && _customLocations.TryGetValue(key, out info) ? info : null;
        }

        public List<WorldLocationInfo> GetAllLocations()
        {
            return new List<WorldLocationInfo>(_customLocations.Values);
        }

        public void UpdateDailyWeather(Season season, DeterministicRng rng)
        {
            float roll = rng.NextFloat();
            switch (season)
            {
                case Season.Summer:
                    CurrentWeather = roll < 0.65f ? WeatherType.SunnyHeat : (roll < 0.90f ? WeatherType.Clear : WeatherType.LightRain);
                    break;
                case Season.Monsoon:
                    CurrentWeather = roll < 0.45f ? WeatherType.LightRain : (roll < 0.78f ? WeatherType.MonsoonStorm : WeatherType.Clear);
                    break;
                case Season.Winter:
                    CurrentWeather = roll < 0.48f ? WeatherType.WinterFog : WeatherType.Clear;
                    break;
                default:
                    CurrentWeather = roll < 0.80f ? WeatherType.Clear : WeatherType.LightRain;
                    break;
            }
        }

        public void SetWeather(WeatherType weather)
        {
            CurrentWeather = weather;
        }

        public void UnlockAndEquipVehicle(VehicleType vehicle)
        {
            if ((int)vehicle > (int)EquippedVehicle)
            {
                EquippedVehicle = vehicle;
            }
        }

        public bool ToggleVehicleActive()
        {
            if (EquippedVehicle == VehicleType.None || IsPlayerIndoors)
            {
                IsVehicleActive = false;
                return false;
            }
            IsVehicleActive = !IsVehicleActive;
            return IsVehicleActive;
        }

        public float GetVehicleSpeedMultiplier()
        {
            if (!IsVehicleActive || IsPlayerIndoors) return 1.0f;
            if (EquippedVehicle == VehicleType.Bicycle) return 1.48f;
            if (EquippedVehicle == VehicleType.Scooter) return 1.85f;
            return 1.0f;
        }

        public void UpdatePlayerZone(WorldPosition pos, bool indoors)
        {
            PlayerPosition = pos;
            IsPlayerIndoors = indoors;
            if (indoors) IsVehicleActive = false;

            NavjeevanLocationId closest = NavjeevanLocationId.MainRoad;
            float bestDist = float.MaxValue;
            foreach (WorldLocationInfo loc in _locations.Values)
            {
                float d = WorldPosition.Distance(pos, loc.EntrancePosition);
                float dInt = WorldPosition.Distance(pos, loc.InteriorCenter);
                float minD = d < dInt ? d : dInt;
                if (minD < bestDist)
                {
                    bestDist = minD;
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
            d["weather"] = (int)CurrentWeather;
            d["vehicle"] = (int)EquippedVehicle;
            d["vehActive"] = IsVehicleActive;
            return d;
        }

        public void LoadFromDict(Dictionary<string, object> d)
        {
            if (d == null) return;
            PlayerPosition = new WorldPosition(
                JsonCodec.GetFloat(d, "px", -28f),
                JsonCodec.GetFloat(d, "py", 0f),
                JsonCodec.GetFloat(d, "pz", -17.5f)
            );
            PlayerCurrentZone = (NavjeevanLocationId)JsonCodec.GetInt(d, "zone", 0);
            IsPlayerIndoors = JsonCodec.GetBool(d, "indoors", false);
            CurrentWeather = (WeatherType)JsonCodec.GetInt(d, "weather", 0);
            EquippedVehicle = (VehicleType)JsonCodec.GetInt(d, "vehicle", 0);
            IsVehicleActive = JsonCodec.GetBool(d, "vehActive", false);
        }
    }
}
