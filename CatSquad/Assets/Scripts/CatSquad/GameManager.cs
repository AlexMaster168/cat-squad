using System.Collections.Generic;
using UnityEngine;

namespace CatSquad
{
    /// <summary>
    /// Точка входа: ангар (отряд, магазин котиков, прокачка корабля), запуск боя, итоги.
    /// Создаётся автоматически при нажатии Play в любой сцене.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager I;
        public SaveData save;

        enum Screen { Hangar, Battle, Result }
        enum Tab { Squad, Shop, Store, Ship, Kitchen }

        Screen screen = Screen.Hangar;
        Tab tab = Tab.Squad;
        Battle battle;
        int selectedStage = 1;
        int shipView;
        bool paused;
        Vector2 scroll;
        string toast;
        float toastT;
        readonly Dictionary<CatData, float> meowFace = new Dictionary<CatData, float>();

        // итоги боя
        bool resWin, resUnlocked;
        int resCoins, resKills, resStage;
        string resCats;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (FindFirstObjectByType<GameManager>() == null)
                new GameObject("Game").AddComponent<GameManager>();
        }

        void Awake()
        {
            if (I != null && I != this) { Destroy(gameObject); return; }
            I = this;
            Application.targetFrameRate = 60;
            Sfx.Init();
            save = SaveData.Load();
            selectedStage = save.maxStage;
            shipView = save.shipType;
            var cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = go.AddComponent<Camera>();
                go.AddComponent<AudioListener>();
            }
            cam.orthographic = true;
            cam.orthographicSize = 6f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(.03f, .02f, .08f);
            cam.transform.position = new Vector3(0, 0, -10);

            // игра всегда стартует в полноэкранном режиме (автотест — в окне)
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-autotest") < 0 && !Application.isEditor)
            {
                var res = UnityEngine.Screen.currentResolution;
                UnityEngine.Screen.SetResolution(res.width, res.height, FullScreenMode.FullScreenWindow);
            }
        }

        void ToggleFullscreen()
        {
            if (UnityEngine.Screen.fullScreen)
                UnityEngine.Screen.SetResolution(1280, 720, FullScreenMode.Windowed);
            else
            {
                var res = UnityEngine.Screen.currentResolution;
                UnityEngine.Screen.SetResolution(res.width, res.height, FullScreenMode.FullScreenWindow);
            }
        }

        void Update()
        {
            if (screen == Screen.Battle && Input.GetKeyDown(KeyCode.Escape)) SetPaused(!paused);
            if (screen == Screen.Battle && Input.GetKeyDown(KeyCode.M)) Sfx.Volume = Sfx.Volume > 0 ? 0 : .8f;
            if (Input.GetKeyDown(KeyCode.F11)) ToggleFullscreen();
            toastT -= Time.unscaledDeltaTime;
        }

        void SetPaused(bool p)
        {
            paused = p;
            Time.timeScale = p ? 0f : 1f;
        }

        void OnApplicationQuit() => save?.Save();

        // ================== игровая логика ==================

        void StartBattle()
        {
            if (save.CatsOnShip() == 0) { Toast("Посади хотя бы одного котика на корабль!"); return; }
            save.Save();
            battle = Battle.Begin(selectedStage, save);
            screen = Screen.Battle;
            Sfx.Meow(1f);
        }

        public void EndBattle(Battle b)
        {
            resWin = b.state == Battle.State.Won;
            resStage = b.stage;
            resKills = b.kills;
            resCoins = resWin ? b.coinsEarned + b.stageBonus : b.coinsEarned / 2;
            if (save.vipCollar) resCoins = Mathf.RoundToInt(resCoins * 1.25f);
            save.coins += resCoins;
            resUnlocked = resWin && b.stage == save.maxStage;
            if (resUnlocked) save.maxStage++;
            selectedStage = save.maxStage;

            var sb = new System.Text.StringBuilder();
            foreach (var c in b.ship.cats)
                sb.AppendLine($"{c.data.name} — ур. {c.data.level}, сбил: {c.kills}, усталость {Mathf.RoundToInt(c.data.fatigue)}%");
            resCats = sb.ToString();

            // отдых между боями: кто сидел в казарме — выспался, экипаж отдохнул чуть-чуть
            foreach (var c in save.cats) c.fatigue = Mathf.Max(0, c.fatigue - (c.onShip ? 20f : 100f));

            SetPaused(false);
            Destroy(b.gameObject);
            battle = null;
            screen = Screen.Result;
            save.Save();
        }

        void Toast(string s) { toast = s; toastT = 2.5f; }

        void BuyCat(int breed) => BuyCatFree(breed, Db.Breeds[breed].price, Random.value < .5f);

        void BuyCatFree(int breed, int price, bool female)
        {
            var b = Db.Breeds[breed];
            if (save.coins < price) { Toast("Не хватает монет!"); return; }
            save.coins -= price;
            var used = new HashSet<string>();
            foreach (var c in save.cats) used.Add(c.name);
            var pool = female ? Db.FemaleNames : Db.Names;
            string name = pool[Random.Range(0, pool.Length)];
            for (int i = 0; i < 40 && used.Contains(name); i++) name = pool[Random.Range(0, pool.Length)];
            if (used.Contains(name)) name += " " + (save.cats.Count + 1);
            var cat = new CatData { name = name, breed = breed, female = female, onShip = save.CatsOnShip() < save.Seats };
            save.cats.Add(cat);
            meowFace[cat] = Time.unscaledTime + .8f;
            Sfx.Meow(female ? 1.25f : 1.05f);
            Sfx.Play("coin", .7f);
            Toast($"{name} ({b.name}, {cat.Gender}) в отряде!" + (cat.onShip ? " Уже на борту." : " Отдыхает в казарме."));
            save.Save();
        }

        void BuyItem(Db.Item item, int n)
        {
            int cost = Db.ItemPrices[(int)item] * n;
            if (save.coins < cost) { Toast("Не хватает монет!"); return; }
            save.coins -= cost;
            save.AddItem(item, n);
            Sfx.Play("coin", .7f);
            if (item == Db.Item.Fish) Sfx.Meow(1.2f, .7f);
            save.Save();
        }

        void BuyVip(Db.Vip v)
        {
            int cost = Db.VipPrices[(int)v];
            if (save.HasVip(v) || save.coins < cost) { Toast("Не хватает монет!"); return; }
            if (v == Db.Vip.Sphynx)
            {
                BuyCatFree(Db.VipBreed, cost, Random.value < .5f);
            }
            else save.coins -= cost;
            save.SetVip(v);
            Sfx.Play("powerup", 1f);
            Sfx.Meow(.9f);
            Toast("VIP: " + Db.VipNames[(int)v] + " — твоё навсегда!");
            save.Save();
        }

        void Train(CatData c, int stat)
        {
            int lvl = stat == 0 ? c.dmgLvl : stat == 1 ? c.rateLvl : c.stamLvl;
            int cost = CatData.TrainCost(lvl);
            if (lvl >= Db.MaxStatLevel) return;
            if (c.fatigue > 70) { Toast($"{c.name} слишком устал для тренировки. Дай рыбки!"); Sfx.Meow(.8f); return; }
            if (save.coins < cost) { Toast("Не хватает монет!"); return; }
            save.coins -= cost;
            if (stat == 0) c.dmgLvl++; else if (stat == 1) c.rateLvl++; else c.stamLvl++;
            c.fatigue = Mathf.Min(100, c.fatigue + 25);
            meowFace[c] = Time.unscaledTime + .6f;
            Sfx.Play("powerup", .6f);
            Sfx.Meow(1.15f);
            save.Save();
        }

        void Feed(CatData c)
        {
            if (save.fish <= 0) { Toast("Рыбка закончилась — купи в магазине."); return; }
            save.fish--;
            c.fatigue = Mathf.Max(0, c.fatigue - 60);
            meowFace[c] = Time.unscaledTime + .8f;
            Sfx.Play("purr", 1f);
            Sfx.Meow(1.2f, .7f);
            save.Save();
        }

        /// <summary>Миска корма в ангаре: весь отряд без усталости.</summary>
        void FeedAllHangar()
        {
            if (save.bowls <= 0) { Toast("Мисок корма нет — купи на кухне."); return; }
            bool anyTired = save.cats.Exists(c => c.fatigue > 0);
            if (!anyTired) { Toast("Все котики и так бодрые!"); return; }
            save.bowls--;
            foreach (var c in save.cats) { c.fatigue = 0; meowFace[c] = Time.unscaledTime + .8f; }
            Sfx.Play("purr", 1f);
            Sfx.Meow(1.15f, .8f);
            Toast("Весь отряд наелся и полон сил!");
            save.Save();
        }

        void UpgradeShip(ShipUpgrade u)
        {
            int lvl = save.GetLevel(u);
            if (lvl >= Db.MaxLevel(u)) return;
            int cost = Db.UpgradeCost(u, lvl);
            if (save.coins < cost) { Toast("Не хватает монет!"); return; }
            save.coins -= cost;
            save.LevelUp(u);
            Sfx.Play("powerup", .8f);
            if (u == ShipUpgrade.Horn) Sfx.Meow(.5f, 1.2f);
            save.Save();
        }

        // ---------- хуки для AutoTest ----------
        public void DebugBuy(int breed) => BuyCat(breed);
        public void DebugUpgrade(ShipUpgrade u) => UpgradeShip(u);
        public void DebugTrain(int cat, int stat) => Train(save.cats[cat], stat);
        public void DebugTab(int t) => tab = (Tab)t;
        public void DebugStage(int s) => selectedStage = s;
        public void DebugStartBattle() => StartBattle();
        public void DebugBackToHangar() => screen = Screen.Hangar;
        public void DebugBuyItem(Db.Item i, int n) => BuyItem(i, n);
        public void DebugBuyVip(Db.Vip v) => BuyVip(v);
        public void DebugFeedAll() => FeedAllHangar();
        public void DebugClearToast() => toastT = 0;

        // ================== GUI ==================

        GUIStyle sTitle, sH, sText, sSmall, sBtn, sBigBtn, sCenter, sWorld, sBox;
        Texture2D white;
        float W;
        const float H = 720f;

        void InitStyles()
        {
            if (sTitle != null) return;
            white = Texture2D.whiteTexture;
            sTitle = new GUIStyle(GUI.skin.label) { fontSize = 44, fontStyle = FontStyle.Bold, normal = { textColor = new Color(1f, .8f, .35f) } };
            sH = new GUIStyle(GUI.skin.label) { fontSize = 24, fontStyle = FontStyle.Bold, normal = { textColor = Color.white } };
            sText = new GUIStyle(GUI.skin.label) { fontSize = 19, wordWrap = true, normal = { textColor = new Color(.9f, .9f, .95f) } };
            sSmall = new GUIStyle(sText) { fontSize = 16 };
            sCenter = new GUIStyle(sText) { alignment = TextAnchor.MiddleCenter };
            sBtn = new GUIStyle(GUI.skin.button) { fontSize = 17, wordWrap = true };
            sBigBtn = new GUIStyle(GUI.skin.button) { fontSize = 32, fontStyle = FontStyle.Bold };
            sWorld = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, clipping = TextClipping.Overflow };
            sBox = new GUIStyle(GUI.skin.box);
        }

        void OnGUI()
        {
            InitStyles();
            float scale = UnityEngine.Screen.height / H;
            W = UnityEngine.Screen.width / scale;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1));

            switch (screen)
            {
                case Screen.Hangar: DrawHangar(); break;
                case Screen.Battle: DrawBattleHud(scale); break;
                case Screen.Result: DrawResult(); break;
            }

            if (toastT > 0 && !string.IsNullOrEmpty(toast))
            {
                var r = new Rect(W / 2 - 320, 600, 640, 44);
                Fill(r, new Color(0, 0, 0, .8f));
                GUI.Label(r, toast, sCenter);
            }
        }

        void Fill(Rect r, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, white);
            GUI.color = old;
        }

        void Bar(Rect r, float v, Color c, string label = null)
        {
            Fill(r, new Color(0, 0, 0, .6f));
            Fill(new Rect(r.x + 1, r.y + 1, (r.width - 2) * Mathf.Clamp01(v), r.height - 2), c);
            if (label != null) GUI.Label(r, label, new GUIStyle(sSmall) { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.Min(16, (int)r.height - 2) });
        }

        void DrawSprite(Rect r, Sprite sp, Color tint)
        {
            if (sp == null) return;
            var tex = sp.texture;
            var tr = sp.textureRect;
            float aspect = tr.width / tr.height;
            var fit = r;
            if (r.width / r.height > aspect) { fit.width = r.height * aspect; fit.x += (r.width - fit.width) / 2; }
            else { fit.height = r.width / aspect; fit.y += (r.height - fit.height) / 2; }
            var uv = new Rect(tr.x / tex.width, tr.y / tex.height, tr.width / tex.width, tr.height / tex.height);
            var old = GUI.color;
            GUI.color = tint;
            GUI.DrawTextureWithTexCoords(fit, tex, uv);
            GUI.color = old;
        }

        void DrawBackdrop()
        {
            var sp = Art.Get("bg");
            var old = GUI.color;
            GUI.color = new Color(.6f, .6f, .75f);
            GUI.DrawTextureWithTexCoords(new Rect(0, 0, W, H), sp.texture,
                new Rect(Time.unscaledTime * .02f, 0, W / 256f, H / 256f));
            GUI.color = old;
        }

        Sprite CatFace(CatData c)
        {
            if (meowFace.TryGetValue(c, out var until) && Time.unscaledTime < until) return Art.Get("cat_meow");
            return Art.Get(c.fatigue > 70 ? "cat_tired" : "cat_idle");
        }

        static Color FatigueColor(float f) => Color.Lerp(new Color(.3f, .9f, .4f), new Color(1f, .3f, .2f), f / 100f);

        // ---------- ангар ----------

        void DrawHangar()
        {
            DrawBackdrop();
            DrawSprite(new Rect(20, 8, 60, 70), Art.Get("cat_hi"), Color.white);
            GUI.Label(new Rect(90, 10, 600, 60), "КОШАЧИЙ ОТРЯД", sTitle);
            GUI.Label(new Rect(W - 560, 18, 400, 40), $"Монеты: {save.coins}" + (save.vipCollar ? "  (VIP)" : ""), new GUIStyle(sH) { alignment = TextAnchor.UpperRight });
            // чит-кнопка: подкрутить монетки
            var oldBg = GUI.backgroundColor;
            GUI.backgroundColor = new Color(1f, .85f, .2f);
            if (GUI.Button(new Rect(W - 150, 14, 130, 38), "+1000 монет", sBtn)) { save.coins += 1000; Sfx.Play("coin", .8f); save.Save(); }
            GUI.backgroundColor = oldBg;
            if (GUI.Button(new Rect(W - 600, 14, 170, 38), UnityEngine.Screen.fullScreen ? "В окно [F11]" : "Полный экран [F11]", sBtn)) ToggleFullscreen();

            string[] names = { "Отряд", "Магазин котиков", "Лавка и VIP", "Корабль", "Кухня" };
            float tabW = Mathf.Min(200, (W - 40) / names.Length - 10);
            for (int i = 0; i < names.Length; i++)
            {
                var r = new Rect(20 + i * (tabW + 10), 75, tabW, 40);
                var st = new GUIStyle(sBtn) { fontSize = 21, fontStyle = (int)tab == i ? FontStyle.Bold : FontStyle.Normal };
                var old = GUI.backgroundColor;
                if ((int)tab == i) GUI.backgroundColor = new Color(1f, .8f, .4f);
                if (GUI.Button(r, names[i], st)) { tab = (Tab)i; scroll = Vector2.zero; }
                GUI.backgroundColor = old;
            }

            var area = new Rect(20, 125, W - 40, 500);
            Fill(area, new Color(0, 0, 0, .45f));
            switch (tab)
            {
                case Tab.Squad: DrawSquad(area); break;
                case Tab.Shop: DrawShop(area); break;
                case Tab.Store: DrawStore(area); break;
                case Tab.Ship: DrawShipTab(area); break;
                case Tab.Kitchen: DrawKitchen(area); break;
            }

            // нижняя панель: выбор этапа и запуск
            float y = 640;
            var lvl = Levels.Get(selectedStage);
            if (GUI.Button(new Rect(20, y, 40, 60), "<", sBigBtn)) selectedStage = Mathf.Max(1, selectedStage - 1);
            GUI.Label(new Rect(62, y - 4, 300, 68), $"Сектор {selectedStage}: {lvl.name}\nБосс: {Levels.BossTitle(selectedStage)}\n{lvl.desc}",
                new GUIStyle(sSmall) { fontSize = 15, alignment = TextAnchor.MiddleCenter });
            if (GUI.Button(new Rect(364, y, 40, 60), ">", sBigBtn)) selectedStage = Mathf.Min(save.maxStage, selectedStage + 1);

            // сложность
            var d = save.Diff;
            if (GUI.Button(new Rect(414, y, 30, 60), "<", sBtn)) { save.difficulty = Mathf.Max(0, save.difficulty - 1); save.Save(); }
            var dc = save.difficulty switch { 0 => new Color(.5f, 1f, .5f), 1 => Color.white, 2 => new Color(1f, .7f, .3f), _ => new Color(1f, .35f, .35f) };
            GUI.Label(new Rect(446, y, 190, 60), $"Сложность: {d.name}\n{d.desc}\nмонеты x{d.coins:0.#}",
                new GUIStyle(sSmall) { fontSize = 15, alignment = TextAnchor.MiddleCenter, normal = { textColor = dc } });
            if (GUI.Button(new Rect(638, y, 30, 60), ">", sBtn)) { save.difficulty = Mathf.Min(Db.Difficulties.Length - 1, save.difficulty + 1); save.Save(); }

            GUI.Label(new Rect(680, y - 4, W - 1020, 68),
                "WASD полёт · Shift рывок · E сирена · Пробел МЯУ · R ульты · 1-6 предметы · Esc пауза · M звук · F11 экран",
                new GUIStyle(sSmall) { fontSize = 14 });

            var old2 = GUI.backgroundColor;
            GUI.backgroundColor = new Color(1f, .55f, .3f);
            if (GUI.Button(new Rect(W - 330, y - 5, 310, 70), "В БОЙ!", sBigBtn)) StartBattle();
            GUI.backgroundColor = old2;
        }

        void DrawSquad(Rect area)
        {
            int onShip = save.CatsOnShip();
            GUI.Label(new Rect(area.x + 12, area.y + 6, 900, 30),
                $"На борту: {onShip} / {save.Seats} мест.   Кликни по котику — он мяукнет. Усталые котики стреляют хуже и засыпают в бою.", sSmall);

            float rowH = 132;
            var view = new Rect(0, 0, area.width - 30, save.cats.Count * rowH + 10);
            scroll = GUI.BeginScrollView(new Rect(area.x, area.y + 34, area.width, area.height - 40), scroll, view);
            for (int i = 0; i < save.cats.Count; i++)
            {
                var c = save.cats[i];
                var row = new Rect(8, i * rowH + 4, view.width - 8, rowH - 8);
                Fill(row, c.onShip ? new Color(.25f, .35f, .55f, .55f) : new Color(.2f, .2f, .25f, .5f));

                var portrait = new Rect(row.x + 6, row.y + 4, 86, row.height - 8);
                DrawSprite(portrait, CatFace(c), c.B.tint);
                if (c.female) DrawSprite(new Rect(portrait.x + 50, portrait.y + 4, 32, 32), Art.Get("bow"), Color.white);
                if (GUI.Button(portrait, GUIContent.none, GUIStyle.none))
                {
                    meowFace[c] = Time.unscaledTime + .6f;
                    Sfx.Meow(c.breed == 1 ? 1.25f : c.breed == 4 ? .8f : c.breed == Db.VipBreed ? 1.4f : 1.05f);
                }

                float x = row.x + 100;
                GUI.Label(new Rect(x, row.y + 2, 440, 32), $"{c.name} — {c.B.name}, {c.Gender}, ур. {c.level}", new GUIStyle(sH) { fontSize = 21, wordWrap = false, clipping = TextClipping.Clip });
                Bar(new Rect(x, row.y + 34, 200, 16), c.xp / (float)c.XpToNext, new Color(.4f, .6f, 1f), $"опыт {c.xp}/{c.XpToNext}");
                Bar(new Rect(x + 210, row.y + 34, 200, 16), c.fatigue / 100f, FatigueColor(c.fatigue), $"усталость {Mathf.RoundToInt(c.fatigue)}%");
                GUI.Label(new Rect(x, row.y + 54, 430, 56),
                    $"Урон {c.Damage:0.#}   Выстр/с {c.FireRate:0.##}   Выносл. {c.MaxStamina:0}\n{c.B.desc}", sSmall);
                GUI.Label(new Rect(x, row.y + 104, 430, 22), $"Ульта [R]: {c.B.ult}", new GUIStyle(sSmall) { fontSize = 15, normal = { textColor = new Color(1f, .82f, .35f) } });

                float bx = x + 440;
                bool canBoard = c.onShip || onShip < save.Seats;
                GUI.enabled = canBoard;
                if (GUI.Button(new Rect(bx, row.y + 6, 130, 44), c.onShip ? "Снять\nс корабля" : (canBoard ? "На корабль" : "Нет мест"), sBtn))
                {
                    c.onShip = !c.onShip;
                    if (c.onShip) Sfx.Meow(1.1f);
                    save.Save();
                }
                GUI.enabled = save.fish > 0 && c.fatigue > 0;
                if (GUI.Button(new Rect(bx, row.y + 58, 130, 56), $"Дать рыбку\n(есть {save.fish})", sBtn)) Feed(c);
                GUI.enabled = true;

                string[] st = { "Урон", "Скорострельн.", "Выносливость" };
                int[] lv = { c.dmgLvl, c.rateLvl, c.stamLvl };
                for (int k = 0; k < 3; k++)
                {
                    var r = new Rect(bx + 140 + k * 150, row.y + 6, 142, 108);
                    bool max = lv[k] >= Db.MaxStatLevel;
                    int cost = CatData.TrainCost(lv[k]);
                    GUI.enabled = !max && save.coins >= cost;
                    if (GUI.Button(r, max ? $"{st[k]}\nМАКС" : $"Тренировать\n{st[k]}\nур. {lv[k]} → {lv[k] + 1}\n{cost} монет", sBtn)) Train(c, k);
                    GUI.enabled = true;
                }
            }
            GUI.EndScrollView();
        }

        void DrawShop(Rect area)
        {
            int n = Db.VipBreed; // обычные породы; VIP-котик — во вкладке "Лавка и VIP"
            const int cols = 3;
            float cw = (area.width - 24 - (cols - 1) * 10) / cols, ch = 200;
            GUI.Label(new Rect(area.x + 12, area.y + 2, 900, 24), "Коты бьют на 10% сильнее, кошечки на 15% выносливее. Выбирай!", sSmall);
            int rows = (n + cols - 1) / cols;
            var view = new Rect(0, 0, area.width - 30, rows * (ch + 7));
            scroll = GUI.BeginScrollView(new Rect(area.x, area.y + 26, area.width, area.height - 30), scroll, view);
            cw = (view.width - 12 - (cols - 1) * 10) / cols;
            for (int i = 0; i < n; i++)
            {
                var card = new Rect(12 + (i % cols) * (cw + 10), (i / cols) * (ch + 7), cw, ch);
                Fill(card, new Color(.15f, .15f, .25f, .8f));
                var b = Db.Breeds[i];
                DrawSprite(new Rect(card.x + 6, card.y + 6, 100, ch - 12), Art.Get("cat_idle"), b.tint);
                float tx = card.x + 112, tw = cw - 120;
                GUI.Label(new Rect(tx, card.y + 4, tw, 28), $"{b.name} — {b.price}", new GUIStyle(sH) { fontSize = 21 });
                GUI.Label(new Rect(tx, card.y + 32, tw, 44), b.desc, new GUIStyle(sSmall) { fontSize = 15 });
                GUI.Label(new Rect(tx, card.y + 76, tw, 22), $"Урон {b.dmg}  Выстр/с {b.rate}  Выносл. {b.stamina}", new GUIStyle(sSmall) { fontSize = 14 });
                GUI.Label(new Rect(tx, card.y + 98, tw, 52), $"Ульта: {b.ult} — {b.ultDesc}", new GUIStyle(sSmall) { fontSize = 13, normal = { textColor = new Color(1f, .82f, .35f) } });
                GUI.enabled = save.coins >= b.price;
                var buyStyle = new GUIStyle(sBtn) { fontSize = 15, wordWrap = false };
                if (GUI.Button(new Rect(tx, card.yMax - 46, tw / 2 - 4, 40), "Купить кота", buyStyle)) BuyCatFree(i, b.price, false);
                if (GUI.Button(new Rect(tx + tw / 2 + 4, card.yMax - 46, tw / 2 - 4, 40), "Купить кошечку", buyStyle)) BuyCatFree(i, b.price, true);
                GUI.enabled = true;
            }
            GUI.EndScrollView();
        }

        void DrawStore(Rect area)
        {
            float half = (area.width - 36) / 2;
            // --- расходники ---
            var left = new Rect(area.x + 12, area.y + 8, half, area.height - 16);
            GUI.Label(new Rect(left.x, left.y, half, 30), "Лавка: расходники для боя", sH);
            for (int i = 0; i < Db.Gear.Length; i++)
                ItemCard(new Rect(left.x, left.y + 40 + i * 148, half, 138), Db.Gear[i]);
            GUI.Label(new Rect(left.x, left.y + 40 + Db.Gear.Length * 148, half, 60),
                "Еда для котиков (рыбка, миска корма, сливки, тунец) — на вкладке «Кухня».", sSmall);

            // --- VIP ---
            var right = new Rect(left.xMax + 12, area.y + 8, half, area.height - 16);
            GUI.Label(new Rect(right.x, right.y, half, 30), "VIP-товары (навсегда)", new GUIStyle(sH) { normal = { textColor = new Color(1f, .82f, .3f) } });
            for (int i = 0; i < 4; i++)
            {
                var v = (Db.Vip)i;
                bool owned = save.HasVip(v);
                var row = new Rect(right.x, right.y + 40 + i * 110, half, 102);
                Fill(row, owned ? new Color(.35f, .3f, .1f, .85f) : new Color(.25f, .2f, .08f, .8f));
                Fill(new Rect(row.x, row.y, 4, row.height), new Color(1f, .8f, .2f));
                var tint = v == Db.Vip.Sphynx ? Db.Breeds[Db.VipBreed].tint : Color.white;
                DrawSprite(new Rect(row.x + 12, row.y + 10, 80, 82), Art.Get(Db.VipIcons[i]), tint);
                GUI.Label(new Rect(row.x + 102, row.y + 6, half - 280, 30), Db.VipNames[i], new GUIStyle(sH) { fontSize = 21, normal = { textColor = new Color(1f, .85f, .4f) } });
                GUI.Label(new Rect(row.x + 102, row.y + 36, half - 280, 62), Db.VipDescs[i], sSmall);
                int price = Db.VipPrices[i];
                GUI.enabled = !owned && save.coins >= price;
                if (GUI.Button(new Rect(row.xMax - 160, row.y + 26, 150, 50), owned ? "КУПЛЕНО" : $"Купить за {price}", sBtn)) BuyVip(v);
                GUI.enabled = true;
            }
        }

        void ItemCard(Rect row, Db.Item item)
        {
            int i = (int)item;
            Fill(row, new Color(.15f, .15f, .25f, .8f));
            DrawSprite(new Rect(row.x + 10, row.y + 20, 90, 90), Art.Get(Db.ItemIcons[i]), Color.white);
            float tw = row.width - 280;
            GUI.Label(new Rect(row.x + 112, row.y + 8, tw, 30), $"{Db.ItemNames[i]}   [{i + 1}]", sH);
            GUI.Label(new Rect(row.x + 112, row.y + 38, tw, 98), Db.ItemDescs[i] + $"\nУ тебя: {save.ItemCount(item)}", sSmall);
            int price = Db.ItemPrices[i];
            GUI.enabled = save.coins >= price;
            if (GUI.Button(new Rect(row.xMax - 160, row.y + 20, 150, 44), $"Купить за {price}", sBtn)) BuyItem(item, 1);
            GUI.enabled = save.coins >= price * 5;
            if (GUI.Button(new Rect(row.xMax - 160, row.y + 72, 150, 44), $"x5 за {price * 5}", sBtn)) BuyItem(item, 5);
            GUI.enabled = true;
        }

        void DrawKitchen(Rect area)
        {
            float half = (area.width - 36) / 2;
            GUI.Label(new Rect(area.x + 12, area.y + 6, area.width - 24, 30), "Кухня: жратва для котиков — снимает усталость", sH);
            for (int i = 0; i < Db.Food.Length; i++)
                ItemCard(new Rect(area.x + 12 + (i % 2) * (half + 12), area.y + 42 + (i / 2) * 146, half, 138), Db.Food[i]);

            // накормить весь отряд прямо в ангаре
            var bot = new Rect(area.x + 12, area.y + 342, area.width - 24, area.height - 352);
            Fill(bot, new Color(.2f, .15f, .1f, .8f));
            float avg = 0; int tired = 0;
            foreach (var c in save.cats) { avg += c.fatigue; if (c.fatigue > 70) tired++; }
            if (save.cats.Count > 0) avg /= save.cats.Count;
            DrawSprite(new Rect(bot.x + 10, bot.y + 10, 120, bot.height - 20), Art.Get("food_bowl"), Color.white);
            GUI.Label(new Rect(bot.x + 140, bot.y + 10, bot.width - 520, 30), "Общий обед", sH);
            Bar(new Rect(bot.x + 140, bot.y + 46, 300, 18), avg / 100f, FatigueColor(avg), $"средняя усталость отряда {Mathf.RoundToInt(avg)}%");
            GUI.Label(new Rect(bot.x + 140, bot.y + 70, bot.width - 520, 60),
                $"Котиков: {save.cats.Count}, сильно устали: {tired}. Одна миска корма — и весь отряд снова свеженький. Мисок: {save.bowls}.", sSmall);
            GUI.enabled = save.bowls > 0 && avg > 0;
            var old = GUI.backgroundColor;
            GUI.backgroundColor = new Color(1f, .7f, .35f);
            if (GUI.Button(new Rect(bot.xMax - 360, bot.y + 20, 340, bot.height - 40), $"НАКОРМИТЬ ВСЕХ\n(миска корма, есть {save.bowls})", new GUIStyle(sBtn) { fontSize = 20, fontStyle = FontStyle.Bold }))
                FeedAllHangar();
            GUI.backgroundColor = old;
            GUI.enabled = true;
        }

        void DrawShipTab(Rect area)
        {
            // превью выбранного (или просматриваемого) корабля с экипажем
            var def = Db.Ships[shipView];
            bool isCurrent = shipView == save.shipType;
            var pv = new Rect(area.x + 20, area.y + 10, 380, 320);
            Fill(pv, new Color(0, 0, 0, .35f));
            var c = pv.center;
            float k = 270f / (def.length * 1.6f); // пикселей на юнит — чтобы влезал любой корабль
            var shipSp = Art.Get(def.sprite, "ship_0");
            float len = def.length * k, span = len * shipSp.bounds.size.y / shipSp.bounds.size.x;
            DrawSprite(new Rect(c.x - len / 2, c.y - span / 2, len, span), shipSp, Color.white);
            int seats = isCurrent ? save.Seats : Mathf.Min(def.baseSeats + save.seatsLvl, def.maxSeats);
            int seat = 0;
            foreach (var cat in save.cats)
            {
                if (!cat.onShip || seat >= seats) continue;
                var s = Ship.Seat(seat++, def.length);
                float ch = .85f * k, cwid = ch * .75f;
                var r = new Rect(c.x + s.x * k - cwid / 2, c.y - s.y * k - ch / 2, cwid, ch);
                DrawSprite(r, CatFace(cat), cat.B.tint);
                if (cat.female) DrawSprite(new Rect(r.x + cwid * .55f, r.y, ch * .3f, ch * .3f), Art.Get("bow"), Color.white);
            }
            for (; seat < seats; seat++)
            {
                var s = Ship.Seat(seat, def.length);
                GUI.Label(new Rect(c.x + s.x * k - 30, c.y - s.y * k - 15, 60, 30), "пусто", new GUIStyle(sCenter) { fontSize = 14 });
            }
            // выбор корабля
            float sy = pv.yMax + 6;
            if (GUI.Button(new Rect(pv.x, sy, 36, 80), "<", sBtn)) shipView = (shipView + Db.Ships.Length - 1) % Db.Ships.Length;
            if (GUI.Button(new Rect(pv.xMax - 36, sy, 36, 80), ">", sBtn)) shipView = (shipView + 1) % Db.Ships.Length;
            GUI.Label(new Rect(pv.x + 40, sy, pv.width - 80, 26), def.name + (isCurrent ? "  (твой)" : ""), new GUIStyle(sH) { fontSize = 21, alignment = TextAnchor.UpperCenter });
            GUI.Label(new Rect(pv.x + 40, sy + 24, pv.width - 80, 56),
                $"{def.desc}\nМест: {def.baseSeats}→{def.maxSeats}  Корпус: {def.hp}  Скорость: {def.speed}",
                new GUIStyle(sSmall) { fontSize = 14, alignment = TextAnchor.UpperCenter });
            bool owned = save.OwnsShip(shipView);
            GUI.enabled = !isCurrent && (owned || save.coins >= def.price);
            string label = isCurrent ? "Ты на нём летаешь" : owned ? "Пересесть" : $"Купить за {def.price}";
            if (GUI.Button(new Rect(pv.x, sy + 86, pv.width / 2 - 4, 44), label, sBtn))
            {
                if (!owned) { save.coins -= def.price; save.ownedShips |= 1 << shipView; Sfx.Play("powerup", .8f); }
                save.SelectShip(shipView);
                Sfx.Meow(.55f, 1.2f);
                Toast($"Экипаж пересел на «{def.name}»!");
                save.Save();
            }
            GUI.enabled = true;
            if (GUI.Button(new Rect(pv.x + pv.width / 2 + 4, sy + 86, pv.width / 2 - 4, 44), "Мяукнуть кораблём!", sBtn))
            {
                Sfx.Meow(.5f, 1.3f);
                Sfx.Play("horn", .7f, .8f);
            }

            float x = pv.xMax + 30, y = area.y + 20;
            foreach (ShipUpgrade u in System.Enum.GetValues(typeof(ShipUpgrade)))
            {
                int lvl = save.GetLevel(u), max = Db.MaxLevel(u);
                var row = new Rect(x, y, area.xMax - x - 20, 100);
                Fill(row, new Color(.15f, .15f, .25f, .8f));
                GUI.Label(new Rect(row.x + 12, row.y + 8, 500, 30), $"{Db.UpgradeName(u)}   ур. {lvl}/{max}", sH);
                GUI.Label(new Rect(row.x + 12, row.y + 40, row.width - 260, 56), UpgradeInfo(u), sSmall);
                bool isMax = lvl >= max || (u == ShipUpgrade.Seats && save.Seats >= save.Ship.maxSeats);
                int cost = Db.UpgradeCost(u, lvl);
                GUI.enabled = !isMax && save.coins >= cost;
                if (GUI.Button(new Rect(row.xMax - 230, row.y + 20, 215, 60), isMax ? "МАКСИМУМ" : $"Улучшить\n{cost} монет", sBtn)) UpgradeShip(u);
                GUI.enabled = true;
                y += 112;
            }
        }

        string UpgradeInfo(ShipUpgrade u) => u switch
        {
            ShipUpgrade.Hull => $"Прочность корпуса: {save.MaxHull:0} (след. +45)",
            ShipUpgrade.Engine => $"Скорость: {save.ShipSpeed:0.0} (след. +0.9)",
            ShipUpgrade.Seats => $"Мест для котиков: {save.Seats} (предел «{save.Ship.name}»: {save.Ship.maxSeats}). Больше котиков — стреляют посменно, пока другие спят.",
            _ => $"Корабль громко мяукает: урон {save.HornDamage:0}, радиус {save.HornRadius:0.0}, перезарядка {save.HornCooldown:0.0} с. Сносит вражеские пули."
        };

        // ---------- бой ----------

        void DrawBattleHud(float scale)
        {
            var b = battle;
            if (b == null) return;
            var cam = U.Cam;

            // всплывающие надписи
            foreach (var t in b.texts)
            {
                var sp = cam.WorldToScreenPoint(t.pos);
                var p = new Vector2(sp.x / scale, (UnityEngine.Screen.height - sp.y) / scale);
                var col = t.color; col.a = 1f - Mathf.Clamp01((t.t - t.life * .6f) / (t.life * .4f));
                sWorld.fontSize = Mathf.RoundToInt(t.size * 1.2f);
                sWorld.normal.textColor = new Color(0, 0, 0, col.a * .8f);
                GUI.Label(new Rect(p.x - 299, p.y - 19, 600, 40), t.text, sWorld);
                sWorld.normal.textColor = col;
                GUI.Label(new Rect(p.x - 300, p.y - 20, 600, 40), t.text, sWorld);
            }

            // полоски усталости над котиками
            if (b.ship != null && b.ship.Alive)
                foreach (var c in b.ship.cats)
                {
                    var sp = cam.WorldToScreenPoint(c.transform.position + Vector3.up * .42f);
                    var p = new Vector2(sp.x / scale, (UnityEngine.Screen.height - sp.y) / scale);
                    Bar(new Rect(p.x - 20, p.y - 4, 40, 6), c.data.fatigue / 100f, FatigueColor(c.data.fatigue));
                }

            // шкала здоровья прямо над кораблём
            if (b.ship != null && b.ship.Alive)
            {
                var sp = cam.WorldToScreenPoint(b.ship.transform.position + Vector3.down * 1.75f);
                var p = new Vector2(sp.x / scale, (UnityEngine.Screen.height - sp.y) / scale);
                float hpk = b.ship.hp / b.ship.maxHp;
                Bar(new Rect(p.x - 55, p.y, 110, 12), hpk, Color.Lerp(new Color(1f, .25f, .2f), new Color(.3f, 1f, .4f), hpk), Mathf.CeilToInt(b.ship.hp) + "");
                if (b.ship.shield > 0) Bar(new Rect(p.x - 55, p.y + 13, 110, 6), b.ship.shield / b.ship.maxShield, new Color(.5f, .75f, 1f));
            }

            // левая панель (становится прозрачной, если корабль залетел под неё)
            var ship = b.ship;
            var hud = new Rect(10, 10, 390, 250);
            var guiOld = GUI.color;
            if (ship != null)
            {
                var ssp = cam.WorldToScreenPoint(ship.transform.position);
                var sp2 = new Vector2(ssp.x / scale, (UnityEngine.Screen.height - ssp.y) / scale);
                if (sp2.x < hud.xMax + 90 && sp2.y < hud.yMax + 70) GUI.color = new Color(1, 1, 1, .3f);
            }
            Fill(hud, new Color(0, 0, 0, .5f));
            float ly = 12;
            GUI.Label(new Rect(20, ly, 380, 30), $"Сектор {b.stage}   Волна {b.wave}/{b.totalWaves}" + (b.bossSpawned ? "   БОСС" : ""), sH); ly += 34;
            Bar(new Rect(20, ly, 370, 22), ship.hp / ship.maxHp, new Color(.3f, .8f, 1f), $"Корпус {Mathf.CeilToInt(ship.hp)} / {ship.maxHp:0}"); ly += 26;
            Bar(new Rect(20, ly, 182, 20), 1f - Mathf.Clamp01(ship.hornTimer / ship.hornCooldown), new Color(1f, .8f, .3f),
                ship.hornTimer <= 0 ? "[E] Мяу-сирена!" : "сирена...");
            Bar(new Rect(208, ly, 182, 20), 1f - Mathf.Clamp01(ship.rallyTimer / Ship.RallyCooldown), new Color(.5f, 1f, 1f),
                ship.rallyTimer <= 0 ? "[Пробел] Боевое МЯУ" : "вдохновение..."); ly += 24;
            Bar(new Rect(20, ly, 182, 20), 1f - Mathf.Clamp01(ship.dashTimer / Ship.DashCooldown), new Color(.8f, .6f, 1f),
                ship.dashTimer <= 0 ? "[Shift] Рывок" : "рывок...");
            if (ship.maxShield > 0) Bar(new Rect(208, ly, 182, 20), ship.shield / ship.maxShield, new Color(.5f, .7f, 1f), "Щит " + Mathf.CeilToInt(ship.shield));
            ly += 24;
            GUI.Label(new Rect(20, ly, 380, 26), $"Монеты: +{b.coinsEarned}    Сбито: {b.kills}" + (b.rageT > 0 ? "   ЯРОСТЬ!" : ""), sText); ly += 26;
            var noWrap = new GUIStyle(sSmall) { wordWrap = false };
            GUI.Label(new Rect(20, ly, 380, 22), $"[1] Рыбка x{save.fish}  [2] Ремонт x{save.repairKits}  [3] Мята x{save.catnip}", noWrap); ly += 21;
            GUI.Label(new Rect(20, ly, 380, 22), $"[4] Корм x{save.bowls}  [5] Сливки x{save.cream}  [6] Тунец x{save.tuna}", noWrap); ly += 22;
            int ready = 0;
            foreach (var c in ship.cats) if (c.UltReady) ready++;
            GUI.Label(new Rect(20, ly, 380, 22),
                (ready > 0 ? $"[R] УЛЬТА готова у {ready}!" : "[R] ульты заряжаются...") + (b.creamT > 0 ? $"   сытость {b.creamT:0}с" : ""),
                new GUIStyle(noWrap) { fontStyle = FontStyle.Bold, normal = { textColor = ready > 0 ? new Color(1f, .85f, .3f) : new Color(.7f, .7f, .7f) } }); ly += 22;
            GUI.Label(new Rect(20, ly, 380, 22), $"{b.level.name} · {b.diff.name}", new GUIStyle(noWrap) { normal = { textColor = new Color(.8f, .8f, 1f) } });
            GUI.color = guiOld;
            if (b.combo >= 3)
            {
                sWorld.fontSize = 22 + Mathf.Min(b.combo, 20);
                sWorld.normal.textColor = new Color(1f, .8f, .2f);
                GUI.Label(new Rect(W / 2 - 200, 50, 400, 40), $"КОМБО x{b.combo}!  монеты x{b.ComboMul:0.0}", sWorld);
            }

            // босс
            for (int i = 0; i < b.bosses.Count; i++)
            {
                var bs = b.bosses[i];
                if (bs == null) continue;
                float bw = b.bosses.Count > 1 ? 290 : 600;
                var r = new Rect(Mathf.Max(W / 2 - 300, 420) + i * (bw + 20), 14, bw, 26);
                Bar(r, bs.hp / bs.maxHp, new Color(.9f, .2f, .3f), bs.title);
            }

            // экипаж
            int n = ship.cats.Count;
            float rh = n > 5 ? 24 : 38;
            var panel = new Rect(W - 290, H - 20 - n * rh - 8, 280, n * rh + 8);
            Fill(panel, new Color(0, 0, 0, .5f));
            for (int i = 0; i < n; i++)
            {
                var c = ship.cats[i];
                float y = panel.y + 6 + i * rh;
                var ultCol = c.UltReady ? Color.Lerp(new Color(1f, .7f, .1f), new Color(1f, 1f, .6f), Mathf.PingPong(Time.unscaledTime * 3f, 1f)) : new Color(.85f, .65f, .2f);
                if (c.UltReady) Fill(new Rect(panel.x + 2, y - 2, panel.width - 4, rh - 2), new Color(1f, .8f, .2f, .18f));
                DrawSprite(new Rect(panel.x + 6, y, rh * .7f, rh - 4), Art.Get(c.sleeping ? "cat_tired" : "cat_idle"), c.data.B.tint);
                if (rh > 30)
                {
                    GUI.Label(new Rect(panel.x + 36, y - 3, 240, 22), $"{c.data.name} ур.{c.data.level}" + (c.sleeping ? "  Zzz" : c.UltReady ? "  УЛЬТА!" : ""), sSmall);
                    Bar(new Rect(panel.x + 36, y + 18, 235, 9), c.data.fatigue / 100f, FatigueColor(c.data.fatigue));
                    Bar(new Rect(panel.x + 36, y + 28, 235, 6), c.ult, ultCol);
                }
                else
                {
                    GUI.Label(new Rect(panel.x + 26, y - 2, 150, 22), $"{c.data.name} {c.data.level}" + (c.sleeping ? " Zzz" : c.UltReady ? " ★" : ""), new GUIStyle(sSmall) { fontSize = 14 });
                    Bar(new Rect(panel.x + 170, y + 2, 102, 8), c.data.fatigue / 100f, FatigueColor(c.data.fatigue));
                    Bar(new Rect(panel.x + 170, y + 11, 102, 5), c.ult, ultCol);
                }
                // клик по котику в панели — его личная ульта
                if (!paused && GUI.Button(new Rect(panel.x, y - 2, panel.width, rh), GUIContent.none, GUIStyle.none)) c.TryUlt();
            }

            if (paused)
            {
                Fill(new Rect(0, 0, W, H), new Color(0, 0, 0, .6f));
                GUI.Label(new Rect(0, 220, W, 60), "ПАУЗА", new GUIStyle(sTitle) { alignment = TextAnchor.MiddleCenter });
                if (GUI.Button(new Rect(W / 2 - 150, 310, 300, 56), "Продолжить", sBigBtn)) SetPaused(false);
                if (GUI.Button(new Rect(W / 2 - 150, 380, 300, 56), "Сбежать в ангар", sBtn))
                {
                    SetPaused(false);
                    b.Lose();
                }
            }
        }

        void DrawResult()
        {
            DrawBackdrop();
            var r = new Rect(W / 2 - 360, 90, 720, 540);
            Fill(r, new Color(0, 0, 0, .7f));
            DrawSprite(new Rect(r.x + 20, r.y + 20, 150, 200), Art.Get(resWin ? "cat_meow" : "cat_tired"), Db.Breeds[0].tint);
            GUI.Label(new Rect(r.x + 190, r.y + 30, 520, 60), resWin ? $"Сектор {resStage} зачищен!" : $"Поражение в секторе {resStage}", sTitle);
            GUI.Label(new Rect(r.x + 190, r.y + 100, 520, 120),
                $"Заработано монет: {resCoins}" + (resWin ? " (с бонусом за этап)" : " (половина — котики спасали шкуру)") +
                $"\nСбито пришельцев: {resKills}" +
                (resUnlocked ? $"\nОткрыт этап {save.maxStage}!" : resWin ? "" : "\nПрокачай котиков и корабль и попробуй снова."), sText);
            GUI.Label(new Rect(r.x + 30, r.y + 230, 660, 240), "Экипаж:\n" + resCats, sSmall);
            if (GUI.Button(new Rect(r.x + 210, r.yMax - 80, 300, 60), "В ангар", sBigBtn))
            {
                screen = Screen.Hangar;
                Sfx.Meow(1f);
            }
        }
    }
}
