using System;
using System.Collections.Generic;
using UnityEngine;

namespace CatSquad
{
    public enum CatSkill { Single, Rapid, Pierce, Spread, Double, Vip, Repair, Homing, Flame, Medic, Bomb }

    public class Breed
    {
        public string name, desc, ult, ultDesc;
        public Color tint;
        public int price;
        public float dmg, rate, stamina;
        public CatSkill skill;
        public bool vip;
    }

    public enum ShipUpgrade { Hull, Engine, Seats, Horn }

    public class ShipDef
    {
        public string name, desc, sprite;
        public int price, baseSeats, maxSeats;
        public float hp, speed, length;
    }

    public static class Db
    {
        public static readonly Breed[] Breeds =
        {
            new Breed { name = "Рыжик", desc = "Рыжий бандит. Надёжный стрелок.", tint = new Color(1f, .62f, .25f),
                price = 60, dmg = 10, rate = 2.5f, stamina = 100, skill = CatSkill.Single, ult = "Рыжий шквал", ultDesc = "Веер из 20 лазеров перед собой." },
            new Breed { name = "Снежок", desc = "Пулемётчик: быстро, но слабо. Быстро устаёт.", tint = new Color(.95f, .97f, 1f),
                price = 140, dmg = 5, rate = 6f, stamina = 120, skill = CatSkill.Rapid, ult = "Снежная буря", ultDesc = "Замораживает всех врагов на 3 с и сдувает вражеские пули." },
            new Breed { name = "Черныш", desc = "Снайпер: пули пробивают врагов насквозь.", tint = new Color(.38f, .36f, .45f),
                price = 200, dmg = 30, rate = 0.9f, stamina = 90, skill = CatSkill.Pierce, ult = "Рельсотрон", ultDesc = "Сквозной луч через весь экран: огромный урон по линии, броня не спасает." },
            new Breed { name = "Пушок", desc = "Дробовик: веер из трёх пуль.", tint = new Color(.65f, .75f, .95f),
                price = 280, dmg = 8, rate = 1.7f, stamina = 140, skill = CatSkill.Spread, ult = "Кольцо когтей", ultDesc = "Два кольца пуль во все стороны." },
            new Breed { name = "Мейн-кун", desc = "Ветеран: двойной залп и огромная выносливость.", tint = new Color(.7f, .5f, .32f),
                price = 480, dmg = 15, rate = 2.2f, stamina = 220, skill = CatSkill.Double, ult = "Рёв вожака", ultDesc = "Весь экипаж в боевом МЯУ, усталость −40%." },
            new Breed { name = "Котик-Механик", desc = "Чинит корпус в бою, а в простое кидает ключи.", tint = new Color(1f, .88f, .4f),
                price = 350, dmg = 4, rate = 1.2f, stamina = 160, skill = CatSkill.Repair, ult = "Капремонт", ultDesc = "Чинит половину корпуса и сносит вражеские пули." },
            new Breed { name = "Сиамец", desc = "Ракетчик: самонаводящиеся ракеты, сами находят цель.", tint = new Color(1f, .93f, .8f),
                price = 380, dmg = 13, rate = 1.6f, stamina = 120, skill = CatSkill.Homing, ult = "Ракетный рой", ultDesc = "12 самонаводящихся ракет." },
            new Breed { name = "Бенгал", desc = "Огнемётчик: огромный урон, но только вблизи.", tint = new Color(.95f, .78f, .42f),
                price = 420, dmg = 5, rate = 9f, stamina = 150, skill = CatSkill.Flame, ult = "Огненная нова", ultDesc = "Взрыв пламени вокруг корабля: жжёт всех, кто рядом." },
            new Breed { name = "Вислоухая", desc = "Медик: мурлычет и снимает усталость всему экипажу.", tint = new Color(.8f, .72f, 1f),
                price = 400, dmg = 5, rate = 1.5f, stamina = 180, skill = CatSkill.Medic, ult = "Колыбельная", ultDesc = "Усталость всего экипажа в ноль, спящие просыпаются, остальным +25% ульты." },
            new Breed { name = "Перс", desc = "Миномётчик: снаряды взрываются и бьют по площади.", tint = new Color(.92f, .9f, .78f),
                price = 520, dmg = 20, rate = .8f, stamina = 140, skill = CatSkill.Bomb, ult = "Ковровая бомбардировка", ultDesc = "Бомбы падают на 8 врагов сразу, урон по площади." },
            new Breed { name = "Космо-Сфинкс", desc = "VIP: два пробивных лазера, броня врагов не помеха.", tint = new Color(1f, .78f, .85f),
                price = 2000, dmg = 18, rate = 2.4f, stamina = 200, skill = CatSkill.Vip, vip = true, ult = "Космический лазер", ultDesc = "Бьёт по всем врагам на экране, игнорирует броню." },
        };

