using UnityEngine;

namespace CatSquad
{
    public enum EnemyKind
    {
        Grunt, Zigzag, Shooter, Kamikaze, Tank, Meteor, Boss,
        Splitter, MeteorSmall, Sniper, MineLayer, Mine, Healer, Swarm, Armored, Teleporter, Charger
    }

    public class Enemy : MonoBehaviour
    {
        public static readonly string[] BossNames =
        {
            "Тарелка-Матка", "Чёрный Дредноут", "Зомби-Кот Предатель", "Астероид-Голем", "Мышиный Король",
            "Слизень-Носитель", "Ледяной Крейсер", "Лазерный Пёс", "Тарелка-Близнец", "Император Пылесос"
        };

        public EnemyKind kind;
        public int bossType;
        public float hp, maxHp, radius, speed, contactDmg, bulletDmg;
        public int coins, xp;
        public string title;
        public bool armored, armorBroken;
        public float twinSign;
        public float frozenT; // ульта Снежка: враг стоит и не стреляет
        public bool ramming;  // недобитый враг прорвался к кораблю и идёт на таран
        float ramSpeed;
        public bool IsBoss => kind == EnemyKind.Boss;

        SpriteRenderer sr;
        Color tint = Color.white;
        float t, fireT, flashT, spawnT, spiral, targetX, baseY, stateT, size;
        int phase = 1, state;
        Vector2 dashDir;
        SpriteRenderer aimLine;

        struct Stats
        {
            public string sprite; public float size, hp, speed, contact; public int coins, xp;
            public Stats(string s, float sz, float h, float sp, int c, int x, float con) { sprite = s; size = sz; hp = h; speed = sp; coins = c; xp = x; contact = con; }
        }

        static Stats Get(EnemyKind k) => k switch
        {
            EnemyKind.Grunt => new Stats("enemy_grunt", .8f, 22, 2.2f, 3, 4, 15),
            EnemyKind.Zigzag => new Stats("enemy_zigzag", .75f, 16, 3f, 4, 5, 15),
            EnemyKind.Shooter => new Stats("enemy_shooter", .85f, 40, 2.5f, 6, 8, 15),
            EnemyKind.Kamikaze => new Stats("enemy_kamikaze", .7f, 14, 5.5f, 5, 6, 25),
            EnemyKind.Tank => new Stats("enemy_tank", 1.3f, 110, 1.1f, 12, 15, 30),
            EnemyKind.Meteor => new Stats("meteor", 1f, 45, 2f, 2, 2, 20),
            EnemyKind.Splitter => new Stats("enemy_splitter", 1.15f, 55, 1.6f, 4, 5, 22),
            EnemyKind.MeteorSmall => new Stats("enemy_meteor_small", .45f, 10, 3.5f, 1, 1, 10),
            EnemyKind.Sniper => new Stats("enemy_sniper", .85f, 35, 2.5f, 8, 10, 15),
            EnemyKind.MineLayer => new Stats("enemy_minelayer", .9f, 45, 1.4f, 7, 9, 15),
            EnemyKind.Mine => new Stats("enemy_mine", .5f, 8, .6f, 1, 1, 22),
            EnemyKind.Healer => new Stats("enemy_healer", .85f, 50, 1.6f, 10, 12, 15),
            EnemyKind.Swarm => new Stats("enemy_swarm", .5f, 9, 3.6f, 2, 2, 10),
            EnemyKind.Armored => new Stats("enemy_armored", 1f, 70, 1.5f, 10, 12, 25),
            EnemyKind.Teleporter => new Stats("enemy_teleporter", .8f, 30, 0f, 8, 10, 15),
            EnemyKind.Charger => new Stats("enemy_charger", .9f, 38, 3f, 7, 9, 30),
            _ => new Stats("enemy_grunt", 1, 10, 1, 1, 1, 10)
        };

