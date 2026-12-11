using System.Collections.Generic;
using UnityEngine;

namespace CatSquad
{
    /// <summary>
    /// Загрузка спрайтов из Resources/Art. Если файла нет — рисуем процедурную заглушку,
    /// чтобы игра работала даже без ассетов.
    /// </summary>
    public static class Art
    {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        public static Sprite Get(string name, string fallbackName = null)
        {
            if (cache.TryGetValue(name, out var s)) return s;
            s = Resources.Load<Sprite>("Art/" + name);
            if (s == null && fallbackName != null) s = Resources.Load<Sprite>("Art/" + fallbackName);
            if (s == null) s = Procedural(name);
            cache[name] = s;
            return s;
        }

        static Sprite _circle;
        public static Sprite Circle => _circle != null ? _circle : (_circle = Make(Disc(64, Color.white, 0f)));

        static Sprite _ring;
        public static Sprite Ring => _ring != null ? _ring : (_ring = Make(RingTex(128)));

        static Sprite _pixel;
        public static Sprite Pixel
        {
            get
            {
                if (_pixel != null) return _pixel;
                var t = new Texture2D(4, 4);
                var px = new Color[16];
                for (int i = 0; i < 16; i++) px[i] = Color.white;
                t.SetPixels(px); t.Apply();
                return _pixel = Sprite.Create(t, new Rect(0, 0, 4, 4), new Vector2(.5f, .5f), 4);
            }
        }

        // ---------- процедурные заглушки ----------
        static Sprite Procedural(string name)
        {
            if (name.StartsWith("cat")) return Make(CatFace(64));
            if (name.StartsWith("laser")) return Make(Capsule(10, 40, name.Contains("enemy") ? new Color(1f, .3f, .3f) : new Color(.4f, .9f, 1f)));
            if (name.StartsWith("bg")) return MakeFull(Stars(256));
            if (name == "fish") return Make(Fish(64));
            if (name == "bow") return Make(Bow(64));
            if (name.StartsWith("food_")) return Make(Food(64, name));
            if (name == "ship") return Make(Disc(96, new Color(.5f, .7f, 1f), .2f));
            if (name.StartsWith("boss")) return Make(Disc(128, new Color(.8f, .2f, .9f), .25f));
            if (name.StartsWith("enemy")) return Make(Disc(80, new Color(.4f, 1f, .4f), .25f));
            return Make(Disc(48, Color.yellow, .2f));
        }

        static Sprite Make(Texture2D t) =>
            Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(.5f, .5f), 100f);

