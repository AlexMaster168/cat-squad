using UnityEngine;

namespace CatSquad
{
    public class LevelDef
    {
        public string name, desc, bg;
        public Color bgTint = Color.white;
        public EnemyKind[] roster;
        public int boss;      // тип босса (см. Enemy.BossNames)
        public bool twins;    // два босса сразу
    }

    /// <summary>
    /// Сюжетные секторы: у каждого свой набор врагов и свой босс. После 10-го — бесконечный космос.
    /// </summary>
    public static class Levels
    {
        public static readonly LevelDef[] All =
        {
            new LevelDef { name = "Орбита Дома", desc = "Первые разведчики пришельцев.", bg = "bg_darkPurple",
                roster = new[] { EnemyKind.Grunt, EnemyKind.Grunt, EnemyKind.Meteor }, boss = 0 },
            new LevelDef { name = "Пояс астероидов", desc = "Камни, которые раскалываются на куски.", bg = "bg_black", bgTint = new Color(1f, .9f, .8f),
                roster = new[] { EnemyKind.Meteor, EnemyKind.Splitter, EnemyKind.Splitter, EnemyKind.Zigzag }, boss = 3 },
            new LevelDef { name = "Туманность Зигзаг", desc = "Рои мелких истребителей летают строем.", bg = "bg_purple",
                roster = new[] { EnemyKind.Zigzag, EnemyKind.Swarm, EnemyKind.Swarm, EnemyKind.Grunt }, boss = 4 },
            new LevelDef { name = "Застава пришельцев", desc = "Стрелки и бронированные корабли. Броню ломает мяу-сирена!", bg = "bg_darkPurple", bgTint = new Color(1f, .8f, .8f),
                roster = new[] { EnemyKind.Shooter, EnemyKind.Armored, EnemyKind.Grunt, EnemyKind.Shooter }, boss = 1 },
            new LevelDef { name = "Минное поле", desc = "Минёры и камикадзе. Не зевай!", bg = "bg_black", bgTint = new Color(.8f, 1f, .8f),
                roster = new[] { EnemyKind.MineLayer, EnemyKind.Kamikaze, EnemyKind.Zigzag, EnemyKind.MineLayer }, boss = 5 },
            new LevelDef { name = "Ледяной сектор", desc = "Снайперы, телепортёры и ледяные пули, замедляющие корабль.", bg = "bg_blue",
                roster = new[] { EnemyKind.Sniper, EnemyKind.Armored, EnemyKind.Teleporter, EnemyKind.Sniper }, boss = 6 },
            new LevelDef { name = "Собачья станция", desc = "Тараны и лекари. Сначала сбивай лекарей!", bg = "bg_purple", bgTint = new Color(1f, .85f, .7f),
                roster = new[] { EnemyKind.Charger, EnemyKind.Healer, EnemyKind.Shooter, EnemyKind.Charger }, boss = 7 },
            new LevelDef { name = "Кладбище кораблей", desc = "Здесь живёт кот, предавший отряд...", bg = "bg_black", bgTint = new Color(.75f, 1f, .75f),
                roster = new[] { EnemyKind.Teleporter, EnemyKind.Tank, EnemyKind.Kamikaze, EnemyKind.Splitter }, boss = 2 },
            new LevelDef { name = "Тёмная сторона", desc = "Всё злее. И боссов двое.", bg = "bg_black", bgTint = new Color(.7f, .7f, 1f),
                roster = new[] { EnemyKind.Sniper, EnemyKind.Healer, EnemyKind.Armored, EnemyKind.Charger, EnemyKind.MineLayer }, boss = 8, twins = true },
            new LevelDef { name = "Логово Императора", desc = "Финал. Император Пылесос хочет засосать всех котиков.", bg = "bg_darkPurple", bgTint = new Color(1f, .6f, .9f),
                roster = new[] { EnemyKind.Tank, EnemyKind.Swarm, EnemyKind.Teleporter, EnemyKind.Healer, EnemyKind.Charger, EnemyKind.Sniper, EnemyKind.Armored }, boss = 9 },
        };

        static readonly EnemyKind[] Everyone =
        {
            EnemyKind.Grunt, EnemyKind.Zigzag, EnemyKind.Shooter, EnemyKind.Kamikaze, EnemyKind.Tank, EnemyKind.Meteor,
            EnemyKind.Splitter, EnemyKind.Sniper, EnemyKind.MineLayer, EnemyKind.Healer, EnemyKind.Swarm,
            EnemyKind.Armored, EnemyKind.Teleporter, EnemyKind.Charger
        };

        static readonly string[] Bgs = { "bg_darkPurple", "bg_black", "bg_purple", "bg_blue" };

        public static LevelDef Get(int stage)
        {
            if (stage <= All.Length) return All[Mathf.Max(0, stage - 1)];
            // бесконечный космос: каждый этап — свой случайный, но стабильный набор
            var rnd = new System.Random(stage * 7919);
            var roster = new EnemyKind[5];
            for (int i = 0; i < roster.Length; i++) roster[i] = Everyone[rnd.Next(Everyone.Length)];
            int boss = rnd.Next(10);
            return new LevelDef
            {
                name = "Бесконечный космос " + (stage - All.Length),
                desc = "Случайные враги, случайный босс. Насколько далеко долетит отряд?",
                bg = Bgs[rnd.Next(Bgs.Length)],
                bgTint = Color.HSVToRGB((float)rnd.NextDouble(), .25f, 1f),
                roster = roster, boss = boss, twins = boss == 8
            };
        }

        public static string BossTitle(int stage)
        {
            var l = Get(stage);
            return l.twins ? "Близнецы-Тарелки" : Enemy.BossNames[l.boss];
        }
    }
}