        public static Enemy Spawn(EnemyKind k, Vector2 pos, int stage, int bossType = 0)
        {
            var diff = Battle.I.diff;
            float hpMul = (1f + 0.28f * (stage - 1)) * diff.enemyHp;
            Stats st;
            if (k == EnemyKind.Boss)
            {
                float bossSize = bossType switch { 2 => 3.6f, 9 => 3.8f, 8 => 2.4f, 4 => 2.6f, _ => 3f };
                float bossHp = 450f * (1f + 0.45f * (stage - 1)) * diff.enemyHp * (bossType == 8 ? .6f : 1f) * (bossType == 9 ? 1.5f : 1f);
                st = new Stats("boss_" + bossType, bossSize, bossHp, 2f, 80 + 40 * stage, 120, 35);
                hpMul = 1f;
            }
            else st = Get(k);

            var r = U.MakeSprite("Enemy_" + k, Art.Get(st.sprite), pos, st.size, k == EnemyKind.Boss ? 9 : 10);
            var go = r.gameObject;
            // корабли Kenney смотрят вниз — поворачиваем носом влево
            bool ship = st.sprite.StartsWith("enemy_") && k != EnemyKind.Kamikaze && k != EnemyKind.Mine
                        && k != EnemyKind.Splitter && k != EnemyKind.MeteorSmall;
            bool bossShip = k == EnemyKind.Boss && (bossType == 1 || bossType == 4 || bossType == 5 || bossType == 6 || bossType == 7 || bossType == 9);
            if (ship || bossShip) go.transform.rotation = Quaternion.Euler(0, 0, -90);

            var e = go.AddComponent<Enemy>();
            e.sr = r;
            e.kind = k;
            e.size = st.size;
            e.bossType = bossType;
            e.title = k == EnemyKind.Boss ? BossNames[bossType % BossNames.Length] : k.ToString();
            e.hp = e.maxHp = st.hp * hpMul;
            e.speed = st.speed; e.coins = st.coins; e.xp = st.xp;
            e.contactDmg = st.contact * diff.enemyDmg;
            e.bulletDmg = 8f * (1f + 0.12f * (stage - 1)) * diff.enemyDmg;
            e.radius = st.size * (k == EnemyKind.Boss ? .4f : .45f);
            e.baseY = pos.y;
            e.targetX = Random.Range(U.HalfW * .25f, U.HalfW - 1.5f);
            e.fireT = Random.Range(1f, 2.5f);
            e.spiral = Random.Range(0, 360f);
            e.armored = k == EnemyKind.Armored || (k == EnemyKind.Boss && bossType == 1);
            if (k == EnemyKind.Boss && bossType == 9) e.tint = new Color(1f, .75f, 1f);
            if (k == EnemyKind.Mine) e.tint = new Color(1f, .6f, .5f);
            Battle.I.enemies.Add(e);
            return e;
        }

