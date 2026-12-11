using UnityEngine;

namespace CatSquad
{
    public static class U
    {
        public static Camera Cam => Camera.main;
        public static float HalfH => Cam != null ? Cam.orthographicSize : 6f;
        public static float HalfW => Cam != null ? Cam.orthographicSize * Cam.aspect : 10.6f;

        /// <summary>Создаёт объект со спрайтом заданной высоты (в мировых единицах).</summary>
        public static SpriteRenderer MakeSprite(string name, Sprite sprite, Vector3 pos, float height, int order, Transform parent = null)
        {
            var go = new GameObject(name);
            if (parent == null && Battle.I != null) parent = Battle.I.transform;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
            float h = sprite.bounds.size.y;
            if (h > 0.0001f) go.transform.localScale = Vector3.one * (height / h);
            return sr;
        }

        public static Vector2 Rotate(Vector2 v, float deg)
        {
            float r = deg * Mathf.Deg2Rad, c = Mathf.Cos(r), s = Mathf.Sin(r);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
        }

        public static Vector2 FromAngle(float deg) => new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad));
    }

    /// <summary>Простые визуальные эффекты: вспышки, взрывы, ударные волны.</summary>
    public class Fx : MonoBehaviour
    {
        SpriteRenderer sr;
        float life, t;
        Vector3 s0, s1, vel;
        Color c;
        float spin;

        public static Fx Pop(Vector3 pos, Sprite sp, Color c, float size0, float size1, float life, int order = 30, Vector3 vel = default, float spin = 0)
        {
            var r = U.MakeSprite("fx", sp, pos, size0, order);
            var f = r.gameObject.AddComponent<Fx>();
            f.sr = r; f.c = c; f.life = life; f.vel = vel; f.spin = spin;
            f.s0 = r.transform.localScale;
            f.s1 = f.s0 * (size1 / Mathf.Max(0.001f, size0));
            r.color = c;
            return f;
        }

        public static void Explosion(Vector3 pos, float size)
        {
            Pop(pos, Art.Circle, new Color(1f, .55f, .1f, .9f), size * .3f, size * 1.3f, .35f);
            Pop(pos, Art.Circle, new Color(1f, .95f, .6f, 1f), size * .2f, size * .7f, .2f, 31);
            int n = Mathf.Clamp((int)(size * 6), 4, 18);
            for (int i = 0; i < n; i++)
            {
                var v = (Vector3)(U.FromAngle(Random.Range(0, 360f)) * Random.Range(2f, 5f) * size);
                Pop(pos, Art.Get("spark"), new Color(1f, Random.Range(.5f, 1f), .2f), .25f * size, .05f, Random.Range(.3f, .6f), 32, v, Random.Range(-400, 400));
            }
        }

        /// <summary>Горизонтальный луч от точки вправо, сужается и гаснет.</summary>
        public static void Beam(Vector3 from, float length, float width, Color c, float life = .5f)
        {
            var f = Pop(from + Vector3.right * length / 2f, Art.Pixel, c, width, width, life, 28);
            f.s0 = new Vector3(length, width, 1f);
            f.s1 = new Vector3(length, width * .05f, 1f);
            f.transform.localScale = f.s0;
        }

        public static void Ring(Vector3 pos, float radius, Color c) =>
            Pop(pos, Art.Ring, c, .3f, radius * 2f, .45f, 29);

        void Update()
        {
            t += Time.deltaTime;
            float k = t / life;
            if (k >= 1f) { Destroy(gameObject); return; }
            transform.localScale = Vector3.Lerp(s0, s1, k);
            transform.position += vel * Time.deltaTime;
            vel *= 1f - 2f * Time.deltaTime;
            if (spin != 0) transform.Rotate(0, 0, spin * Time.deltaTime);
            var col = c; col.a *= 1f - k;
            sr.color = col;
        }
    }

    /// <summary>Подбираемые бонусы: рыбка (снимает усталость), ремкомплект, ярость.</summary>
    public class Pickup : MonoBehaviour
    {
        public enum Kind { Fish, Repair, Rage }
        public Kind kind;
        float t;

        public static void Spawn(Kind k, Vector3 pos)
        {
            string sp = k == Kind.Fish ? "fish" : k == Kind.Repair ? "pickup_repair" : "pickup_rage";
            var r = U.MakeSprite("pickup_" + k, Art.Get(sp), pos, k == Kind.Fish ? .45f : .5f, 18);
            r.gameObject.AddComponent<Pickup>().kind = k;
        }

        void Update()
        {
            t += Time.deltaTime;
            transform.position += new Vector3(-1.6f, Mathf.Sin(t * 3f) * .6f, 0) * Time.deltaTime;
            transform.rotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 4f) * 15f);
            var ship = Battle.I != null ? Battle.I.ship : null;
            if (ship != null && ship.Alive && Vector2.Distance(ship.transform.position, transform.position) < 1.0f)
            {
                Battle.I.Collect(kind, transform.position);
                Destroy(gameObject);
                return;
            }
            if (transform.position.x < -U.HalfW - 1) Destroy(gameObject);
        }
    }
}