        public const int VipBreed = 10;

        // ---------- корабли: разная вместимость ----------
        public static readonly ShipDef[] Ships =
        {
            new ShipDef { name = "Котолёт", desc = "Стартовый кораблик. Надёжный и уютный.", sprite = "ship_0",
                price = 0, baseSeats = 2, maxSeats = 5, hp = 100, speed = 5f, length = 2f },
            new ShipDef { name = "Разведчик Шустрик", desc = "Очень быстрый, но тесный и хрупкий.", sprite = "ship_1",
                price = 400, baseSeats = 1, maxSeats = 3, hp = 75, speed = 6.8f, length = 1.7f },
            new ShipDef { name = "Фрегат Мурлыка", desc = "Просторный и крепкий середнячок.", sprite = "ship_2",
                price = 1200, baseSeats = 3, maxSeats = 7, hp = 150, speed = 4.6f, length = 2.3f },
            new ShipDef { name = "Крейсер Когтище", desc = "Бронированный кошачий дом.", sprite = "ship_3",
                price = 2600, baseSeats = 4, maxSeats = 8, hp = 230, speed = 4.1f, length = 2.5f },
            new ShipDef { name = "Ковчег Девяти Жизней", desc = "Огромный и медленный. Влезает целый кошачий приют.", sprite = "ship_4",
                price = 5000, baseSeats = 6, maxSeats = 10, hp = 320, speed = 3.6f, length = 2.8f },
        };

        // ---------- сложность ----------
        public class Difficulty
        {
            public string name, desc;
            public float enemyHp, enemyDmg, spawnRate, count, coins;
        }

        public static readonly Difficulty[] Difficulties =
        {
            new Difficulty { name = "Песочница", desc = "Просто погладить котиков", enemyHp = .35f, enemyDmg = .25f, spawnRate = .6f, count = .6f, coins = .6f },
            new Difficulty { name = "Котёнок", desc = "Для разминки лапок", enemyHp = .6f, enemyDmg = .5f, spawnRate = .75f, count = .8f, coins = .8f },
            new Difficulty { name = "Нормально", desc = "Как задумано", enemyHp = 1f, enemyDmg = 1f, spawnRate = 1f, count = 1f, coins = 1f },
            new Difficulty { name = "Хардкор", desc = "Пришельцы злее, монет больше", enemyHp = 1.5f, enemyDmg = 1.4f, spawnRate = 1.25f, count = 1.2f, coins = 1.4f },
            new Difficulty { name = "Кошмар", desc = "Только для Мейн-кунов", enemyHp = 2.2f, enemyDmg = 2f, spawnRate = 1.5f, count = 1.4f, coins = 2f },
            new Difficulty { name = "Апокалипсис", desc = "Девять жизней не хватит", enemyHp = 3.2f, enemyDmg = 2.8f, spawnRate = 1.8f, count = 1.6f, coins = 3f },
        };

        // ---------- лавка: расходники (используются в бою клавишами 1/2/3) ----------
        // клавиша в бою = (int)item + 1
        public enum Item { Fish, Repair, Catnip, Bowl, Cream, Tuna }

        public static readonly string[] ItemNames = { "Рыбка", "Ремкомплект", "Кошачья мята", "Миска корма", "Сливки", "Тунец" };
        public static readonly string[] ItemIcons = { "fish", "pickup_repair", "item_catnip", "food_bowl", "food_cream", "food_tuna" };
        public static readonly int[] ItemPrices = { 25, 40, 60, 70, 55, 90 };
        public static readonly string[] ItemDescs =
        {
            "В ангаре: −60% усталости одному котику. В бою [1]: −35% усталости всему экипажу.",
            "В бою [2]: +40 к прочности корпуса.",
            "В бою [3]: кошачья ярость на 8 секунд — все стреляют в 1.5 раза быстрее.",
            "В ангаре: снимает ВСЮ усталость всему отряду. В бою [4]: экипаж полностью бодр, спящие просыпаются.",
            "В бою [5]: 15 секунд котики сыты и вообще не устают.",
            "В бою [6]: −50% усталости всем и +50% заряда ульты."
        };
        public static readonly Item[] Food = { Item.Fish, Item.Bowl, Item.Cream, Item.Tuna };
        public static readonly Item[] Gear = { Item.Repair, Item.Catnip };