        void OnDestroy()
        {
            if (Battle.I != null) Battle.I.enemies.Remove(this);
            if (aimLine != null) Destroy(aimLine.gameObject);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            t += dt;
            stateT += dt;
            var p = (Vector2)transform.position;
            var ship = Battle.I.ship;
            Vector2 shipPos = ship != null ? (Vector2)ship.transform.position : new Vector2(-U.HalfW + 2, 0);
            float top = U.HalfH - .7f;

            frozenT -= dt;
            // не успели сбить — разворачивается и таранит корабль (сам погибает, корабль теряет HP)
            if (!ramming && !IsBoss && ship != null && ship.Alive && p.x < U.HalfW &&
                (p.x < shipPos.x + .3f || p.x < -U.HalfW + 2.5f))
            {
                ramming = true;
                ramSpeed = Mathf.Max(speed, 3f);
                if (aimLine != null) aimLine.gameObject.SetActive(false);
                Battle.I.Text(transform.position + Vector3.up * .6f, "ТАРАН!", new Color(1f, .4f, .3f), 16, .9f);
            }
            if (ramming && frozenT <= 0 && ship != null && ship.Alive)
            {
                ramSpeed = Mathf.Min(ramSpeed + 7f * dt, 13f);
                p = Vector2.MoveTowards(p, shipPos, ramSpeed * dt);
                transform.Rotate(0, 0, 300 * dt);
            }
            else if (frozenT <= 0)
            switch (kind)
            {
                case EnemyKind.Grunt:
                    p.x -= speed * dt;
                    p.y = baseY + Mathf.Sin(t * 2f) * .5f;
                    break;
                case EnemyKind.Zigzag:
                    p.x -= speed * dt;
                    p.y = Mathf.Clamp(baseY + Mathf.Sin(t * 4f) * 1.8f, -top, top);
                    break;
                case EnemyKind.Shooter:
                    if (p.x > targetX) p.x -= speed * dt;
                    else p.y = Mathf.Clamp(baseY + Mathf.Sin(t * 1.3f) * 1.5f, -top, top);
                    if (t > 12f) p.x -= speed * dt * 1.5f;
                    Shoot(2.2f, () => FireAt(shipPos, 6f, 0));
                    break;
                case EnemyKind.Kamikaze:
                    transform.Rotate(0, 0, 360 * dt);
                    if (t < 1f) { p.x -= 1.5f * dt; dashDir = (shipPos - p).normalized; }
                    else
                    {
                        dashDir = Vector2.Lerp(dashDir, (shipPos - p).normalized, dt * .8f).normalized;
                        p += dashDir * speed * dt;
                    }
                    break;
                case EnemyKind.Tank:
                    p.x -= speed * dt;
                    Shoot(3f, () => { for (int i = -1; i <= 1; i++) FireAt(shipPos, 5f, i * 15f); });
                    break;
                case EnemyKind.Meteor:
                case EnemyKind.Splitter:
                    p.x -= speed * dt;
                    p.y += Mathf.Sin(baseY * 7f) * .4f * dt;
                    transform.Rotate(0, 0, 50 * dt);
                    break;
                case EnemyKind.MeteorSmall:
                    p += dashDir * speed * dt;
                    transform.Rotate(0, 0, 200 * dt);
                    break;
                case EnemyKind.Sniper:
                    p = SniperUpdate(p, shipPos, dt);
                    break;
                case EnemyKind.MineLayer:
                    p.x -= speed * dt;
                    p.y = baseY + Mathf.Sin(t) * .8f;
                    spawnT -= dt;
                    if (spawnT <= 0 && p.x < U.HalfW - .5f)
                    {
                        spawnT = 1.6f;
                        Spawn(EnemyKind.Mine, p + new Vector2(.4f, 0), Battle.I.stage);
                    }
                    break;
                case EnemyKind.Mine:
                    p.x -= speed * dt;
                    sr.transform.localScale = Vector3.one * (size / sr.sprite.bounds.size.y) * (1f + .12f * Mathf.Sin(t * 8f));
                    if (t > 14f) { Die(null, false); return; }
                    break;
                case EnemyKind.Healer:
                    if (p.x > targetX + 1f) p.x -= speed * dt;
                    else p.y = Mathf.Clamp(baseY + Mathf.Sin(t * .9f) * 2f, -top, top);
                    if (t > 16f) p.x -= speed * 2f * dt;
                    spawnT -= dt;
                    if (spawnT <= 0) { spawnT = 2.2f; HealAround(); }
                    break;
                case EnemyKind.Swarm:
                    p.x -= speed * dt;
                    p.y = baseY + Mathf.Sin(Battle.I.swarmClock * 3f) * 1.2f;
                    break;
                case EnemyKind.Armored:
                    p.x -= speed * dt;
                    p.y = baseY + Mathf.Sin(t * 1.2f) * .6f;
                    Shoot(2.6f, () => FireAt(shipPos, 5.5f, 0));
                    break;
                case EnemyKind.Teleporter:
                    p = TeleporterUpdate(p, shipPos);
                    break;
                case EnemyKind.Charger:
                    p = ChargerUpdate(p, shipPos, dt);
                    break;
                case EnemyKind.Boss:
                    p = BossUpdate(p, shipPos, dt);
                    break;
            }
            transform.position = p;

            if (ship != null && ship.Alive && Vector2.Distance(p, shipPos) < radius + ship.radius)
            {
                ship.Damage(contactDmg);
                if (!IsBoss) { Die(null, false); return; }
            }

            bool gone = p.x < -U.HalfW - 2f || p.x > U.HalfW + 6f || Mathf.Abs(p.y) > U.HalfH + 3f;
            if (gone && !IsBoss) { Destroy(gameObject); return; }

            flashT -= dt;
            Color c = tint;
            if (armored && !armorBroken) c *= new Color(.75f, .8f, 1f);
            if (IsBoss && phase >= 2) c *= new Color(1f, .8f, .8f);
            if (kind == EnemyKind.Sniper && state == 1 && Mathf.Repeat(t * 12f, 1f) > .5f) c = new Color(1f, .5f, .5f);
            if (kind == EnemyKind.Charger && state == 1) c = Color.Lerp(c, Color.red, Mathf.Repeat(t * 10f, 1f));
            if (frozenT > 0) c = Color.Lerp(c, new Color(.55f, .9f, 1f), .7f);
            else if (ramming) c = Color.Lerp(c, new Color(1f, .3f, .2f), .35f + .25f * Mathf.Sin(t * 18f));
            c.a = 1f;
            sr.color = flashT > 0 ? new Color(1f, .45f, .45f) : c;
        }

