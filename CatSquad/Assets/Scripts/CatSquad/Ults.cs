using System.Collections.Generic;
using UnityEngine;

namespace CatSquad
{
    /// <summary>Ультимейты пород: заряжаются в бою, срабатывают по [R] или клику по котику в панели экипажа.</summary>
    public static class Ults
    {
        public const float ChargeTime = 30f;   // секунд бодрствования до полной ульты
        public const float ChargePerKill = .06f;

        static bool OnScreen(Enemy e) =>
            e != null && e.hp > 0 && e.transform.position.x < U.HalfW + .3f && Mathf.Abs(e.transform.position.y) < U.HalfH + .5f;

        /// <summary>Снимок списка врагов: урон может убить и породить новых (осколки метеоров).</summary>
        static List<Enemy> Targets(System.Func<Enemy, bool> filter)
        {
            var list = new List<Enemy>();
            foreach (var e in Battle.I.enemies) if (OnScreen(e) && filter(e)) list.Add(e);
            return list;
        }

        static void ClearHostileBullets()
        {
            foreach (var hb in Battle.I.hostileBullets.ToArray())
                if (hb != null) { Fx.Pop(hb.transform.position, Art.Circle, new Color(.7f, .9f, 1f), .3f, .05f, .25f); Object.Destroy(hb.gameObject); }
        }

        public static void Cast(CatGunner g)
        {
            var b = Battle.I;
            var ship = b.ship;
            var d = g.data;
            Vector3 pos = g.transform.position;
            float dmg = d.Damage;
            var col = Color.Lerp(d.B.tint, new Color(1f, .85f, .3f), .5f);
            col.a = 1f;

            switch (d.B.skill)
            {
                case CatSkill.Single: // Рыжий шквал
                    for (int i = 0; i < 20; i++)
                        Bullet.Spawn(pos, U.FromAngle(-35f + 70f * i / 19f) * 14f, dmg * 1.5f, false, "laser_cat", .45f, g);
                    break;

                case CatSkill.Rapid: // Снежная буря
                    foreach (var e in Targets(_ => true))
                    {
                        e.frozenT = e.IsBoss ? 1.5f : 3f;
                        e.Damage(dmg * 3f, g);
                    }
                    ClearHostileBullets();
                    Fx.Ring(ship.transform.position, U.HalfW * 1.6f, new Color(.6f, .9f, 1f, .8f));
                    break;

                case CatSkill.Pierce: // Рельсотрон
                    float len = U.HalfW - pos.x + 1f;
                    Fx.Beam(pos, len, 1.1f, new Color(.7f, .5f, 1f, .9f), .6f);
                    Fx.Beam(pos, len, .35f, Color.white, .45f);
                    foreach (var e in Targets(e => e.transform.position.x > pos.x - .5f && Mathf.Abs(e.transform.position.y - pos.y) < 1.1f + e.radius))
                        e.Damage(dmg * 12f, g, true);
                    Sfx.Play("laser_big", 1f, .6f);
                    break;

                case CatSkill.Spread: // Кольцо когтей
                    for (int ring = 0; ring < 2; ring++)
                        for (int i = 0; i < 18; i++)
                            Bullet.Spawn(pos, U.FromAngle(i * 20f + ring * 10f) * (11f + ring * 3f), dmg * 1.5f, false, "laser_cat", .4f, g);
                    break;

                case CatSkill.Double: // Рёв вожака
                    foreach (var c in ship.cats)
                    {
                        c.Feed(40f);
                        c.Rally();
                    }
                    Fx.Ring(ship.transform.position, 4f, new Color(1f, .7f, .3f, .9f));
                    Sfx.Meow(.55f, 1.3f);
                    break;

                case CatSkill.Repair: // Капремонт
                    ship.Repair(ship.maxHp * .5f);
                    ClearHostileBullets();
                    Fx.Ring(ship.transform.position, 3f, new Color(.4f, 1f, .5f, .9f));
                    b.Text(ship.transform.position + Vector3.up * 1.4f, "+" + Mathf.RoundToInt(ship.maxHp * .5f) + " корпус", new Color(.4f, 1f, .4f), 22);
                    break;

                case CatSkill.Homing: // Ракетный рой
                    for (int i = 0; i < 12; i++)
                    {
                        var m = Bullet.Spawn(pos, U.FromAngle(-90f + 180f * i / 11f) * 7f, dmg * 2f, false, "laser_cat_big", .45f, g);
                        m.homing = true;
                    }
                    break;

                case CatSkill.Flame: // Огненная нова
                    var center = ship.transform.position;
                    foreach (var e in Targets(e => Vector2.Distance(e.transform.position, center) < 6f + e.radius))
                    {
                        e.Damage(dmg * 10f, g);
                        Fx.Pop(e.transform.position, Art.Get("flame"), new Color(1f, .6f, .2f), .6f, 1.4f, .5f, 31);
                    }
                    Fx.Ring(center, 6f, new Color(1f, .5f, .1f, .95f));
                    Fx.Explosion(center, 2.5f);
                    Sfx.Play("boom_big", .7f, 1.3f);
                    break;

                case CatSkill.Medic: // Колыбельная
                    foreach (var c in ship.cats)
                    {
                        c.Feed(100f);
                        if (c != g) c.ult = Mathf.Min(1f, c.ult + .25f);
                    }
                    g.data.fatigue = 0;
                    Sfx.Play("purr", 1f);
                    Fx.Ring(ship.transform.position, 3.5f, new Color(.85f, .7f, 1f, .9f));
                    break;

                case CatSkill.Bomb: // Ковровая бомбардировка
                    var targets = Targets(_ => true);
                    targets.Sort((x, y) => y.hp.CompareTo(x.hp));
                    int n = Mathf.Min(8, targets.Count);
                    var spots = new List<Vector3>();
                    for (int i = 0; i < n; i++) spots.Add(targets[i].transform.position);
                    if (n == 0) for (int i = 0; i < 4; i++) spots.Add(new Vector3(Random.Range(0f, U.HalfW - 1f), Random.Range(-U.HalfH + 1f, U.HalfH - 1f)));
                    foreach (var spot in spots)
                    {
                        Fx.Explosion(spot, 1.6f);
                        foreach (var e in Targets(e => Vector2.Distance(e.transform.position, spot) < 2f + e.radius))
                            e.Damage(dmg * 5f, g);
                    }
                    Sfx.Play("boom_big", .8f);
                    break;

                case CatSkill.Vip: // Космический лазер
                    for (int i = -2; i <= 2; i++)
                        Fx.Beam(new Vector3(-U.HalfW, i * U.HalfH * .45f), U.HalfW * 2f, .7f, new Color(1f, .6f, .85f, .85f), .7f);
                    foreach (var e in Targets(_ => true)) e.Damage(dmg * 10f, g, true);
                    Sfx.Play("laser_big", 1f, .5f);
                    break;
            }

            Sfx.Meow(g.VoicePitch * .9f, 1f);
            Sfx.Play("zap", .7f, .8f);
            b.Text(pos + Vector3.up * 1f, d.name + ": " + d.B.ult + "!", col, 24, 1.8f);
        }
    }
}
