using UnityEngine;

namespace CatSquad
{
    /// <summary>Котик на борту: сам целится, стреляет, устаёт, спит, мяукает и растёт в уровне.</summary>
    public class CatGunner : MonoBehaviour
    {
        public CatData data;
        public bool sleeping;
        public int kills;
        public float rallyT;
        public float ult; // 0..1 заряд ультимейта
        bool ultAnnounced;
        public bool UltReady => ult >= 1f && !sleeping;

        SpriteRenderer sr;
        Ship ship;
        Vector3 seat;
        float cd, faceT, meowT, zzzT, phase;
        const float height = .85f;
        bool hasTarget;
        float repairTextT, purrT;
        SpriteRenderer bow;

        // сколько "сил" стоит выстрел (делится на выносливость)
        static float ShotCost(CatSkill s) => s switch
        {
            CatSkill.Rapid => 1.3f,
            CatSkill.Pierce => 5f,
            CatSkill.Spread => 3.8f,
            CatSkill.Double => 3f,
            CatSkill.Vip => 3f,
            CatSkill.Repair => 2f,
            CatSkill.Homing => 4f,
            CatSkill.Flame => 1.1f,
            CatSkill.Medic => 2.5f,
            CatSkill.Bomb => 6f,
            _ => 2.6f
        };

        public static CatGunner Create(CatData d, Ship ship, Vector2 seat, int index)
        {
            var sr = U.MakeSprite("Cat_" + d.name, Art.Get("cat_idle"), ship.transform.position + (Vector3)seat, height, 12 + index, ship.transform);
            var g = sr.gameObject.AddComponent<CatGunner>();
            g.data = d; g.sr = sr; g.ship = ship; g.seat = seat;
            g.phase = index * 1.3f;
            g.meowT = Random.Range(2f, 8f);
            g.cd = Random.Range(0f, .5f);
            g.sleeping = d.fatigue >= 100f;
            if (d.female)
            {
                g.bow = U.MakeSprite("Bow", Art.Get("bow"), sr.transform.position, .26f, 13 + index + 10, sr.transform);
                g.bow.transform.localScale /= sr.transform.lossyScale.x;
                g.bow.transform.localPosition = new Vector3(.22f, .3f, 0) / sr.transform.lossyScale.x;
            }
            return g;
        }

        float RateNow =>
            data.FireRate
            * (rallyT > 0 ? 1.7f : 1f)
            * (Battle.I.rageT > 0 ? 1.5f : 1f)
            * (data.fatigue > 70f ? .65f : 1f);