        // ---------- особые враги ----------

        Vector2 SniperUpdate(Vector2 p, Vector2 shipPos, float dt)
        {
            float x = U.HalfW - 1.3f;
            if (p.x > x) { p.x -= speed * dt; return p; }
            switch (state)
            {
                case 0: // наводится
                    p.y = Mathf.MoveTowards(p.y, shipPos.y, 1.8f * dt);
                    if (stateT > 2.2f) { state = 1; stateT = 0; ShowAim(true, p); }
                    break;
                case 1: // прицел — игрок видит линию и успевает уйти
                    ShowAim(true, p);
                    if (stateT > .8f)
                    {
                        state = 0; stateT = 0; ShowAim(false, p);
                        for (int i = 0; i < 3; i++) Fire(p + new Vector2(-i * .4f, 0), Vector2.left * 15f);
                        Sfx.Play("laser_big", .5f, 1.3f);
                    }
                    break;
            }
            if (t > 20f) p.x += 3f * dt;
            return p;
        }

        void ShowAim(bool on, Vector2 p)
        {
            if (aimLine == null)
            {
                aimLine = U.MakeSprite("aim", Art.Pixel, p, .04f, 8);
                aimLine.color = new Color(1f, .2f, .2f, .5f);
            }
            aimLine.gameObject.SetActive(on);
            float len = U.HalfW * 2 + 2;
            aimLine.transform.position = new Vector3(p.x - len / 2, p.y, 0);
            // Art.Pixel — квадрат 1x1 юнит
            aimLine.transform.localScale = new Vector3(len, .05f * (.6f + .4f * Mathf.Sin(t * 30f)), 1);
        }

        Vector2 TeleporterUpdate(Vector2 p, Vector2 shipPos)
        {
            if (state == 0) { state = 1; p = new Vector2(Random.Range(0f, U.HalfW - 1f), Random.Range(-U.HalfH + 1f, U.HalfH - 1f)); }
            if (stateT > 2.2f)
            {
                stateT = 0;
                Fx.Pop(p, Art.Circle, new Color(.5f, .8f, 1f, .8f), .9f, .1f, .3f);
                if (t > 16f) { Destroy(gameObject); return p; }
                p = new Vector2(Random.Range(-U.HalfW * .2f, U.HalfW - 1f), Random.Range(-U.HalfH + 1f, U.HalfH - 1f));
                Fx.Pop(p, Art.Circle, new Color(.5f, .8f, 1f, .8f), .1f, 1f, .3f);
                Sfx.Play("zap", .3f, 1.4f);
                fireT = .45f;
            }
            if (fireT > 0)
            {
                fireT -= Time.deltaTime;
                if (fireT <= 0) { for (int i = -1; i <= 1; i++) FireAt(shipPos, 6.5f, i * 10f); Sfx.Play("laser_enemy", .3f); }
            }
            return p;
        }