        // ---------- VIP (вечные покупки за монеты) ----------
        public enum Vip { Collar, Scratcher, Shield, Sphynx }

        public static readonly string[] VipNames = { "Золотой ошейник", "Королевская когтеточка", "Силовое поле", "VIP-котик: Космо-Сфинкс" };
        public static readonly string[] VipIcons = { "vip_collar", "vip_scratcher", "vip_shield", "cat_idle" };
        public static readonly int[] VipPrices = { 1500, 1200, 1800, 2000 };
        public static readonly string[] VipDescs =
        {
            "+25% монет за каждый бой. Навсегда.",
            "Котики устают на 25% медленнее. Навсегда.",
            "Корабль начинает каждую волну со щитом на 60 урона.",
            "Эксклюзивная порода: два пробивных лазера и игнор брони."
        };

        public static readonly string[] Names =
        {
            "Барсик", "Мурзик", "Васька", "Пушистик", "Тимоша", "Кузя", "Симба", "Маркиз", "Борис", "Персик",
            "Фантик", "Граф", "Котлета", "Пельмень", "Шпрота", "Рамзес", "Тигр", "Леопольд", "Оскар", "Филя"
        };

        public static readonly string[] FemaleNames =
        {
            "Мурка", "Луна", "Багира", "Соня", "Ириска", "Муся", "Белла", "Кнопка", "Пуша", "Ласка",
            "Зефирка", "Маркиза", "Ночка", "Дуся", "Клёпа", "Плюшка", "Масяня", "Тучка", "Шанель", "Вишенка"
        };

        public const int MaxStatLevel = 10;
        public const int MaxShipLevel = 5;

        public static string UpgradeName(ShipUpgrade u) => u switch
        {
            ShipUpgrade.Hull => "Корпус (прочность)",
            ShipUpgrade.Engine => "Двигатель (скорость)",
            ShipUpgrade.Seats => "Места для котиков",
            ShipUpgrade.Horn => "Мяу-сирена (E)",
            _ => u.ToString()
        };

        public static int MaxLevel(ShipUpgrade u) => u == ShipUpgrade.Seats ? 6 : MaxShipLevel;

        public static int UpgradeCost(ShipUpgrade u, int lvl) => u switch
        {
            ShipUpgrade.Seats => 180 * (lvl + 1),
            ShipUpgrade.Horn => 120 * (lvl + 1),
            _ => 90 * (lvl + 1)
        };
    }

    [Serializable]
    public class CatData
    {
        public string name;
        public int breed;
        public int level = 1;
        public int xp;
        public float fatigue; // 0..100
        public int dmgLvl, rateLvl, stamLvl;
        public bool onShip;
        public bool female; // кошечка: +15% выносливости; кот: +10% урона

        public Breed B => Db.Breeds[breed];
        public string Gender => female ? "кошечка" : "кот";
        public float Damage => B.dmg * (1f + 0.12f * (level - 1) + 0.25f * dmgLvl) * (female ? 1f : 1.1f);
        public float FireRate => B.rate * (1f + 0.04f * (level - 1) + 0.12f * rateLvl);
        public float MaxStamina => B.stamina * (1f + 0.08f * (level - 1) + 0.25f * stamLvl) * (female ? 1.15f : 1f);
        public int XpToNext => 40 + 35 * level;
        public static int TrainCost(int lvl) => 50 + 40 * lvl;

        /// <returns>true если котик апнул уровень</returns>
        public bool AddXp(int amount)
        {
            xp += amount;
            bool up = false;
            while (xp >= XpToNext)
            {
                xp -= XpToNext;
                level++;
                up = true;
            }
            return up;
        }
    }

