using System.Collections.Generic;
using LifeEverySecond.Simulation.Core;

namespace LifeEverySecond.Simulation.Progression
{
    public enum ItemCategory
    {
        Food = 0,
        Drink = 1,
        Medicine = 2,
        Study = 3,
        Gift = 4,
        Hygiene = 5
    }

    public sealed class ItemDefinition
    {
        public string Id;
        public string Name;
        public ItemCategory Category;
        public float BasePriceINR;
        public float HungerRestore;
        public float ThirstRestore;
        public float EnergyRestore;
        public float HygieneRestore;
        public float HealthRestore;
        public float MoodRestore;
    }

    public sealed class InventorySlot
    {
        public string ItemId;
        public int Quantity;
    }

    public sealed class InventorySystem
    {
        private readonly Dictionary<string, ItemDefinition> _catalog;
        private readonly List<InventorySlot> _slots;

        public IList<InventorySlot> Slots { get { return _slots; } }

        public InventorySystem()
        {
            _catalog = new Dictionary<string, ItemDefinition>();
            _slots = new List<InventorySlot>();
            RegisterDefaults();

            // Starting backpack items for a 10-year-old or young citizen
            AddItem("home_tiffin", 1);
            AddItem("water_bottle", 1);
            AddItem("school_notebook", 1);
        }

        private void RegisterDefaults()
        {
            Register(new ItemDefinition { Id = "home_tiffin", Name = "Home Tiffin (Roti & Sabzi)", Category = ItemCategory.Food, BasePriceINR = 40f, HungerRestore = 45f, EnergyRestore = 12f, MoodRestore = 6f });
            Register(new ItemDefinition { Id = "samosa_snack", Name = "Hot Samosa & Chutney", Category = ItemCategory.Food, BasePriceINR = 20f, HungerRestore = 25f, EnergyRestore = 8f, MoodRestore = 10f });
            Register(new ItemDefinition { Id = "water_bottle", Name = "Cool Drinking Water", Category = ItemCategory.Drink, BasePriceINR = 15f, ThirstRestore = 50f, EnergyRestore = 5f });
            Register(new ItemDefinition { Id = "masala_chai", Name = "Masala Chai", Category = ItemCategory.Drink, BasePriceINR = 15f, ThirstRestore = 25f, EnergyRestore = 16f, MoodRestore = 8f });
            Register(new ItemDefinition { Id = "paracetamol", Name = "Fever & Relief Tablets", Category = ItemCategory.Medicine, BasePriceINR = 35f, HealthRestore = 22f, EnergyRestore = 5f });
            Register(new ItemDefinition { Id = "grooming_kit", Name = "Soap & Grooming Kit", Category = ItemCategory.Hygiene, BasePriceINR = 60f, HygieneRestore = 45f, MoodRestore = 4f });
            Register(new ItemDefinition { Id = "school_notebook", Name = "Study Notebook & Pen", Category = ItemCategory.Study, BasePriceINR = 45f, MoodRestore = 3f });
            Register(new ItemDefinition { Id = "mithai_box", Name = "Navjeevan Sweets Gift Box", Category = ItemCategory.Gift, BasePriceINR = 150f, MoodRestore = 14f });
        }

        private void Register(ItemDefinition def)
        {
            _catalog[def.Id] = def;
        }

        public ItemDefinition GetDefinition(string itemId)
        {
            ItemDefinition def;
            return _catalog.TryGetValue(itemId, out def) ? def : null;
        }

        public List<ItemDefinition> GetShopCatalog()
        {
            return new List<ItemDefinition>(_catalog.Values);
        }

        public int GetQuantity(string itemId)
        {
            for (int i = 0; i < _slots.Count; i++)
            {
                if (_slots[i].ItemId == itemId) return _slots[i].Quantity;
            }
            return 0;
        }

        public void AddItem(string itemId, int qty = 1)
        {
            if (qty <= 0 || GetDefinition(itemId) == null) return;
            for (int i = 0; i < _slots.Count; i++)
            {
                if (_slots[i].ItemId == itemId)
                {
                    _slots[i].Quantity += qty;
                    return;
                }
            }
            _slots.Add(new InventorySlot { ItemId = itemId, Quantity = qty });
        }

        public bool ConsumeItem(string itemId, int qty = 1)
        {
            if (qty <= 0) return false;
            for (int i = 0; i < _slots.Count; i++)
            {
                if (_slots[i].ItemId == itemId && _slots[i].Quantity >= qty)
                {
                    _slots[i].Quantity -= qty;
                    if (_slots[i].Quantity <= 0)
                    {
                        _slots.RemoveAt(i);
                    }
                    return true;
                }
            }
            return false;
        }

        public List<object> ToList()
        {
            var list = new List<object>();
            for (int i = 0; i < _slots.Count; i++)
            {
                var d = new Dictionary<string, object>();
                d["id"] = _slots[i].ItemId;
                d["qty"] = _slots[i].Quantity;
                list.Add(d);
            }
            return list;
        }

        public void LoadFromList(List<object> list)
        {
            if (list == null) return;
            _slots.Clear();
            for (int i = 0; i < list.Count; i++)
            {
                var d = list[i] as Dictionary<string, object>;
                if (d == null) continue;
                string id = JsonCodec.GetString(d, "id", "");
                int qty = JsonCodec.GetInt(d, "qty", 0);
                if (!string.IsNullOrEmpty(id) && qty > 0)
                {
                    AddItem(id, qty);
                }
            }
        }
    }
}