        Vector2 ChargerUpdate(Vector2 p, Vector2 shipPos, float dt)
        {
            switch (state)
            {
                case 0: // выходит на позицию и ловит корабль по высоте
                    if (p.x > U.HalfW - 2f) p.x -= speed * dt;
                    p.y = Mathf.MoveTowards(p.y, shipPos.y, 3.5f * dt);
                    if (stateT > 1.8f) { state = 1; stateT = 0; }
                    break;
                case 1: // готовится — мигает
                    if (stateT > .5f) { state = 2; stateT = 0; Sfx.Play("horn", .3f, 1.8f); }
                    break;
                default: // таран
                    p.x -= 13f * dt;
                    break;
            }
            return p;
        }

        void HealAround()
        {
            Fx.Ring(transform.position, 3f, new Color(.3f, 1f, .4f, .7f));
            foreach (var e in Battle.I.enemies)
            {
                if (e == null || e == this || e.IsBoss) continue;
                if (Vector2.Distance(e.transform.position, transform.position) < 3f)
                {
                    e.hp = Mathf.Min(e.maxHp, e.hp + e.maxHp * .2f);
                    Fx.Pop(e.transform.position, Art.Get("spark"), new Color(.3f, 1f, .4f), .5f, .1f, .4f);
                }
            }
        }

        // ---------- боссы ----------

