using System.Collections.Generic;
using UnityEngine;

namespace CatSquad
{
    public class FloatText
    {
        public Vector3 pos;
        public string text;
        public Color color;
        public int size;
        public float t, life = 1.2f;
    }

    /// <summary>Один бой (сектор): несколько волн пришельцев и босс(ы) в конце.</summary>
    public class Battle : MonoBehaviour
    {
        public enum State { Running, Won, Lost }

        public static Battle I;
        public State state = State.Running;
        public Ship ship;
        public SaveData save;
        public LevelDef level;
        public Db.Difficulty diff;
        public readonly List<Enemy> enemies = new List<Enemy>();
        public readonly List<Enemy> bosses = new List<Enemy>();
        public readonly List<Bullet> hostileBullets = new List<Bullet>();
        public readonly List<FloatText> texts = new List<FloatText>();
        public int stage, coinsEarned, kills, wave, totalWaves, stageBonus;
        public float rageT, swarmClock, creamT;
        public bool bossSpawned;
        public int combo;
        float comboT;
        public float ComboMul => 1f + Mathf.Min(combo, 20) * .1f; // до x3 монет

        readonly Queue<EnemyKind> queue = new Queue<EnemyKind>();
        float spawnT, waveBreak = 1.5f, endTimer;
        Transform bg;
        float bgTile;

        public float FatigueMul => creamT > 0 ? 0f : save.vipScratcher ? .75f : 1f;

        public static Battle Begin(int stage, SaveData save)
        {
            var go = new GameObject("Battle");
            var b = go.AddComponent<Battle>();
            I = b;
            b.save = save;
            b.stage = stage;
            b.level = Levels.Get(stage);
            b.diff = save.Diff;
            b.totalWaves = Mathf.Min(2 + (stage + 1) / 2, 6);
            b.MakeBackground();
            b.ship = Ship.Create(save, go.transform);
            Time.timeScale = 1f;
            b.Text(new Vector3(0, 3.2f), $"Сектор {stage}: {b.level.name}", new Color(1f, .85f, .4f), 36, 2.5f);
            return b;
        }

        void OnDestroy()
        {
            if (I == this) I = null;
            if (U.Cam != null) U.Cam.transform.position = new Vector3(0, 0, -10);
        }

