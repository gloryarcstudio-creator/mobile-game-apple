using System.Collections.Generic;

namespace PipHop.Core
{
    /// <summary>
    /// Wardrobe and store catalogue of 1.7. Titles and categories are the Russian strings that double as
    /// localisation keys (see translations.json), exactly as in the iOS and Android sources.
    /// </summary>
    public static class Catalog
    {
        public const string NoAds = "applehop.noads", Winter = "applehop.winter", Stars = "applehop.stars";
        public static readonly string[] Permanent = { NoAds, Winter, Stars };
        public static readonly string[] LeafPacks = { "applehop.leaves100", "applehop.leaves550", "applehop.leaves1400" };
        public static readonly string[] Products = { NoAds, Winter, Stars, "applehop.leaves100", "applehop.leaves550", "applehop.leaves1400" };
        public static readonly string[] Categories = { "Яблочки", "Шляпки", "Следы", "Крылья", "Погода" };
        public const int Apples = 0, Hats = 1, Trails = 2, Wings = 3, Weather = 4;

        public sealed class Item
        {
            public readonly string Id, Title, Category, Product;
            public readonly int Price;
            /// <summary>
            /// For a reward item: the achievement track and the number of its steps that unlock it. Reward items
            /// cannot be bought with leaves or money. RewardTrack is -1 for everything else.
            /// </summary>
            public readonly int RewardTrack, RewardSteps;

            public bool IsReward { get { return RewardTrack >= 0; } }

            internal Item(string id, string title, string category, int price, string product, int rewardTrack = -1, int rewardSteps = 0)
            {
                RewardTrack = rewardTrack;
                RewardSteps = rewardSteps;
                Id = id;
                Title = title;
                Category = category;
                Price = price;
                Product = product;
            }
        }

        public sealed class Collection
        {
            public readonly string Id, Title;
            public readonly string[] Ids;

            internal Collection(string id, string title, params string[] ids)
            {
                Id = id;
                Title = title;
                Ids = ids;
            }

            /// <summary>Price of the items not yet owned, with the 20% collection discount (rounded up).</summary>
            public int Cost(ICollection<string> owned)
            {
                int full = 0;
                foreach (string id in Ids)
                    if (!owned.Contains(id)) full += Catalog.Find(id).Price;
                return (full * 4 + 4) / 5;
            }
        }

        public static readonly List<Item> Items = new List<Item>();
        private static readonly Dictionary<string, Item> ById = new Dictionary<string, Item>();
        public static readonly Collection[] Collections;