        static Sprite MakeFull(Texture2D t) =>
            Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(.5f, .5f), 100f, 0, SpriteMeshType.FullRect);

        static Texture2D New(int w, int h)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var clear = new Color[w * h];
            t.SetPixels(clear);
            return t;
        }

        static Texture2D Disc(int size, Color c, float dark)
        {
            var t = New(size, size);
            float r = size / 2f - 1;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = x - size / 2f + .5f, dy = y - size / 2f + .5f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                if (d > r) continue;
                float shade = 1f - dark * (d / r);
                var col = c * shade; col.a = Mathf.Clamp01(r - d);
                t.SetPixel(x, y, col);
            }
            t.Apply();
            return t;
        }

        static Texture2D RingTex(int size)
        {
            var t = New(size, size);
            float r = size / 2f - 2;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = x - size / 2f, dy = y - size / 2f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(1f - Mathf.Abs(d - (r - 5)) / 5f);
                if (a > 0) t.SetPixel(x, y, new Color(1, 1, 1, a));
            }
            t.Apply();
            return t;
        }

        static Texture2D Capsule(int w, int h, Color c)
        {
            var t = New(w, h);
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float cy = Mathf.Clamp(y, w / 2f, h - w / 2f);
                float d = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(w / 2f, cy));
                if (d < w / 2f) t.SetPixel(x, y, Color.Lerp(Color.white, c, d / (w / 2f)));
            }
            t.Apply();
            return t;
        }

        static Texture2D Stars(int size)
        {
            var t = New(size, size);
            var bg = new Color(.04f, .03f, .1f, 1f);
            var px = new Color[size * size];
            for (int i = 0; i < px.Length; i++) px[i] = bg;
            var rnd = new System.Random(7);
            for (int i = 0; i < 70; i++)
                px[rnd.Next(size) * size + rnd.Next(size)] = Color.white * (float)(.4 + rnd.NextDouble() * .6);
            t.SetPixels(px); t.wrapMode = TextureWrapMode.Repeat; t.Apply();
            return t;
        }

        static Texture2D CatFace(int s)
        {
            var t = New(s, s);
            var fur = Color.white; var ink = new Color(.1f, .1f, .1f);
            float cx = s / 2f, cy = s * .42f, r = s * .33f;
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                var p = new Vector2(x + .5f, y + .5f);
                bool head = Vector2.Distance(p, new Vector2(cx, cy)) < r;
                bool earL = InTri(p, new Vector2(cx - r, cy + r * .3f), new Vector2(cx - r * .2f, cy + r * .8f), new Vector2(cx - r * .8f, s - 2));
                bool earR = InTri(p, new Vector2(cx + r, cy + r * .3f), new Vector2(cx + r * .2f, cy + r * .8f), new Vector2(cx + r * .8f, s - 2));
                if (head || earL || earR) t.SetPixel(x, y, fur);
                if (Vector2.Distance(p, new Vector2(cx - r * .4f, cy + r * .15f)) < r * .14f ||
                    Vector2.Distance(p, new Vector2(cx + r * .4f, cy + r * .15f)) < r * .14f ||
                    Vector2.Distance(p, new Vector2(cx, cy - r * .2f)) < r * .09f)
                    t.SetPixel(x, y, ink);
            }
            t.Apply();
            return t;
        }

        static Texture2D Fish(int s)
        {
            var t = New(s, s / 2);
            var c = new Color(.5f, .8f, 1f);
            for (int y = 0; y < s / 2; y++)
            for (int x = 0; x < s; x++)
            {
                var p = new Vector2(x, y);
                float ex = (x - s * .4f) / (s * .32f), ey = (y - s / 4f) / (s * .17f);
                bool body = ex * ex + ey * ey < 1f;
                bool tail = InTri(p, new Vector2(s * .68f, s / 4f), new Vector2(s - 2, 2), new Vector2(s - 2, s / 2f - 2));
                if (body || tail) t.SetPixel(x, y, c);
                if (Vector2.Distance(p, new Vector2(s * .2f, s * .28f)) < 3) t.SetPixel(x, y, Color.black);
            }
            t.Apply();
            return t;
        }

        static Texture2D Bow(int s)
        {
            var t = New(s, s);
            var pink = new Color(1f, .45f, .7f);
            var dark = new Color(.75f, .2f, .45f);
            float c = s / 2f;
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                var p = new Vector2(x + .5f, y + .5f);
                bool l = InTri(p, new Vector2(c, c), new Vector2(3, c + s * .3f), new Vector2(3, c - s * .3f));
                bool r = InTri(p, new Vector2(c, c), new Vector2(s - 3, c + s * .3f), new Vector2(s - 3, c - s * .3f));
                if (l || r) t.SetPixel(x, y, pink);
                if (Vector2.Distance(p, new Vector2(c, c)) < s * .12f) t.SetPixel(x, y, dark);
            }
            t.Apply();
            return t;
        }

        /// <summary>Еда для котиков: миска корма, сливки, банка тунца.</summary>
        static Texture2D Food(int s, string kind)
        {
            var t = New(s, s);
            float c = s / 2f;
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                var p = new Vector2(x + .5f, y + .5f);
                float dx = (p.x - c) / (s * .44f);
                if (kind == "food_bowl")
                {
                    // миска: полукруг снизу, горка корма сверху
                    float by = (p.y - s * .42f) / (s * .3f);
                    if (by <= 0 && dx * dx + by * by < 1f) t.SetPixel(x, y, Color.Lerp(new Color(.9f, .25f, .3f), new Color(.6f, .1f, .15f), -by));
                    else if (by > 0 && by < .55f && Mathf.Abs(dx) < .9f - by * .9f)
                        t.SetPixel(x, y, ((x / 5 + y / 5) % 2 == 0) ? new Color(.65f, .4f, .2f) : new Color(.8f, .52f, .28f));
                }
                else if (kind == "food_cream")
                {
                    // кувшинчик со сливками
                    bool body = Mathf.Abs(p.x - c) < s * (.22f + .06f * Mathf.Sin(p.y / s * 3f)) && p.y > s * .1f && p.y < s * .78f;
                    bool neck = Mathf.Abs(p.x - c) < s * .15f && p.y >= s * .78f && p.y < s * .9f;
                    bool handle = Mathf.Abs(Vector2.Distance(p, new Vector2(c + s * .3f, s * .5f)) - s * .12f) < s * .04f && p.x > c + s * .25f;
                    if (body || neck || handle) t.SetPixel(x, y, p.y > s * .6f && !handle ? new Color(1f, .97f, .88f) : new Color(.6f, .8f, 1f));
                }
                else
                {
                    // банка тунца
                    float ey = (p.y - s * .5f) / (s * .3f);
                    bool can = Mathf.Abs(dx) < 1f && Mathf.Abs(ey) < 1f;
                    if (!can) continue;
                    Color col = new Color(.75f, .78f, .82f);
                    if (Mathf.Abs(ey) < .55f) col = new Color(.25f, .5f, .9f);
                    if (Mathf.Abs(ey) < .25f && Mathf.Abs(dx) < .6f) col = new Color(1f, .6f, .65f);
                    t.SetPixel(x, y, col);
                }
            }
            t.Apply();
            return t;
        }

        static bool InTri(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = Sign(p, a, b), d2 = Sign(p, b, c), d3 = Sign(p, c, a);
            bool neg = d1 < 0 || d2 < 0 || d3 < 0, pos = d1 > 0 || d2 > 0 || d3 > 0;
            return !(neg && pos);
        }

        static float Sign(Vector2 p1, Vector2 p2, Vector2 p3) =>
            (p1.x - p3.x) * (p2.y - p3.y) - (p2.x - p3.x) * (p1.y - p3.y);
    }
}