        void Update()
        {
            float dt = Time.deltaTime;
            rallyT -= dt;
            faceT -= dt;
            hasTarget = false;
            if (!ship.Alive || Battle.I.state != Battle.State.Running) { UpdateLook(); return; }

            if (sleeping)
            {
                data.fatigue -= 14f * dt;
                zzzT -= dt;
                if (zzzT <= 0) { zzzT = 1.3f; Battle.I.Text(transform.position + Vector3.up * .6f, "Zzz", new Color(.7f, .8f, 1f), 16); }
                if (data.fatigue <= 35f)
                {
                    sleeping = false;
                    Meow(false);
                    Battle.I.Text(transform.position + Vector3.up * .6f, data.name + " проснулся!", new Color(.7f, 1f, .7f), 16);
                }
            }
            else
            {
                ult = Mathf.Min(1f, ult + dt / Ults.ChargeTime);
                if (ult >= 1f && !ultAnnounced)
                {
                    ultAnnounced = true;
                    Sfx.Play("powerup", .4f, 1.6f, .5f);
                    Battle.I.Text(transform.position + Vector3.up * .8f, data.name + ": ульта готова! [R]", new Color(1f, .85f, .3f), 17, 1.6f);
                }
                var target = Battle.I.NearestEnemy(transform.position);
                if (data.B.skill == CatSkill.Repair && ship.hp < ship.maxHp)
                {
                    // механик чинит корабль вместо стрельбы
                    float heal = data.Damage * dt * (rallyT > 0 ? 1.5f : 1f);
                    ship.Repair(heal);
                    data.fatigue += heal * 1.2f * 100f / data.MaxStamina * Battle.I.FatigueMul;
                    hasTarget = true;
                    repairTextT -= dt;
                    if (repairTextT <= 0)
                    {
                        repairTextT = 1f;
                        Battle.I.Text(transform.position + Vector3.up * .5f, "чиню! +" + Mathf.RoundToInt(data.Damage), new Color(.5f, 1f, .5f), 14, .8f);
                        Sfx.Play("hit", .15f, 1.8f, .3f);
                    }
                }
                else if (target != null && data.B.skill == CatSkill.Flame &&
                         Vector2.Distance(target.transform.position, transform.position) > 5f)
                {
                    hasTarget = true; // огнемётчик ждёт, пока враг подлетит
                    data.fatigue -= 4f * dt;
                }
                else if (target != null)
                {
                    hasTarget = true;
                    cd -= dt;
                    if (cd <= 0)
                    {
                        Fire(target);
                        cd = 1f / RateNow;
                    }
                }
                else data.fatigue -= 7f * dt;

                if (data.fatigue >= 100f)
                {
                    data.fatigue = 100f;
                    sleeping = true;
                    Sfx.Meow(.8f, .7f);
                    Battle.I.Text(transform.position + Vector3.up * .6f, data.name + " устал!", new Color(.8f, .8f, .8f), 17);
                }

                if (data.B.skill == CatSkill.Medic)
                {
                    // мурлыканье лечит усталость товарищей
                    float heal = (4f + .6f * data.level) * dt;
                    foreach (var other in ship.cats)
                        if (other != this) other.Feed(heal, false);
                    data.fatigue += heal * .5f * Battle.I.FatigueMul;
                    purrT -= dt;
                    if (purrT <= 0) { purrT = 4f; Battle.I.Text(transform.position + Vector3.up * .5f, "мрр~", new Color(.85f, .75f, 1f), 14, .9f); }
                }

                meowT -= dt;
                if (meowT <= 0)
                {
                    meowT = Random.Range(5f, 14f);
                    if (Random.value < .5f) Meow(false);
                }
            }
            data.fatigue = Mathf.Clamp(data.fatigue, 0f, 100f);
            UpdateLook();
        }

        void UpdateLook()
        {
            string face;
            if (faceT > 0) face = "cat_meow";
            else if (sleeping || data.fatigue > 70f) face = "cat_tired";
            else if (hasTarget) face = "cat_angry";
            else face = "cat_idle";
            var sp = Art.Get(face);
            if (sr.sprite != sp)
            {
                sr.sprite = sp;
                transform.localScale = Vector3.one * (height / sp.bounds.size.y);
            }
            var tint = data.B.tint;
            if (sleeping) tint *= .65f;
            if (rallyT > 0) tint = Color.Lerp(tint, new Color(.6f, 1f, 1f), .35f + .2f * Mathf.Sin(Time.time * 20f));
            else if (UltReady) tint = Color.Lerp(tint, new Color(1f, .85f, .2f), .25f + .25f * Mathf.Sin(Time.time * 8f));
            tint.a = 1f;
            sr.color = tint;
            float bob = sleeping ? Mathf.Sin(Time.time * 2f + phase) * .02f : Mathf.Sin(Time.time * 7f + phase) * .035f;
            transform.localPosition = seat + Vector3.up * bob;
            transform.localRotation = Quaternion.Euler(0, 0, sleeping ? 18f : 0f);
        }

