using System.Collections.Generic;
using UnityEngine;

namespace CatSquad
{
    public class Ship : MonoBehaviour
    {
        // места для котиков относительно центра корабля (корабль смотрит вправо)
        public static readonly Vector2[] Seats =
        {
            new Vector2(-.1f, .65f), new Vector2(-.1f, -.65f), new Vector2(-.55f, 1.2f),
            new Vector2(-.55f, -1.2f), new Vector2(.55f, 0f), new Vector2(-.8f, 0f),
            new Vector2(.3f, .95f), new Vector2(.3f, -.95f), new Vector2(-1f, .6f), new Vector2(-1f, -.6f)
        };

        /// <summary>Место котика на корабле длины len (позиции заданы для длины 2).</summary>
        public static Vector2 Seat(int i, float len) => Seats[i] * (len / 2f);

        public float Length = 2f; // длина корабля от носа до хвоста (спрайт смотрит вправо)
        string spriteName;

        public float hp, maxHp, speed, radius = .8f;
        public float hornDmg, hornRadius, hornCooldown, hornTimer;
        public const float RallyCooldown = 15f;
        public float rallyTimer;
        public const float DashCooldown = 2.5f;
        public float dashTimer;
        float dashT;
        Vector2 dashDir;
        public readonly List<CatGunner> cats = new List<CatGunner>();
        public bool Alive => hp > 0;
        public float shield, maxShield;
        public float slowT;
        SpriteRenderer shieldSr;

        Transform hull;
        SpriteRenderer hullSr, flame;
        float invuln, shake;
        Vector3 flameScale;

        public static Ship Create(SaveData save, Transform parent)
        {
            var go = new GameObject("Ship");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(-U.HalfW + 2.5f, 0, 0);
            var s = go.AddComponent<Ship>();
            s.Length = save.Ship.length;
            s.spriteName = save.Ship.sprite;
            s.radius = .4f * s.Length;
            s.hp = s.maxHp = save.MaxHull;
            s.speed = save.ShipSpeed;
            s.hornDmg = save.HornDamage;
            s.hornRadius = save.HornRadius;
            s.hornCooldown = save.HornCooldown;
            s.hornTimer = 2f;
            s.maxShield = save.vipShield ? 60f : 0f;

            var shipSp = Art.Get(s.spriteName, "ship_0");
            s.hullSr = U.MakeSprite("Hull", shipSp, go.transform.position, s.Length * shipSp.bounds.size.y / shipSp.bounds.size.x, 11, go.transform);
            s.hull = s.hullSr.transform;
            s.flame = U.MakeSprite("Flame", Art.Get("flame"), go.transform.position + new Vector3(-s.Length * .55f, 0), .9f, 10, go.transform);
            s.flame.transform.rotation = Quaternion.Euler(0, 0, -90);
            s.flameScale = s.flame.transform.localScale;
            s.shieldSr = U.MakeSprite("Shield", Art.Get("shield"), go.transform.position, 1.7f * s.Length, 20, go.transform);
            s.shieldSr.transform.rotation = Quaternion.Euler(0, 0, -90);
            s.shieldSr.gameObject.SetActive(false);

            int seat = 0;
            foreach (var c in save.cats)
            {
                if (!c.onShip || seat >= save.Seats || seat >= Seats.Length) continue;
                s.cats.Add(CatGunner.Create(c, s, Seat(seat, s.Length), seat));
                seat++;
            }
            return s;
        }

        void Update()
        {
            if (!Alive) return;
            float dt = Time.deltaTime;
            var input = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            if (input.sqrMagnitude > 1) input.Normalize();
            slowT -= dt;
            dashTimer -= dt;
            if ((Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.RightShift)) && dashTimer <= 0) Dash(input);
            var move = input * speed * (slowT > 0 ? .5f : 1f);
            if (dashT > 0)
            {
                dashT -= dt;
                move = dashDir * speed * 4.5f;
                Fx.Pop(transform.position, Art.Get(spriteName, "ship_0"), new Color(.6f, .8f, 1f, .4f), Length * .9f, Length * .9f, .2f, 9);
            }
            var p = transform.position + (Vector3)(move * dt);
            p.x = Mathf.Clamp(p.x, -U.HalfW + 1.3f, U.HalfW * .35f);
            // габарит по высоте: крылья или котики на крайних местах — что больше
            float ext = Mathf.Max(hullSr.bounds.extents.y, 1.2f * Length / 2f + .45f);
            float maxY = Mathf.Max(.5f, U.HalfH - ext);
            p.y = Mathf.Clamp(p.y, -maxY, maxY);
            transform.position = p;

            hull.rotation = Quaternion.Euler(0, 0, input.y * 10f);
            flame.transform.localScale = flameScale * (0.8f + 0.3f * Mathf.PerlinNoise(Time.time * 20f, 0) + (input.x > 0 ? .4f : 0));