    [Serializable]
    public class SaveData
    {
        public int coins = 150;
        public int fish = 2;
        public int maxStage = 1;
        public int hullLvl, engineLvl, seatsLvl, hornLvl;
        public int difficulty = 2;
        public int shipType;
        public int ownedShips = 1; // битовая маска купленных кораблей
        public int repairKits, catnip;
        public int bowls, cream, tuna;
        public bool vipCollar, vipScratcher, vipShield, vipSphynx;

        public Db.Difficulty Diff => Db.Difficulties[Mathf.Clamp(difficulty, 0, Db.Difficulties.Length - 1)];

        public int ItemCount(Db.Item i) => i switch
        {
            Db.Item.Fish => fish,
            Db.Item.Repair => repairKits,
            Db.Item.Catnip => catnip,
            Db.Item.Bowl => bowls,
            Db.Item.Cream => cream,
            _ => tuna
        };

        public void AddItem(Db.Item i, int n)
        {
            switch (i)
            {
                case Db.Item.Fish: fish += n; break;
                case Db.Item.Repair: repairKits += n; break;
                case Db.Item.Catnip: catnip += n; break;
                case Db.Item.Bowl: bowls += n; break;
                case Db.Item.Cream: cream += n; break;
                default: tuna += n; break;
            }
        }

        public bool HasVip(Db.Vip v) => v switch
        {
            Db.Vip.Collar => vipCollar,
            Db.Vip.Scratcher => vipScratcher,
            Db.Vip.Shield => vipShield,
            _ => vipSphynx
        };

        public void SetVip(Db.Vip v)
        {
            switch (v)
            {
                case Db.Vip.Collar: vipCollar = true; break;
                case Db.Vip.Scratcher: vipScratcher = true; break;
                case Db.Vip.Shield: vipShield = true; break;
                default: vipSphynx = true; break;
            }
        }
        public List<CatData> cats = new List<CatData>();

        public static string Key = "CatSquadSave_v1";

        public ShipDef Ship => Db.Ships[Mathf.Clamp(shipType, 0, Db.Ships.Length - 1)];
        public bool OwnsShip(int i) => (ownedShips & (1 << i)) != 0;
        public int Seats => Mathf.Min(Ship.baseSeats + seatsLvl, Ship.maxSeats);
        public float MaxHull => Ship.hp + 45 * hullLvl;
        public float ShipSpeed => Ship.speed + 0.9f * engineLvl;

        /// <summary>Пересадка на другой корабль: лишние котики идут в казарму.</summary>
        public void SelectShip(int i)
        {
            shipType = i;
            int n = 0;
            foreach (var c in cats)
                if (c.onShip && ++n > Seats) c.onShip = false;
        }
        public float HornDamage => 40 + 30 * hornLvl;
        public float HornRadius => 3f + 0.5f * hornLvl;
        public float HornCooldown => 12f - 1.2f * hornLvl;

        public int GetLevel(ShipUpgrade u) => u switch
        {
            ShipUpgrade.Hull => hullLvl,
            ShipUpgrade.Engine => engineLvl,
            ShipUpgrade.Seats => seatsLvl,
            _ => hornLvl
        };

        public void LevelUp(ShipUpgrade u)
        {
            switch (u)
            {
                case ShipUpgrade.Hull: hullLvl++; break;
                case ShipUpgrade.Engine: engineLvl++; break;
                case ShipUpgrade.Seats: seatsLvl++; break;
                default: hornLvl++; break;
            }
        }

        public int CatsOnShip()
        {
            int n = 0;
            foreach (var c in cats) if (c.onShip) n++;
            return n;
        }

        public static SaveData NewGame()
        {
            var s = new SaveData();
            s.cats.Add(new CatData { name = "Барсик", breed = 0, onShip = true });
            return s;
        }

        public static SaveData Load()
        {
            if (!PlayerPrefs.HasKey(Key)) return NewGame();
            try
            {
                var s = JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(Key));
                if (s == null || s.cats == null) return NewGame();
                if (s.difficulty < 0 || s.difficulty >= Db.Difficulties.Length) s.difficulty = 2;
                if (s.shipType < 0 || s.shipType >= Db.Ships.Length) s.shipType = 0;
                s.ownedShips |= 1;
                return s;
            }
            catch (Exception)
            {
                return NewGame();
            }
        }

        public void Save()
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(this));
            PlayerPrefs.Save();
        }

        public static void Wipe() => PlayerPrefs.DeleteKey(Key);
    }
}