        void MakeBackground()
        {
            var sp = Art.Get(level.bg, "bg_darkPurple");
            var sr = U.MakeSprite("Background", sp, Vector3.zero, sp.bounds.size.y, -100, transform);
            sr.drawMode = SpriteDrawMode.Tiled;
            bgTile = sp.bounds.size.x;
            sr.size = new Vector2(U.HalfW * 2 + bgTile * 2, U.HalfH * 2 + bgTile);
            bg = sr.transform;
            sr.color = level.bgTint * .9f;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            swarmClock += dt;
            if (bg != null)
            {
                var p = bg.position;
                p.x -= dt * 1.2f;
                if (p.x < -bgTile) p.x += bgTile;
                bg.position = p;
            }
            rageT -= dt;
            creamT -= dt;
            comboT -= dt;
            if (comboT <= 0) combo = 0;

            for (int i = texts.Count - 1; i >= 0; i--)
            {
                texts[i].t += dt;
                texts[i].pos += Vector3.up * dt * .8f;
                if (texts[i].t > texts[i].life) texts.RemoveAt(i);
            }

            if (state != State.Running)
            {
                endTimer -= Time.unscaledDeltaTime;
                if (endTimer <= 0) GameManager.I.EndBattle(this);
                return;
            }

            if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1)) UseItem(Db.Item.Fish);
            if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2)) UseItem(Db.Item.Repair);
            if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3)) UseItem(Db.Item.Catnip);
            if (Input.GetKeyDown(KeyCode.Alpha4) || Input.GetKeyDown(KeyCode.Keypad4)) UseItem(Db.Item.Bowl);
            if (Input.GetKeyDown(KeyCode.Alpha5) || Input.GetKeyDown(KeyCode.Keypad5)) UseItem(Db.Item.Cream);
            if (Input.GetKeyDown(KeyCode.Alpha6) || Input.GetKeyDown(KeyCode.Keypad6)) UseItem(Db.Item.Tuna);
            if (Input.GetKeyDown(KeyCode.R)) CastUlts();

            bosses.RemoveAll(x => x == null);

            if (queue.Count > 0)
            {
                spawnT -= dt;
                if (spawnT <= 0)
                {
                    spawnT = Mathf.Max(.35f, .95f - stage * .04f) * Random.Range(.7f, 1.3f) / diff.spawnRate;
                    var kind = queue.Dequeue();
                    var pos = new Vector2(U.HalfW + 1f, Random.Range(-U.HalfH + 1f, U.HalfH - 1f));
                    if (kind == EnemyKind.Swarm) SpawnSwarm(pos);
                    else Enemy.Spawn(kind, pos, stage);
                }
            }
            else if (enemies.Count == 0)
            {
                waveBreak -= dt;
                if (waveBreak <= 0) NextWave();
            }
        }

        /// <summary>Рой: пять мелких истребителей клином.</summary>
        public void SpawnSwarm(Vector2 pos)
        {
            pos.y = Mathf.Clamp(pos.y, -U.HalfH + 2.5f, U.HalfH - 2.5f);
            Vector2[] v = { new Vector2(0, 0), new Vector2(.6f, .6f), new Vector2(.6f, -.6f), new Vector2(1.2f, 1.2f), new Vector2(1.2f, -1.2f) };
            foreach (var o in v) Enemy.Spawn(EnemyKind.Swarm, pos + o, stage);
        }

        void NextWave()
        {
            waveBreak = 2f;
            if (wave < totalWaves)
            {
                wave++;
                BuildWave();
                Text(new Vector3(0, 2.5f), "Волна " + wave + " / " + totalWaves, Color.white, 34, 2f);
                ship.RestoreShield();
            }
            else if (!bossSpawned)
            {
                bossSpawned = true;
                ship.RestoreShield();
                if (level.twins)
                {
                    var a = Enemy.Spawn(EnemyKind.Boss, new Vector2(U.HalfW + 3f, 2.6f), stage, 8);
                    var b = Enemy.Spawn(EnemyKind.Boss, new Vector2(U.HalfW + 3f, -2.6f), stage, 8);
                    a.twinSign = 1; b.twinSign = -1;
                    b.title = "Тарелка-Близнец II";
                    bosses.Add(a); bosses.Add(b);
                }
                else bosses.Add(Enemy.Spawn(EnemyKind.Boss, new Vector2(U.HalfW + 3f, 0), stage, level.boss));
                Sfx.Play("boss_alarm", 1f);
                Text(new Vector3(0, 2.5f), "БОСС: " + Levels.BossTitle(stage) + "!", new Color(1f, .35f, .35f), 40, 3f);
                foreach (var c in ship.cats) c.Meow(true);
            }
            else Win();
        }

        void BuildWave()
        {
            int count = Mathf.Min(30, Mathf.RoundToInt((5 + 2 * stage + 2 * wave) * diff.count));
            var r = level.roster;
            for (int i = 0; i < count; i++)
            {
                // в первой волне — только первые типы сектора, дальше — весь состав
                int avail = Mathf.Clamp(1 + wave, 1, r.Length);
                var k = r[Random.Range(0, avail)];
                queue.Enqueue(k);
                if (k == EnemyKind.Swarm) i += 3; // рой = 5 врагов
            }
        }

        public Enemy NearestEnemy(Vector3 from)
        {
            Enemy best = null;
            float bestD = float.MaxValue;
            foreach (var e in enemies)
            {
                if (e == null || e.hp <= 0) continue;
                var p = e.transform.position;
                if (p.x > U.HalfW + .2f || (p.x < from.x - 1.5f && !e.ramming)) continue;
                float d = (p - from).sqrMagnitude;
                if (e.ramming) d *= .3f; // таранщик — первая цель
                if (e.kind == EnemyKind.Healer) d *= .5f; // котики не любят лекарей
                if (d < bestD) { bestD = d; best = e; }
            }
            return best;
        }

        public void OnEnemyKilled(Enemy e, CatGunner by)
        {
            if (state != State.Running) return;
            kills++;
            combo++;
            comboT = 2.5f;
            int c = Mathf.Max(1, Mathf.RoundToInt(e.coins * diff.coins * ComboMul));
            coinsEarned += c;
            Text(e.transform.position, "+" + c, new Color(1f, .9f, .3f), e.IsBoss ? 30 : 15);
            if (by != null) by.OnKill(e.xp);
            else if (ship.cats.Count > 0) ship.cats[Random.Range(0, ship.cats.Count)].OnKill(e.xp / 2);

            if (e.IsBoss)
            {
                bosses.Remove(e);
                for (int i = 0; i < 3; i++) Pickup.Spawn(Pickup.Kind.Fish, e.transform.position + (Vector3)Random.insideUnitCircle);
                foreach (var cat in ship.cats) cat.OnKill(e.xp / Mathf.Max(1, ship.cats.Count));
                foreach (var other in bosses) if (other != null) other.EnterPhase(2, "БРАААТ!!! Месть!");
                return;
            }
            if (e.kind == EnemyKind.Mine || e.kind == EnemyKind.MeteorSmall) return;
            float r = Random.value;
            if (r < .08f) Pickup.Spawn(Pickup.Kind.Fish, e.transform.position);
            else if (r < .13f) Pickup.Spawn(Pickup.Kind.Repair, e.transform.position);
            else if (r < .17f) Pickup.Spawn(Pickup.Kind.Rage, e.transform.position);
        }

        public void Collect(Pickup.Kind k, Vector3 at)
        {
            switch (k)
            {
                case Pickup.Kind.Fish: FeedAll(35f, at, "Рыбка! Котики бодрее"); break;
                case Pickup.Kind.Repair:
                    ship.Repair(25f);
                    Sfx.Play("powerup", .7f);
                    Text(at, "+25 корпус", new Color(.4f, 1f, .4f), 18);
                    break;
                default: Rage(6f, at); break;
            }
        }

        void FeedAll(float amount, Vector3 at, string msg)
        {
            foreach (var c in ship.cats) c.Feed(amount);
            Sfx.Play("purr", .9f);
            Sfx.Meow(1.1f);
            Text(at, msg, new Color(.5f, .85f, 1f), 18);
        }

        /// <summary>[R]: все котики с заряженной ультой бьют разом.</summary>
        public int CastUlts()
        {
            if (state != State.Running || !ship.Alive) return 0;
            int n = 0;
            foreach (var c in ship.cats.ToArray()) if (c.TryUlt()) n++;
            if (n == 0) Text(ship.transform.position + Vector3.up * 1.6f, "Ульта ещё не заряжена", new Color(.8f, .8f, .8f), 16);
            return n;
        }

        void Rage(float time, Vector3 at)
        {
            rageT = Mathf.Max(rageT, time);
            Sfx.Play("zap", .8f);
            Text(at, "КОШАЧЬЯ ЯРОСТЬ!", new Color(1f, .8f, .2f), 22);
        }

        /// <summary>Расходник из лавки (клавиши 1/2/3).</summary>
        public void UseItem(Db.Item item)
        {
            if (!ship.Alive) return;
            if (save.ItemCount(item) <= 0)
            {
                Text(ship.transform.position + Vector3.up * 1.6f, "Нет: " + Db.ItemNames[(int)item], new Color(.8f, .8f, .8f), 16);
                return;
            }
            save.AddItem(item, -1);
            var at = ship.transform.position + Vector3.up * 1.6f;
            switch (item)
            {
                case Db.Item.Fish: FeedAll(35f, at, "Рыбка! Котики бодрее"); break;
                case Db.Item.Bowl: FeedAll(100f, at, "Миска корма! Все бодрые"); break;
                case Db.Item.Cream:
                    creamT = 15f;
                    FeedAll(10f, at, "Сливки! 15 с без усталости");
                    break;
                case Db.Item.Tuna:
                    foreach (var c in ship.cats) c.ult = Mathf.Min(1f, c.ult + .5f);
                    FeedAll(50f, at, "Тунец! Ульта заряжается");
                    break;
                case Db.Item.Repair:
                    ship.Repair(40f);
                    Sfx.Play("powerup", .8f);
                    Text(at, "Ремонт +40", new Color(.4f, 1f, .4f), 20);
                    break;
                case Db.Item.Catnip: Rage(8f, at); Sfx.Meow(1.3f); break;
            }
        }

        void Win()
        {
            state = State.Won;
            stageBonus = Mathf.RoundToInt((60 + 40 * stage) * diff.coins);
            endTimer = 3f;
            Sfx.Play("powerup", 1f);
            foreach (var c in ship.cats) c.Meow(false);
            Text(new Vector3(0, 1.5f), "СЕКТОР ЗАЧИЩЕН!", new Color(.5f, 1f, .5f), 44, 3f);
        }

        public void Lose()
        {
            if (state != State.Running) return;
            state = State.Lost;
            endTimer = 3f;
            Sfx.Play("lose", 1f);
            Text(new Vector3(0, 1.5f), "Корабль сбит...", new Color(1f, .4f, .4f), 44, 3f);
        }

        /// <summary>Для автотеста: сразу к боссу.</summary>
        public void DebugSkipToBoss()
        {
            queue.Clear();
            wave = totalWaves;
            for (int i = enemies.Count - 1; i >= 0; i--) if (enemies[i] != null) Destroy(enemies[i].gameObject);
            waveBreak = .1f;
        }

        public void Text(Vector3 pos, string text, Color color, int size = 18, float life = 1.2f)
        {
            if (texts.Count > 60) texts.RemoveAt(0);
            texts.Add(new FloatText { pos = pos, text = text, color = color, size = size, life = life });
        }
    }
}