            hornTimer -= dt;
            rallyTimer -= dt;
            invuln -= dt;
            if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Q)) Horn();
            if (Input.GetKeyDown(KeyCode.Space)) Rally();

            hullSr.color = invuln > 0 && Mathf.Repeat(Time.time * 20f, 1f) > .5f ? new Color(1, .4f, .4f)
                : slowT > 0 ? new Color(.6f, .85f, 1f) : Color.white;
            shieldSr.gameObject.SetActive(shield > 0);
            if (shield > 0) shieldSr.color = new Color(1, 1, 1, .35f + .5f * shield / Mathf.Max(1, maxShield));

            if (shake > 0 && U.Cam != null)
            {
                shake -= dt;
                U.Cam.transform.position = new Vector3(Random.Range(-1f, 1f) * shake * .3f, Random.Range(-1f, 1f) * shake * .3f, -10);
                if (shake <= 0) U.Cam.transform.position = new Vector3(0, 0, -10);
            }
        }

        /// <summary>Рывок-уворот: короткий бросок с неуязвимостью.</summary>
        public void Dash(Vector2 dir)
        {
            dashTimer = DashCooldown;
            dashT = .18f;
            dashDir = dir.sqrMagnitude > .01f ? dir.normalized : Vector2.up;
            invuln = Mathf.Max(invuln, .35f);
            Sfx.Play("zap", .5f, 1.6f);
        }

        /// <summary>Корабль мяукает: ударная волна, урон врагам и стирание вражеских пуль.</summary>
        public void Horn()
        {
            if (hornTimer > 0 || !Alive) return;
            hornTimer = hornCooldown;
            Sfx.Meow(.5f, 1.4f);
            Sfx.Play("horn", .9f, .8f);
            var p = transform.position;
            Fx.Ring(p, hornRadius, new Color(1f, .85f, .3f, .9f));
            Fx.Ring(p, hornRadius * .7f, new Color(1f, .6f, .9f, .7f));
            Battle.I.Text(p + Vector3.up * 1.4f, "МЯЯЯУУУ!!!", new Color(1f, .9f, .3f), 30);

            var enemies = Battle.I.enemies;
            for (int i = enemies.Count - 1; i >= 0; i--)
            {
                var e = enemies[i];
                if (e == null) continue;
                var d = e.transform.position - p;
                if (d.magnitude > hornRadius + e.radius) continue;
                if (!e.IsBoss) e.transform.position += d.normalized * 1.5f;
                e.BreakArmor();
                e.Damage(hornDmg, null);
            }
            var bullets = Battle.I.hostileBullets;
            for (int i = bullets.Count - 1; i >= 0; i--)
                if (bullets[i] != null && Vector2.Distance(bullets[i].transform.position, p) < hornRadius)
                    Destroy(bullets[i].gameObject);
            foreach (var c in cats) c.Meow(false);
        }

        /// <summary>Боевое МЯУ: котики вдохновляются и стреляют быстрее, но устают.</summary>
        public void Rally()
        {
            if (rallyTimer > 0 || !Alive || cats.Count == 0) return;
            rallyTimer = RallyCooldown;
            Battle.I.Text(transform.position + Vector3.up * 1.6f, "БОЕВОЕ МЯУ!", new Color(.5f, 1f, 1f), 28);
            foreach (var c in cats) c.Rally();
        }

        public void Damage(float d)
        {
            if (invuln > 0 || !Alive) return;
            if (shield > 0)
            {
                float absorbed = Mathf.Min(shield, d);
                shield -= absorbed;
                d -= absorbed;
                Sfx.Play("hit", .5f, .7f);
                if (shield <= 0) Battle.I.Text(transform.position + Vector3.up * 1.5f, "Щит пробит!", new Color(.6f, .8f, 1f), 18);
                if (d <= 0) { invuln = .2f; return; }
            }
            hp -= d;
            invuln = .5f;
            shake = .35f;
            Sfx.Play("ship_hit", .7f);
            if (cats.Count > 0 && Random.value < .6f) cats[Random.Range(0, cats.Count)].Meow(true);
            if (hp <= 0)
            {
                hp = 0;
                Fx.Explosion(transform.position, 3f);
                Sfx.Play("boom_big", 1f);
                if (U.Cam != null) U.Cam.transform.position = new Vector3(0, 0, -10);
                gameObject.SetActive(false);
                Battle.I.Lose();
            }
        }

        public void Repair(float amount) => hp = Mathf.Min(maxHp, hp + amount);

        public void RestoreShield() => shield = maxShield;

        public void Slow(float time)
        {
            if (slowT <= 0) Battle.I.Text(transform.position + Vector3.up * 1.4f, "Заморозка!", new Color(.6f, .85f, 1f), 16);
            slowT = Mathf.Max(slowT, time);
        }
    }
}
