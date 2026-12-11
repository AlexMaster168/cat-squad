using System.Collections.Generic;
using UnityEngine;

namespace CatSquad
{
    public class Bullet : MonoBehaviour
    {
        public Vector2 vel;
        public float dmg;
        public float radius = .15f;
        public bool hostile;
        public bool slow;        // ледяная пуля: замедляет корабль
        public bool armorPierce; // пробивает броню
        public bool crit;
        public bool homing;
        public float life = -1;   // >0 — пуля исчезает через столько секунд (огнемёт)
        public float splash;      // радиус взрыва (миномёт)
        public int pierce;
        public CatGunner owner;
        readonly HashSet<Enemy> alreadyHit = new HashSet<Enemy>();

        public static Bullet Spawn(Vector3 pos, Vector2 vel, float dmg, bool hostile, string sprite, float length,
            CatGunner owner = null, int pierce = 0, float radius = .15f)
        {
            var sr = U.MakeSprite(hostile ? "EnemyBullet" : "CatBullet", Art.Get(sprite), pos, length, hostile ? 16 : 15);
            // спрайты лазеров Kenney смотрят вверх
            sr.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(vel.y, vel.x) * Mathf.Rad2Deg - 90f);
            var b = sr.gameObject.AddComponent<Bullet>();
            b.vel = vel; b.dmg = dmg; b.hostile = hostile; b.owner = owner; b.pierce = pierce; b.radius = radius;
            b.armorPierce = pierce > 0;
            if (hostile) Battle.I.hostileBullets.Add(b);
            return b;
        }

        void OnDestroy()
        {
            if (hostile && Battle.I != null) Battle.I.hostileBullets.Remove(this);
        }

        void Update()
        {
            if (life > 0)
            {
                life -= Time.deltaTime;
                if (life <= 0) { Destroy(gameObject); return; }
                transform.localScale *= 1f + Time.deltaTime * 2.5f; // пламя расширяется
            }
            if (homing && Battle.I != null)
            {
                var tgt = Battle.I.NearestEnemy(transform.position);
                if (tgt != null)
                {
                    var want = ((Vector2)(tgt.transform.position - transform.position)).normalized * vel.magnitude;
                    vel = Vector3.RotateTowards(vel, want, 5f * Time.deltaTime, 0f);
                    transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(vel.y, vel.x) * Mathf.Rad2Deg - 90f);
                }
            }
            var p = transform.position + (Vector3)(vel * Time.deltaTime);
            transform.position = p;
            if (Mathf.Abs(p.x) > U.HalfW + 1.5f || Mathf.Abs(p.y) > U.HalfH + 1.5f) { Destroy(gameObject); return; }
            var battle = Battle.I;
            if (battle == null) return;

            if (hostile)
            {
                var s = battle.ship;
                if (s != null && s.Alive && Vector2.Distance(s.transform.position, p) < s.radius + radius)
                {
                    s.Damage(dmg);
                    if (slow) s.Slow(2f);
                    Fx.Pop(p, Art.Get("spark"), new Color(1, .4f, .4f), .4f, .1f, .2f);
                    Destroy(gameObject);
                }
                return;
            }

            var list = battle.enemies;
            for (int i = list.Count - 1; i >= 0; i--)
            {
                var e = list[i];
                if (e == null || alreadyHit.Contains(e)) continue;
                if (Vector2.Distance(e.transform.position, p) < e.radius + radius)
                {
                    if (splash > 0)
                    {
                        Fx.Explosion(p, splash * .8f);
                        Sfx.Play("explosion2", .35f, 1.3f);
                        for (int j = list.Count - 1; j >= 0; j--)
                        {
                            var o = list[j];
                            if (o != null && o != e && Vector2.Distance(o.transform.position, p) < splash + o.radius)
                                o.Damage(dmg * .6f, owner);
                        }
                    }
                    e.Damage(dmg, owner, armorPierce);
                    if (crit) battle.Text(p, "КРИТ!", new Color(1f, .5f, .2f), 15, .6f);
                    Fx.Pop(p, Art.Get("spark"), new Color(.6f, .9f, 1f), .35f, .1f, .15f);
                    if (pierce-- <= 0) { Destroy(gameObject); return; }
                    alreadyHit.Add(e);
                    break;
                }
            }
        }
    }
}