        void Fire(Enemy target)
        {
            var from = (Vector2)transform.position + new Vector2(.2f, 0);
            var dir = ((Vector2)target.transform.position - from).normalized;
            float dmg = data.Damage * (rallyT > 0 ? 1.2f : 1f);
            bool crit = Random.value < CritChance;
            if (crit) dmg *= 2f;
            Bullet first = null;
            switch (data.B.skill)
            {
                case CatSkill.Rapid:
                    Bullet.Spawn(from, U.Rotate(dir, Random.Range(-4f, 4f)) * 13f, dmg, false, "laser_cat", .35f, this);
                    break;
                case CatSkill.Pierce:
                    Bullet.Spawn(from, dir * 18f, dmg, false, "laser_cat_big", .6f, this, 3);
                    break;
                case CatSkill.Spread:
                    for (int i = -1; i <= 1; i++)
                        Bullet.Spawn(from, U.Rotate(dir, i * 12f) * 12f, dmg, false, "laser_cat", .4f, this);
                    break;
                case CatSkill.Vip:
                    var off = new Vector2(-dir.y, dir.x) * .15f;
                    Bullet.Spawn(from + off, dir * 16f, dmg, false, "laser_cat_big", .55f, this, 2).armorPierce = true;
                    Bullet.Spawn(from - off, dir * 16f, dmg, false, "laser_cat_big", .55f, this, 2).armorPierce = true;
                    break;
                case CatSkill.Double:
                    var side = new Vector2(-dir.y, dir.x) * .13f;
                    Bullet.Spawn(from + side, dir * 13f, dmg, false, "laser_cat", .45f, this);
                    Bullet.Spawn(from - side, dir * 13f, dmg, false, "laser_cat", .45f, this);
                    break;
                default:
                    first = Bullet.Spawn(from, dir * 12f, dmg, false, "laser_cat", .45f, this);
                    break;
                case CatSkill.Homing: // ракеты
                    first = Bullet.Spawn(from, U.Rotate(dir, Random.Range(-35f, 35f)) * 8f, dmg, false, "laser_cat_big", .45f, this);
                    first.homing = true;
                    break;
                case CatSkill.Flame: // огнемёт: короткий конус
                    first = Bullet.Spawn(from, U.Rotate(dir, Random.Range(-14f, 14f)) * 9f, dmg, false, "flame", .35f, this, 1, .3f);
                    first.life = .45f;
                    first.armorPierce = false;
                    break;
                case CatSkill.Bomb: // мина-снаряд с уроном по площади
                    first = Bullet.Spawn(from, dir * 9f, dmg, false, "laser_enemy_ball", .4f, this);
                    first.splash = 1.3f;
                    first.GetComponent<SpriteRenderer>().color = new Color(1f, .8f, .3f);
                    break;
                case CatSkill.Repair: // гаечный ключ
                    first = Bullet.Spawn(from, dir * 10f, data.Damage * 2.5f * (crit ? 2 : 1), false, "spark", .35f, this);
                    break;
            }
            if (first != null) first.crit = crit;
            data.fatigue += 100f * ShotCost(data.B.skill) / data.MaxStamina * Battle.I.FatigueMul;
            Sfx.Play(data.B.skill == CatSkill.Pierce || data.B.skill == CatSkill.Vip ? "laser_big" : "laser", .18f, Random.Range(.95f, 1.15f), .05f);
        }

        public float VoicePitch => (data.breed switch { 1 => 1.25f, 4 => .8f, 2 => .95f, 5 => .9f, 10 => 1.4f, _ => 1.05f }) * (data.female ? 1.12f : 1f);

        /// <param name="scared">испуганное мяу (когда по кораблю попали)</param>
        public float CritChance => .05f + .015f * (data.level - 1);

        public void Meow(bool scared)
        {
            faceT = .6f;
            Sfx.Meow(VoicePitch * (scared ? 1.2f : 1f), .8f);
            Battle.I.Text(transform.position + Vector3.up * .45f, scared ? "МЯ?!" : "мяу!", new Color(1f, .85f, .95f), 14);
        }

        public void Rally()
        {
            if (sleeping) return;
            rallyT = 5f;
            data.fatigue = Mathf.Min(99f, data.fatigue + 12f);
            faceT = .8f;
            Sfx.Meow(VoicePitch * Random.Range(.95f, 1.1f), 1f);
        }

        /// <summary>Выпустить ульту, если заряжена.</summary>
        public bool TryUlt()
        {
            if (!UltReady || !ship.Alive || Battle.I.state != Battle.State.Running) return false;
            ult = 0f;
            ultAnnounced = false;
            faceT = 1f;
            Ults.Cast(this);
            return true;
        }

        public void OnKill(int xp)
        {
            kills++;
            ult = Mathf.Min(1f, ult + Ults.ChargePerKill);
            if (data.AddXp(xp))
            {
                Sfx.Play("powerup", .6f, 1.3f);
                Meow(false);
                Battle.I.Text(transform.position + Vector3.up * .8f, data.name + ": уровень " + data.level + "!", new Color(1f, .85f, .2f), 20);
            }
        }

        public void Feed(float amount, bool happyFace = true)
        {
            data.fatigue = Mathf.Max(0, data.fatigue - amount);
            if (sleeping && data.fatigue <= 35f) sleeping = false;
            if (happyFace) faceT = .6f;
        }
    }
}