        Vector2 BossUpdate(Vector2 p, Vector2 shipPos, float dt)
        {
            float enterX = U.HalfW - (bossType == 8 ? 2f : 2.6f);
            if (p.x > enterX) { p.x -= speed * dt; return p; }

            if (phase == 1 && hp < maxHp * .5f) EnterPhase(2, "БОСС В ЯРОСТИ!");
            if (bossType == 9 && phase == 2 && hp < maxHp * .25f) EnterPhase(3, "ИМПЕРАТОР ВКЛЮЧИЛ ТУРБО!");

            float rate = phase >= 2 ? 1.5f : 1f;
            float amp = U.HalfH - 2.2f;
            if (bossType == 8) p.y = twinSign * 2.6f + Mathf.Sin(t * .9f) * 1.6f;
            else p.y = Mathf.Sin(t * .6f * rate) * amp;
            p.x = enterX + Mathf.Sin(t * .9f) * .6f;
            spawnT -= dt;

            int pattern = bossType;
            if (bossType == 9) pattern = phase == 1 ? 1 : phase == 2 ? 2 : 6; // император использует чужие приёмы

            switch (pattern)
            {
                case 0: // Тарелка-Матка: кольца пуль + камикадзе
                    transform.Rotate(0, 0, 40 * dt);
                    Shoot(1.7f / rate, () => Ring(p, 10 + 4 * phase, 4.5f));
                    if (spawnT <= 0) { spawnT = 5f / rate; Summon(EnemyKind.Kamikaze, 2); }
                    break;
                case 1: // Дредноут: бронированный, очереди + веер
                    Shoot(.9f / rate, () => { FireAt(shipPos, 8f, 0); FireAt(shipPos, 8f, 4f); FireAt(shipPos, 8f, -4f); });
                    if (spawnT <= 0) { spawnT = 4f / rate; Fan(p, 7, 12f, 5.5f); Sfx.Play("laser_big", .7f, .7f); }
                    break;
                case 2: // Зомби-кот: спираль + зигзаги + злое мяу
                    Spiral(p, .13f / rate, 23f, 4f, phase >= 2);
                    if (spawnT <= 0)
                    {
                        spawnT = 6f / rate;
                        Summon(EnemyKind.Zigzag, 3);
                        Sfx.Meow(.5f, 1.1f);
                        Battle.I.Text(p + Vector2.up * 2f, "МРРРЯУ!!", new Color(.6f, 1f, .5f), 24);
                    }
                    break;
                case 3: // Астероид-Голем: швыряет метеоры
                    transform.Rotate(0, 0, 15 * dt);
                    Shoot(1.5f / rate, () =>
                    {
                        var m = Spawn(EnemyKind.MeteorSmall, p + Vector2.left * 1.2f, Battle.I.stage);
                        m.dashDir = U.Rotate((shipPos - p).normalized, Random.Range(-10f, 10f));
                        m.speed = 6f;
                    });
                    if (spawnT <= 0) { spawnT = 5f / rate; Summon(EnemyKind.Splitter, 1); Fan(p, 5, 18f, 4f); }
                    break;
                case 4: // Мышиный Король: рои строем + тройные очереди
                    Shoot(1.4f / rate, () => { for (int i = -1; i <= 1; i++) FireAt(shipPos, 7f, i * 8f); });
                    if (spawnT <= 0) { spawnT = 4.5f / rate; Battle.I.SpawnSwarm(new Vector2(p.x - 1f, Random.Range(-3f, 3f))); }
                    break;
                case 5: // Слизень-Носитель: мины + медленная спираль слизи
                    Spiral(p, .25f / rate, 31f, 3f, phase >= 2, "laser_slime");
                    if (spawnT <= 0)
                    {
                        spawnT = 2.5f / rate;
                        for (int i = 0; i < 2; i++) Spawn(EnemyKind.Mine, p + new Vector2(-1f, Random.Range(-2.5f, 2.5f)), Battle.I.stage);
                    }
                    break;
                case 6: // Ледяной Крейсер: веера ледяных пуль, замедляющих корабль
                    Shoot(1.3f / rate, () =>
                    {
                        var dir = (shipPos - p).normalized;
                        for (int i = -2; i <= 2; i++)
                        {
                            var b = Bullet.Spawn(p, U.Rotate(dir, i * 11f) * 5.5f, bulletDmg, true, "laser_ice", .38f, null, 0, .16f);
                            b.slow = true;
                        }
                    });
                    if (spawnT <= 0) { spawnT = 6f / rate; Summon(EnemyKind.Sniper, 1); }
                    break;
                case 7: // Лазерный Пёс: лучевые очереди-метлы + рывки
                    fireT -= dt;
                    if (fireT <= 0)
                    {
                        fireT = .07f;
                        spiral += 6f * (phase >= 2 ? 1.5f : 1f);
                        float a = 180f + Mathf.Sin(spiral * Mathf.Deg2Rad) * 40f;
                        Fire(p, U.FromAngle(a) * 9f);
                        Sfx.Play("laser_enemy", .2f, 1.3f, .1f);
                    }
                    if (spawnT <= 0) { spawnT = 5f / rate; Summon(EnemyKind.Charger, 2); Battle.I.Text(p + Vector2.up * 2f, "ГАВ!!", new Color(1f, .6f, .3f), 26); }
                    break;
                case 8: // Тарелки-Близнецы: одна стреляет кольцами, другая — прицельно
                    transform.Rotate(0, 0, 60 * dt * twinSign);
                    if (twinSign > 0) Shoot(1.5f / rate, () => Ring(p, 12, 4f));
                    else Shoot(.8f / rate, () => { FireAt(shipPos, 7.5f, 0); FireAt(shipPos, 7.5f, 6f); });
                    break;
            }
            if (bossType == 9 && spawnT <= 0) // император ещё и всасывает подмогу
            {
                spawnT = 5f;
                Summon(phase == 3 ? EnemyKind.Teleporter : EnemyKind.Swarm, 2);
            }
            return p;
        }