        static Catalog()
        {
            Add("apple-green", "Грэнни", 0, 250, null);
            Add("apple-honey", "Медовое", 0, 600, null);
            Add("apple-berry", "Ягодное", 0, 1200, null);
            Add("apple-ice", "Ледяное", 0, 0, Winter);
            Add("apple-cosmic", "Космическое", 0, 0, Stars);
            Add("hat-cap", "Кепка садовника", 1, 250, null);
            Add("hat-bow", "Бантик", 1, 600, null);
            Add("hat-ninja", "Повязка ниндзя", 1, 1200, null);
            Add("hat-wizard", "Колпак волшебника", 1, 0, Winter);
            Add("hat-crown", "Корона", 1, 0, Stars);
            Add("trail-leaf", "Листопад", 2, 250, null);
            Add("trail-bubble", "Пузырьки", 2, 600, null);
            Add("trail-heart", "Сердечки", 2, 1200, null);
            Add("trail-snow", "Снежинки", 2, 0, Winter);
            Add("trail-star", "Звёздная пыль", 2, 0, Stars);
            Add("wings-leaf", "Лиственные крылья", 3, 250, null);
            Add("wings-sunset", "Крылья заката", 3, 600, null);
            Add("wings-autumn", "Осенние крылья", 3, 1200, null);
            Add("wings-ice", "Ледяные крылья", 3, 0, Winter);
            Add("wings-star", "Звёздные крылья", 3, 0, Stars);
            Add("weather-clear", "Без частиц", 4, 0, null);
            Add("weather-petals", "Лепестки на ветру", 4, 450, null);
            Add("weather-leaves", "Осенний ветер", 4, 750, null);
            Add("weather-rain", "Тихий дождь", 4, 1200, null);
            Add("weather-snow", "Мягкий снег", 4, 0, Winter);
            Add("weather-fireflies", "Танец светлячков", 4, 0, Stars);
            Add("apple-jade", "Нефритовый дракон", 0, 900, null);
            Add("apple-candy", "Карамельное", 0, 1050, null);
            Add("apple-sunset", "Солнечный Пип", 0, 1400, null);
            Add("hat-safari", "Панама исследователя", 1, 650, null);
            Add("hat-headphones", "Наушники", 1, 950, null);
            Add("hat-flowers", "Цветочный венок", 1, 750, null);
            Add("hat-earmuffs", "Тёплые наушники", 1, 0, Winter);
            Add("hat-halo", "Звёздный нимб", 1, 0, Stars);
            Add("trail-comet", "Хвост кометы", 2, 1400, null);
            Add("trail-petals", "Цветочный след", 2, 850, null);
            Add("trail-prism", "Радужные искры", 2, 1100, null);
            Add("wings-dragon", "Крылья дракончика", 3, 1800, null);
            Add("wings-butterfly", "Крылья бабочки", 3, 1400, null);
            Add("wings-aurora", "Крылья сияния", 3, 2000, null);
            Add("weather-pollen", "Солнечная пыль", 4, 650, null);
            Add("weather-embers", "Искры костра", 4, 1050, null);
            // New in the Unity version: looks that are earned through achievements and never sold.
            AddReward("trail-spark", "Искры чемпиона", 2, Achievements.TotalLeaves, 2);
            AddReward("hat-laurel", "Лавровый венок", 1, Achievements.BestRun, 3);
            AddReward("wings-gold", "Золотые крылья", 3, Achievements.GoalsDone, 2);
            AddReward("apple-gold", "Золотой Пип", 0, Achievements.TotalGates, 3);
            // Order inside a collection: apple, hat, wings, trail, weather.
            Collections = new[]
            {
                new Collection("explorer", "Искатель приключений", "apple-honey", "hat-cap", "wings-sunset", "trail-leaf", "weather-leaves"),
                new Collection("guardian", "Лесной ниндзя", "apple-green", "hat-ninja", "wings-leaf", "trail-heart", "weather-petals"),
                new Collection("tropical", "Тропический искатель", "apple-jade", "hat-safari", "wings-dragon", "trail-petals", "weather-pollen"),
                new Collection("festival", "Цветочный праздник", "apple-candy", "hat-flowers", "wings-butterfly", "trail-prism", "weather-petals"),
                new Collection("stargazer", "Ловец заката", "apple-sunset", "hat-headphones", "wings-aurora", "trail-comet", "weather-embers")
            };
        }

        private static void Add(string id, string title, int category, int price, string product)
        {
            Item item = new Item(id, title, Categories[category], price, product);
            Items.Add(item);
            ById[id] = item;
        }

        private static void AddReward(string id, string title, int category, int track, int steps)
        {
            Item item = new Item(id, title, Categories[category], 0, null, track, steps);
            Items.Add(item);
            ById[id] = item;
        }

        public static Item Find(string id)
        {
            Item item;
            return id != null && ById.TryGetValue(id, out item) ? item : null;
        }

        public static bool IsPermanent(string product)
        {
            return product == NoAds || product == Winter || product == Stars;
        }

        /// <summary>Leaves granted by a consumable product, 0 for anything else.</summary>
        public static int LeavesFor(string product)
        {
            switch (product)
            {
                case "applehop.leaves100": return 100;
                case "applehop.leaves550": return 550;
                case "applehop.leaves1400": return 1400;
                default: return 0;
            }
        }
    }
}
