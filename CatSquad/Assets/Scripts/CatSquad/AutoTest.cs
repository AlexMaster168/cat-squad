using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace CatSquad
{
    /// <summary>
    /// Автопрогон для проверки билда: запуск с аргументом -autotest [-shots папка].
    /// Проходит все секторы (волны + босс), лавку, VIP, расходники и полную победу.
    /// Пишет autotest.txt и errors.txt, делает скриншоты. В обычной игре не активен.
    /// </summary>
    public class AutoTest : MonoBehaviour
    {
        string dir;
        int errors;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Check()
        {
            var args = Environment.GetCommandLineArgs();
            if (Array.IndexOf(args, "-autotest") < 0) return;
            SaveData.Key = "CatSquadSave_autotest";
            SaveData.Wipe();
            Application.runInBackground = true;
            var go = new GameObject("AutoTest");
            DontDestroyOnLoad(go);
            var t = go.AddComponent<AutoTest>();
            int i = Array.IndexOf(args, "-shots");
            t.dir = i >= 0 && i + 1 < args.Length ? args[i + 1] : Application.persistentDataPath;
            Directory.CreateDirectory(t.dir);
        }

        void OnEnable() => Application.logMessageReceived += OnLog;
        void OnDisable() => Application.logMessageReceived -= OnLog;

        void OnLog(string msg, string stack, LogType type)
        {
            if (type == LogType.Exception || type == LogType.Error)
            {
                errors++;
                File.AppendAllText(Path.Combine(dir, "errors.txt"), type + ": " + msg + "\n" + stack + "\n");
            }
        }

        void Log(string s)
        {
            Debug.Log("[AutoTest] " + s);
            File.AppendAllText(Path.Combine(dir, "autotest.txt"), $"{Time.realtimeSinceStartup:0.0}s {s}\n");
        }

        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, name + ".png"));
            yield return null;
        }

        // у Unity уничтоженный объект == null, поэтому сравниваем аккуратно
        readonly HashSet<int> castBreeds = new HashSet<int>();

        static bool Live(Battle b) => b != null && ReferenceEquals(Battle.I, b);

        void Check(bool ok, string what)
        {
            Log((ok ? "OK   " : "FAIL ") + what);
            if (!ok) errors++;
        }

        IEnumerator Start()
        {
            yield return null;
            var gm = GameManager.I;
            var s = gm.save;
            Log("hangar, coins=" + s.coins + " cats=" + s.cats.Count);

            // ---------- магазин, лавка, VIP ----------
            s.coins = 20000;
            gm.DebugUpgrade(ShipUpgrade.Seats); gm.DebugUpgrade(ShipUpgrade.Seats);
            gm.DebugBuy(5); // механик
            gm.DebugBuy(2); gm.DebugBuy(3);
            gm.DebugBuy(6); gm.DebugBuy(7); gm.DebugBuy(8); gm.DebugBuy(9); // ракетчик, огнемётчик, медик, миномётчик
            gm.DebugBuy(1); gm.DebugBuy(4); // снежок, мейн-кун — чтобы прогнать ульты всех пород
            gm.DebugUpgrade(ShipUpgrade.Seats); gm.DebugUpgrade(ShipUpgrade.Seats); gm.DebugUpgrade(ShipUpgrade.Seats); gm.DebugUpgrade(ShipUpgrade.Seats);
            foreach (var c in s.cats) if (s.CatsOnShip() < s.Seats) c.onShip = true;
            gm.DebugUpgrade(ShipUpgrade.Horn);
            gm.DebugBuyItem(Db.Item.Fish, 5); gm.DebugBuyItem(Db.Item.Repair, 5); gm.DebugBuyItem(Db.Item.Catnip, 5);
            int before = s.coins;
            gm.DebugBuyVip(Db.Vip.Collar); gm.DebugBuyVip(Db.Vip.Shield); gm.DebugBuyVip(Db.Vip.Scratcher); gm.DebugBuyVip(Db.Vip.Sphynx);
            Check(before - s.coins == 1500 + 1800 + 1200 + 2000, "VIP prices charged: " + (before - s.coins));
            Check(s.vipCollar && s.vipShield && s.vipScratcher && s.vipSphynx, "VIP flags set");
            Check(s.cats.Exists(c => c.breed == Db.VipBreed), "VIP sphynx cat in squad");
            Check(s.cats.Exists(c => c.breed == 5 && c.onShip), "mechanic on ship");
            Check(s.cats.Exists(c => c.female) && s.cats.Exists(c => !c.female), "both cats and female cats in squad");
            Check(s.Seats == 5, "Kotolet seats capped at 5: " + s.Seats);
            Check(s.fish == 7 && s.repairKits == 5 && s.catnip == 5, $"items fish={s.fish} repair={s.repairKits} catnip={s.catnip}");
            foreach (var c in s.cats) if (s.CatsOnShip() < s.Seats) c.onShip = true;
            // ---------- кухня ----------
            int f0 = s.coins;
            gm.DebugBuyItem(Db.Item.Bowl, 5); gm.DebugBuyItem(Db.Item.Cream, 5); gm.DebugBuyItem(Db.Item.Tuna, 5);
            Check(f0 - s.coins == 5 * (70 + 55 + 90), "food prices charged: " + (f0 - s.coins));
            Check(s.bowls == 5 && s.cream == 5 && s.tuna == 5, $"food bowls={s.bowls} cream={s.cream} tuna={s.tuna}");
            foreach (var c in s.cats) c.fatigue = 90;
            gm.DebugFeedAll();
            Check(s.bowls == 4 && s.cats.TrueForAll(c => c.fatigue == 0), "feed-all bowl clears fatigue of whole squad");
            gm.DebugFeedAll();
            Check(s.bowls == 4, "feed-all not wasted when nobody is tired");
            var allBreeds = new HashSet<int>();
            foreach (var c in s.cats) allBreeds.Add(c.breed);
            Check(allBreeds.Count == Db.Breeds.Length, "squad has every breed: " + allBreeds.Count);
            int c0 = s.coins; gm.DebugBuyVip(Db.Vip.Collar);
            Check(s.coins == c0, "VIP cannot be bought twice");
            Log($"squad: {s.cats.Count} cats, onShip={s.CatsOnShip()}/{s.Seats}");
            yield return new WaitForSecondsRealtime(.3f);
            gm.DebugClearToast();
            yield return Shot("01_squad");
            gm.DebugTab(1); yield return new WaitForSecondsRealtime(.2f); yield return Shot("02_shop");
            gm.DebugTab(2); yield return new WaitForSecondsRealtime(.2f); yield return Shot("03_store");
            gm.DebugTab(3); yield return new WaitForSecondsRealtime(.2f); yield return Shot("04_ship");
            gm.DebugTab(4); yield return new WaitForSecondsRealtime(.2f); yield return Shot("05_kitchen");
            gm.DebugTab(0);

            // ---------- все секторы: волны + босс ----------
            s.maxStage = 12;
            for (int stage = 1; stage <= 11; stage++)
            {
                s.difficulty = stage % Db.Difficulties.Length; // заодно гоняем все сложности
                s.SelectShip(stage % Db.Ships.Length); s.ownedShips = 31; // и все корабли
                // экипаж по кругу — чтобы каждая порода (и VIP-сфинкс) полетала и выпустила ульту
                foreach (var c in s.cats) c.onShip = false;
                for (int k = 0; k < s.cats.Count && s.CatsOnShip() < s.Seats; k++) s.cats[(k + stage * 3) % s.cats.Count].onShip = true;
                gm.DebugStage(stage);
                gm.DebugStartBattle();
                var b = Battle.I;
                b.ship.maxHp = 100000; b.ship.hp = 50000; // бессмертие, но механику есть что чинить
                Time.timeScale = 3f;
                var seen = new HashSet<EnemyKind>();
                float t0 = Time.realtimeSinceStartup;
                bool usedItems = false, usedUlts = false;
                if (stage == 4)
                {
                    // таран: недобитый враг за кораблём должен врезаться, отнять HP и погибнуть
                    yield return new WaitForSeconds(.5f);
                    var rp = b.ship.transform.position;
                    var ram = Enemy.Spawn(EnemyKind.Grunt, new Vector2(rp.x + .2f, rp.y > 0 ? rp.y - 5f : rp.y + 5f), stage);
                    ram.hp = ram.maxHp = 1e7f;
                    float hp0 = b.ship.hp, tr = Time.realtimeSinceStartup, tg = Time.time;
                    bool shotRam = false;
                    while (ram != null && Time.realtimeSinceStartup - tr < 4f)
                    {
                        if (!shotRam && ram.ramming && Time.time - tg > .3f) { shotRam = true; yield return Shot("12_ram"); }
                        yield return null;
                    }
                    Check(ram == null && b.ship.hp < hp0, $"ram: enemy crashed into ship and died, hull {hp0:0} -> {b.ship.hp:0}");
                }
                while (Time.realtimeSinceStartup - t0 < 7f && Live(b))
                {
                    foreach (var e in b.enemies) if (e != null) seen.Add(e.kind);
                    var p = b.ship.transform.position;
                    p.y = Mathf.Sin(Time.time * .7f) * (U.HalfH - 2f);
                    b.ship.transform.position = p;
                    if (b.ship.hornTimer <= 0 && b.enemies.Count > 3) b.ship.Horn();
                    if (!usedItems && Time.realtimeSinceStartup - t0 > 3f)
                    {
                        usedItems = true;
                        b.UseItem(Db.Item.Fish); b.UseItem(Db.Item.Repair); b.UseItem(Db.Item.Catnip);
                        if (stage <= 3) { b.UseItem(Db.Item.Bowl); b.UseItem(Db.Item.Cream); b.UseItem(Db.Item.Tuna); }
                        b.ship.Dash(Vector2.up); b.ship.Rally();
                    }
                    if (usedItems && !usedUlts && Time.realtimeSinceStartup - t0 > 4.5f)
                    {
                        usedUlts = true;
                        int awake = 0;
                        var breeds = new List<string>();
                        foreach (var c in b.ship.cats) { c.ult = 1f; if (!c.sleeping) { awake++; breeds.Add(c.data.B.ult); castBreeds.Add(c.data.breed); } }
                        int cast = b.CastUlts();
                        Check(cast == awake && cast > 0, $"sector {stage}: ults cast {cast}/{awake} ({string.Join(", ", breeds)})");
                        if (stage == 3) { yield return new WaitForSeconds(.25f); yield return Shot("11_ults"); }
                    }
                    yield return null;
                }
                if (stage == 3) yield return Shot("10_battle_s3");
                b.DebugSkipToBoss();
                float tb = Time.realtimeSinceStartup;
                while (b.bosses.Count == 0 && Time.realtimeSinceStartup - tb < 5f) yield return null;
                Check(b.bosses.Count == (b.level.twins ? 2 : 1), $"sector {stage} '{b.level.name}' [{b.diff.name}] boss: {Levels.BossTitle(stage)} x{b.bosses.Count}");
                tb = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - tb < 5f && Live(b))
                {
                    foreach (var e in b.enemies) if (e != null) seen.Add(e.kind);
                    yield return null;
                }
                yield return Shot($"2{stage:00}_boss");
                // половина HP — проверяем фазу ярости, потом добиваем
                foreach (var bs in b.bosses.ToArray()) if (bs != null) bs.Damage(bs.maxHp * .6f, null, true);
                yield return new WaitForSecondsRealtime(1.5f);
                foreach (var bs in b.bosses.ToArray()) if (bs != null) bs.Damage(1e9f, null, true);
                Log($"  ship={s.Ship.name} seats={s.Seats} crew={b.ship.cats.Count}");
                Log($"  enemies seen: {string.Join(",", seen)}; combo={b.combo} kills={b.kills} hp={b.ship.hp:0}");
                float tw = Time.realtimeSinceStartup;
                while (Live(b) && Time.realtimeSinceStartup - tw < 30f)
                {
                    for (int i = b.enemies.Count - 1; i >= 0; i--) if (b.enemies[i] != null) b.enemies[i].Damage(1e9f, null, true);
                    yield return null;
                }
                Check(!Live(b), $"sector {stage} finished (win)");
                Time.timeScale = 1f;
                gm.DebugBackToHangar();
                yield return null;
            }

            Check(castBreeds.Count == Db.Breeds.Length, "ults of every breed were cast: " + castBreeds.Count + "/" + Db.Breeds.Length);

            // ---------- честный бой: сектор 1, сложность Котёнок ----------
            s.difficulty = 1;
            s.SelectShip(0);
            gm.DebugStage(1);
            gm.DebugStartBattle();
            var fb = Battle.I;
            Time.timeScale = 3f;
            float tf = Time.realtimeSinceStartup;
            int coinsBefore = s.coins;
            while (Live(fb) && Time.realtimeSinceStartup - tf < 120f)
            {
                var p = fb.ship.transform.position;
                p.y = Mathf.Sin(Time.time * .7f) * (U.HalfH - 2f);
                fb.ship.transform.position = p;
                if (fb.ship.hornTimer <= 0 && fb.enemies.Count > 3) fb.ship.Horn();
                if (fb.ship.dashTimer <= 0 && fb.hostileBullets.Count > 6) fb.ship.Dash(Vector2.down);
                if (fb.ship.hp < fb.ship.maxHp * .4f) fb.UseItem(Db.Item.Repair);
                yield return null;
            }
            Time.timeScale = 1f;
            yield return new WaitForSecondsRealtime(.5f);
            Log($"honest battle: earned {s.coins - coinsBefore} coins");
            yield return Shot("30_result");

            // ---------- поражение ----------
            gm.DebugBackToHangar();
            gm.DebugStage(2);
            gm.DebugStartBattle();
            var lb = Battle.I;
            yield return new WaitForSecondsRealtime(1f);
            lb.ship.shield = 0;
            lb.ship.Damage(999999);
            float tl = Time.realtimeSinceStartup;
            while (Live(lb) && Time.realtimeSinceStartup - tl < 10f) yield return null;
            Check(!Live(lb), "lose path ends battle");
            gm.DebugBackToHangar();
            yield return Shot("40_hangar_end");
            Log("ERRORS=" + errors);
            yield return new WaitForSecondsRealtime(.5f);
            Application.Quit();
        }
    }
}