        public void EnterPhase(int ph, string text)
        {
            if (phase >= ph) return;
            phase = ph;
            Sfx.Play("boss_alarm", 1f);
            if (bossType == 2) Sfx.Meow(.45f, 1.2f);
            Battle.I.Text(transform.position + Vector3.up * 2f, text, new Color(1, .3f, .3f), 26);
        }

        void Ring(Vector2 p, int n, float spd)
        {
            float off = Random.Range(0, 360f);
            for (int i = 0; i < n; i++) Fire(p, U.FromAngle(off + i * 360f / n) * spd);
        }

        void Fan(Vector2 p, int n, float step, float spd)
        {
            for (int i = -(n / 2); i <= n / 2; i++) Fire(p, U.FromAngle(180 + i * step) * spd);
        }

        void Spiral(Vector2 p, float interval, float step, float spd, bool dbl, string sprite = "laser_enemy_ball")
        {
            fireT -= Time.deltaTime;
            if (fireT > 0) return;
            fireT = interval;
            spiral += step;
            Bullet.Spawn(p, U.FromAngle(spiral) * spd, bulletDmg, true, sprite, .32f, null, 0, .14f);
            if (dbl) Bullet.Spawn(p, U.FromAngle(spiral + 180) * spd, bulletDmg, true, sprite, .32f, null, 0, .14f);
            Sfx.Play("laser_enemy", .25f, .8f, .1f);
        }

        void Summon(EnemyKind k, int n)
        {
            for (int i = 0; i < n; i++)
                Spawn(k, (Vector2)transform.position + new Vector2(-1f, Random.Range(-1.5f, 1.5f)), Battle.I.stage);
        }

        void Shoot(float interval, System.Action fire)
        {
            if (transform.position.x > U.HalfW - .3f) return;
            fireT -= Time.deltaTime;
            if (fireT > 0) return;
            fireT = interval * Random.Range(.85f, 1.15f);
            fire();
            Sfx.Play("laser_enemy", .35f, Random.Range(.9f, 1.1f));
        }

        void FireAt(Vector2 target, float spd, float angleOffset)
        {
            var dir = (target - (Vector2)transform.position).normalized;
            Fire(transform.position, U.Rotate(dir, angleOffset) * spd);
        }

        void Fire(Vector2 from, Vector2 vel) =>
            Bullet.Spawn(from, vel, bulletDmg, true, "laser_enemy_ball", .32f, null, 0, .14f);

        /// <summary>Мяу-сирена ломает броню.</summary>
        public void BreakArmor()
        {
            if (!armored || armorBroken) return;
            armorBroken = true;
            Battle.I.Text(transform.position + Vector3.up * .8f, "броня сломана!", new Color(.7f, .9f, 1f), 16);
        }

        public void Damage(float d, CatGunner by, bool armorPierce = false)
        {
            if (hp <= 0) return;
            if (armored && !armorBroken && !armorPierce) d *= .35f;
            hp -= d;
            flashT = .08f;
            if (hp <= 0) Die(by, true);
            else Sfx.Play("hit", .2f, Random.Range(1f, 1.3f), .06f);
        }

        void Die(CatGunner by, bool reward)
        {
            hp = 0;
            Fx.Explosion(transform.position, IsBoss ? 3f : radius * 2f);
            Sfx.Play(IsBoss ? "boom_big" : (Random.value < .5f ? "explosion" : "explosion2"), IsBoss ? 1f : .5f, Random.Range(.9f, 1.1f));
            if (kind == EnemyKind.Splitter)
                for (int i = 0; i < 3; i++)
                {
                    var m = Spawn(EnemyKind.MeteorSmall, transform.position, Battle.I.stage);
                    m.dashDir = U.FromAngle(150 + i * 30 + Random.Range(-10f, 10f));
                }
            if (reward) Battle.I.OnEnemyKilled(this, by);
            Destroy(gameObject);
        }
    }
}
