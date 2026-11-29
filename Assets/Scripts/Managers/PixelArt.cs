using UnityEngine;
using System.Collections.Generic;

// Небольшой набор примитивов для процедурной пиксель-графики (y направлена вверх).
public class PixelCanvas
{
    public readonly int w, h;
    public readonly Color[] px;

    public PixelCanvas(int w, int h)
    {
        this.w = w;
        this.h = h;
        px = new Color[w * h];
    }

    public void Px(int x, int y, Color c)
    {
        if (x >= 0 && x < w && y >= 0 && y < h) px[y * w + x] = c;
    }

    public void Rect(int x0, int y0, int x1, int y1, Color c)
    {
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
                Px(x, y, c);
    }

    public void Ell(float cx, float cy, float rx, float ry, Color c)
    {
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float dx = (x + 0.5f - cx) / rx;
                float dy = (y + 0.5f - cy) / ry;
                if (dx * dx + dy * dy <= 1f) px[y * w + x] = c;
            }
    }

    public void Ring(float cx, float cy, float r0, float r1, Color c)
    {
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float dx = x + 0.5f - cx;
                float dy = y + 0.5f - cy;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                if (d >= r0 && d <= r1) px[y * w + x] = c;
            }
    }

    public void Tri(float x0, float y0, float x1, float y1, float x2, float y2, Color c)
    {
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float fx = x + 0.5f, fy = y + 0.5f;
                float d1 = (fx - x1) * (y0 - y1) - (x0 - x1) * (fy - y1);
                float d2 = (fx - x2) * (y1 - y2) - (x1 - x2) * (fy - y2);
                float d3 = (fx - x0) * (y2 - y0) - (x2 - x0) * (fy - y0);
                bool neg = d1 < 0 || d2 < 0 || d3 < 0;
                bool pos = d1 > 0 || d2 > 0 || d3 > 0;
                if (!(neg && pos)) px[y * w + x] = c;
            }
    }

    public void Line(float x0, float y0, float x1, float y1, Color c, float thick = 1f)
    {
        int steps = Mathf.CeilToInt(Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0)) * 2f) + 1;
        float r = thick * 0.5f;
        for (int i = 0; i <= steps; i++)
        {
            float t = (float)i / steps;
            float cx = Mathf.Lerp(x0, x1, t) + 0.5f;
            float cy = Mathf.Lerp(y0, y1, t) + 0.5f;
            for (int y = Mathf.FloorToInt(cy - r - 1); y <= Mathf.CeilToInt(cy + r + 1); y++)
                for (int x = Mathf.FloorToInt(cx - r - 1); x <= Mathf.CeilToInt(cx + r + 1); x++)
                {
                    float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
                    if (dx * dx + dy * dy <= r * r + 0.1f) Px(x, y, c);
                }
        }
    }

    // Левая половина перезаписывает правую -> симметричные существа рисуем только слева
    public void MirrorLeft()
    {
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w / 2; x++)
                px[y * w + (w - 1 - x)] = px[y * w + x];
    }

    public void Outline(Color c)
    {
        Color[] src = (Color[])px.Clone();
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                if (src[y * w + x].a > 0.01f) continue;
                bool near = (x > 0 && src[y * w + x - 1].a > 0.01f) || (x < w - 1 && src[y * w + x + 1].a > 0.01f)
                         || (y > 0 && src[(y - 1) * w + x].a > 0.01f) || (y < h - 1 && src[(y + 1) * w + x].a > 0.01f);
                if (near) px[y * w + x] = c;
            }
    }

    // Включает мягкую "реалистичную" обработку крупных спрайтов (персонажи, враги, боссы)
    public static bool Realistic = false;

    // Объём: свет сверху-слева, тени снизу-справа, чёрный контур заменяется тёмным оттенком цвета персонажа,
    // затем спрайт увеличивается вдвое и сглаживается
    Color[] Enhance(out int nw, out int nh)
    {
        Color[] src = (Color[])px.Clone();
        Color[] lit = new Color[w * h];
        System.Func<int, int, bool> solid = (x, y) => x >= 0 && x < w && y >= 0 && y < h && src[y * w + x].a > 0.01f;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                Color col = src[y * w + x];
                if (col.a <= 0.01f) continue;
                bool dark = col.r + col.g + col.b < 0.55f;
                bool edge = !solid(x - 1, y) || !solid(x + 1, y) || !solid(x, y - 1) || !solid(x, y + 1);
                if (dark && edge)
                {
                    // контур: тёмная версия ближайшего цвета вместо чистого чёрного
                    Color n = col;
                    float best = 0f;
                    for (int dy = -1; dy <= 1; dy++)
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            if (!solid(x + dx, y + dy)) continue;
                            Color q = src[(y + dy) * w + x + dx];
                            float b = q.r + q.g + q.b;
                            if (b > best && b >= 0.55f) { best = b; n = q; }
                        }
                    if (best > 0f) col = new Color(n.r * 0.32f, n.g * 0.32f, n.b * 0.34f, 1f);
                }
                else
                {
                    float ny = (y + 0.5f) / h, nx = (x + 0.5f) / w;
                    float k = 1f + 0.16f * (ny - 0.5f) - 0.10f * (nx - 0.5f);
                    if (!solid(x - 1, y) || !solid(x, y + 1)) k *= 1.12f;       // свет по левой и верхней кромке
                    if (!solid(x + 1, y) || !solid(x, y - 1)) k *= 0.80f;       // тень по правой и нижней кромке
                    col = new Color(Mathf.Clamp01(col.r * k), Mathf.Clamp01(col.g * k), Mathf.Clamp01(col.b * k), col.a);
                }
                lit[y * w + x] = col;
            }

        nw = w * 2; nh = h * 2;
        Color[] up = new Color[nw * nh];
        for (int y = 0; y < nh; y++)
            for (int x = 0; x < nw; x++)
                up[y * nw + x] = lit[(y / 2) * w + x / 2];

        // мягкое сглаживание (фильтр 3x3 с учётом прозрачности)
        Color[] outp = new Color[nw * nh];
        for (int y = 0; y < nh; y++)
            for (int x = 0; x < nw; x++)
            {
                float r = 0, g = 0, b = 0, a = 0, wt = 0;
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int xx = x + dx, yy = y + dy;
                        if (xx < 0 || xx >= nw || yy < 0 || yy >= nh) continue;
                        float k = (dx == 0 && dy == 0) ? 4f : (dx == 0 || dy == 0) ? 2f : 1f;
                        Color q = up[yy * nw + xx];
                        r += q.r * q.a * k; g += q.g * q.a * k; b += q.b * q.a * k; a += q.a * k; wt += k;
                    }
                if (a <= 0.0001f) continue;
                outp[y * nw + x] = new Color(r / a, g / a, b / a, a / wt);
            }
        return outp;
    }

    public Sprite ToSprite(float pivotX = 0.5f, float pivotY = 0.5f, float ppu = -1)
    {
        if (Realistic && h >= 24)
        {
            int nw, nh;
            Color[] big = Enhance(out nw, out nh);
            Texture2D bt = new Texture2D(nw, nh, TextureFormat.RGBA32, false);
            bt.filterMode = FilterMode.Bilinear;
            bt.wrapMode = TextureWrapMode.Clamp;
            bt.SetPixels(big);
            bt.Apply();
            return Sprite.Create(bt, new Rect(0, 0, nw, nh), new Vector2(pivotX, pivotY), (ppu > 0 ? ppu : w) * 2f);
        }

        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.SetPixels(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(pivotX, pivotY), ppu > 0 ? ppu : w);
    }
}

public enum BulletStyle { Round, Slug, Streak, Laser, Orb, Rocket, Flame, Slash, Boomerang, Star, Bolt, Shard, Grenade, Drop }

public static class PixelArt
{
    static readonly Color K = new Color(0.08f, 0.06f, 0.1f);
    static readonly Color W = Color.white;
    static readonly Color R = new Color(0.95f, 0.2f, 0.2f);
    static readonly Color Y = new Color(1f, 0.85f, 0.25f);
    static readonly Color O = new Color(1f, 0.55f, 0.12f);
    static readonly Color S = new Color(0.72f, 0.75f, 0.82f);
    static readonly Color D = new Color(0.42f, 0.44f, 0.52f);
    static readonly Color DD = new Color(0.25f, 0.26f, 0.32f);
    static readonly Color Brown = new Color(0.5f, 0.32f, 0.18f);
    static readonly Color DBrown = new Color(0.3f, 0.18f, 0.1f);
    static readonly Color Skin = new Color(0.9f, 0.72f, 0.55f);
    static readonly Color Bone = new Color(0.92f, 0.9f, 0.78f);
    static readonly Color Cyan = new Color(0.45f, 0.9f, 1f);
    static readonly Color Green = new Color(0.35f, 0.9f, 0.4f);

    static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

    static Color Dk(Color c, float f = 0.65f) { return new Color(c.r * f, c.g * f, c.b * f, 1f); }
    static Color Lt(Color c) { return Color.Lerp(c, Color.white, 0.35f); }
    static string Key(string n, Color c) { return n + ColorUtility.ToHtmlStringRGBA(c); }

    static Sprite Cached(string key, System.Func<Sprite> make)
    {
        Sprite s;
        if (!cache.TryGetValue(key, out s)) { s = make(); cache[key] = s; }
        return s;
    }

    // ================= ВРАГИ (24x24) =================

    static PixelCanvas E() { return new PixelCanvas(24, 24); }

    public static Sprite Slime(Color a, bool crown = false)
    {
        return Cached(Key(crown ? "slimeC" : "slime", a), () =>
        {
            var c = E(); Color b = Dk(a), l = Lt(a);
            c.Ell(12, 8, 10.5f, 7.5f, a);
            c.Rect(2, 1, 21, 3, b);
            c.Ell(12, 1.5f, 9, 2, a);
            c.Ell(7.5f, 12, 2.2f, 1.4f, l);
            c.Px(6, 10, l);
            c.Rect(7, 8, 9, 10, W); c.Rect(14, 8, 16, 10, W);
            c.Rect(8, 8, 8, 9, K); c.Rect(15, 8, 15, 9, K);
            c.Rect(10, 5, 13, 5, K); c.Px(9, 6, K); c.Px(14, 6, K);
            if (crown)
            {
                c.Rect(8, 15, 15, 16, Y);
                c.Tri(8, 17, 10, 17, 9, 20, Y); c.Tri(11, 17, 13, 17, 12, 21, Y); c.Tri(14, 17, 16, 17, 15, 20, Y);
                c.Px(12, 16, R);
            }
            c.Outline(K);
            return c.ToSprite();
        });
    }

    public static Sprite Goblin(Color a)
    {
        return Cached(Key("goblin", a), () =>
        {
            var c = E(); Color b = Dk(a);
            c.Ell(4, 15, 3.2f, 2, a);
            c.Ell(12, 14, 7, 5.5f, a);
            c.Rect(8, 14, 9, 15, Y); c.Px(9, 14, K);
            c.Rect(11, 11, 11, 13, b);
            c.Rect(8, 10, 11, 10, K); c.Px(9, 9, W);
            c.Rect(6, 3, 11, 8, Brown);
            c.Rect(6, 5, 11, 5, DBrown);
            c.Rect(3, 4, 5, 8, a);
            c.Rect(7, 0, 9, 2, b);
            c.MirrorLeft();
            c.Line(20, 5, 20, 12, S, 1.5f); c.Rect(19, 4, 21, 4, Brown);
            c.Outline(K);
            return c.ToSprite();
        });
    }

    public static Sprite Wolf(Color a)
    {
        return Cached(Key("wolf", a), () =>
        {
            var c = E(); Color b = Dk(a), l = Lt(a);
            c.Tri(3, 15, 7, 15, 4, 22, a);
            c.Ell(12, 13, 8, 7, a);
            c.Ell(4.5f, 10, 3, 3, l);
            c.Tri(5, 16, 8, 16, 5.5f, 20, b);
            c.Rect(7, 14, 9, 15, Y); c.Px(9, 14, K);
            c.Ell(12, 8.5f, 4, 3, l);
            c.Rect(11, 9, 11, 10, K);
            c.Px(8, 5, W); c.Px(9, 6, W);
            c.Rect(6, 0, 10, 4, a); c.Rect(6, 0, 8, 1, b);
            c.MirrorLeft();
            c.Rect(11, 8, 12, 9, K);
            c.Line(19, 2, 23, 9, a, 2);
            c.Outline(K);
            return c.ToSprite();
        });
    }

    public static Sprite Spider(Color a)
    {
        return Cached(Key("spider", a), () =>
        {
            var c = E(); Color b = Dk(a, 0.75f);
            c.Line(8, 10, 2, 17, b, 1.5f); c.Line(2, 17, 1, 13, b, 1.2f);
            c.Line(8, 9, 1, 10, b, 1.5f); c.Line(1, 10, 1, 5, b, 1.2f);
            c.Line(8, 8, 2, 5, b, 1.5f); c.Line(2, 5, 2, 1, b, 1.2f);
            c.Line(9, 7, 5, 2, b, 1.5f);
            c.Ell(12, 8, 6, 5.5f, a);
            c.Ell(12, 16, 4.5f, 3.5f, b);
            c.Rect(9, 16, 10, 17, R);
            c.Rect(11, 6, 11, 10, R);
            c.MirrorLeft();
            c.Outline(K);
            return c.ToSprite();
        });
    }

    public static Sprite Snake(Color a)
    {
        return Cached(Key("snake", a), () =>
        {
            var c = E(); Color b = Dk(a), l = Lt(a);
            c.Ell(12, 4, 9.5f, 3.5f, a);
            c.Ell(12, 4, 6, 1.2f, b);
            c.Rect(9, 6, 11, 12, a);
            c.Ell(12, 15, 7.5f, 4.5f, a);
            c.Ell(12, 15, 3.5f, 3, l);
            c.Ell(12, 19, 3.5f, 3, a);
            c.Rect(10, 19, 10, 20, Y); c.Px(10, 19, K);
            c.MirrorLeft();
            c.Rect(11, 15, 12, 16, R);
            c.Outline(K);
            return c.ToSprite();
        });
    }

    public static Sprite Imp(Color a)
    {
        return Cached(Key("imp", a), () =>
        {
            var c = E(); Color b = Dk(a), l = Lt(a);
            c.Tri(8, 11, 1, 20, 2, 8, b);
            c.Tri(6.5f, 20, 8.5f, 20, 6, 23, Bone);
            c.Ell(12, 16, 5, 4, a);
            c.Rect(8, 16, 9, 17, Y);
            c.Rect(10, 13, 11, 13, K);
            c.Ell(12, 8.5f, 4.5f, 5, a);
            c.Ell(12, 8, 2.5f, 3, l);
            c.Rect(8, 1, 9, 4, b); c.Rect(7, 0, 9, 0, K);
            c.Rect(5, 7, 7, 8, a);
            c.MirrorLeft();
            c.Line(15, 3, 20, 5, a, 1.5f); c.Tri(20, 3, 20, 8, 23, 5, a);
            c.Outline(K);
            return c.ToSprite();
        });
    }

    public static Sprite Zombie(Color a)
    {
        return Cached(Key("zombie", a), () =>
        {
            var c = E(); Color b = Dk(a), l = Lt(a);
            c.Ell(12, 17, 5, 4.5f, a);
            c.Rect(8, 20, 10, 21, DBrown);
            c.Rect(8, 17, 9, 18, W); c.Px(9, 17, K);
            c.Rect(9, 14, 11, 14, K); c.Px(10, 14, W);
            c.Rect(7, 6, 11, 13, new Color(0.35f, 0.3f, 0.5f));
            c.Rect(9, 8, 10, 9, new Color(0.55f, 0.1f, 0.12f));
            c.Rect(2, 11, 6, 12, a); c.Rect(1, 10, 2, 13, l);
            c.Rect(8, 1, 10, 5, new Color(0.25f, 0.25f, 0.35f));
            c.Rect(7, 0, 10, 0, K);
            c.MirrorLeft();
            c.Outline(K);
            return c.ToSprite();
        });
    }

    public static Sprite Bat(Color a)
    {
        return Cached(Key("bat", a), () =>
        {
            var c = E(); Color b = Dk(a), l = Lt(a);
            c.Tri(10, 14, 1, 20, 1, 8, b);
            c.Tri(10, 11, 4, 3, 1, 8, b);
            c.Line(10, 14, 1, 20, a, 1); c.Line(10, 12, 1, 8, a, 1);
            c.Ell(12, 12, 3.5f, 4.5f, a);
            c.Tri(9.5f, 15, 10.5f, 15, 9, 19, a);
            c.Rect(10, 13, 10, 14, R);
            c.Px(11, 10, W);
            c.MirrorLeft();
            c.Outline(K);
            return c.ToSprite();
        });
    }

    public static Sprite Orc(Color a)
    {
        return Cached(Key("orc", a), () =>
        {
            var c = E(); Color b = Dk(a), l = Lt(a);
            c.Ell(12, 17, 5.5f, 4.5f, a);
            c.Rect(8, 17, 9, 18, R); c.Line(7, 20, 10, 18, K);
            c.Rect(9, 13, 11, 13, K); c.Tri(8, 13, 9.5f, 13, 8, 16, W);
            c.Rect(5, 6, 11, 12, D);
            c.Rect(5, 8, 11, 8, DD);
            c.Ell(4.5f, 12, 3, 2.5f, S);
            c.Rect(2, 5, 4, 11, a);
            c.Rect(6, 0, 10, 5, b);
            c.MirrorLeft();
            c.Line(21, 3, 21, 16, Brown, 2); c.Ell(21, 17, 2.5f, 2.5f, D);
            c.Outline(K);
            return c.ToSprite();
        });
    }

    public static Sprite Troll(Color a)
    {
        return Cached(Key("troll", a), () =>
        {
            var c = E(); Color b = Dk(a), l = Lt(a);
            c.Ell(12, 8, 8.5f, 7.5f, a);
            c.Ell(12, 7, 5, 5, l);
            c.Ell(12, 17.5f, 4.5f, 4, a);
            c.Rect(9, 17, 10, 18, Y); c.Px(10, 17, K);
            c.Rect(9, 14, 11, 14, K); c.Px(9, 13, W);
            c.Rect(2, 5, 4, 14, a); c.Ell(3, 4, 2.5f, 2, b);
            c.Rect(7, 0, 10, 2, b);
            c.MirrorLeft();
            c.Line(21, 1, 21, 15, Brown, 2); c.Ell(21, 17, 2.5f, 3, Brown);
            c.Px(20, 18, D); c.Px(22, 16, D);
            c.Outline(K);
            return c.ToSprite();
        });
    }

    public static Sprite Golem(Color a, bool crystal)
    {
        return Cached(Key(crystal ? "crystal" : "golem", a), () =>
        {
            var c = E(); Color b = Dk(a), l = Lt(a);
            c.Rect(5, 1, 11, 5, b);
            c.Ell(12, 10, 8.5f, 6.5f, a);
            c.Ell(12, 18, 4.5f, 3.5f, a);
            c.Ell(4, 10, 3, 5, a);
            c.Rect(9, 18, 10, 18, crystal ? Cyan : R);
            c.Rect(9, 17, 10, 17, crystal ? Cyan : R);
            if (crystal)
            {
                c.Tri(6, 14, 9, 14, 7, 20, Cyan); c.Tri(10, 15, 12, 15, 11.5f, 22, W);
                c.Tri(4, 8, 7, 8, 3, 13, Cyan);
            }
            else
            {
                c.Line(8, 12, 12, 8, DD, 1); c.Line(12, 8, 10, 4, DD, 1);
                c.Rect(7, 11, 8, 12, l);
            }
            c.MirrorLeft();
            c.Outline(K);
            return c.ToSprite();
        });
    }

    public static Sprite Werewolf(Color a)
    {
        return Cached(Key("werewolf", a), () =>
        {
            var c = E(); Color b = Dk(a), l = Lt(a);
            c.Tri(6, 17, 9, 17, 6, 23, a);
            c.Ell(12, 17, 5, 4, a);
            c.Ell(12, 14, 3, 2, l);
            c.Rect(8, 17, 9, 18, Y);
            c.Rect(11, 14, 11, 15, K); c.Px(9, 12, W);
            c.Ell(12, 8.5f, 7, 5.5f, a);
            c.Ell(12, 8, 3.5f, 3, l);
            c.Rect(2, 4, 4, 12, a);
            c.Tri(1, 4, 2, 1, 4, 4, W); c.Tri(3, 3, 3.5f, 0, 5, 3, W);
            c.Rect(7, 0, 10, 3, b);
            c.MirrorLeft();
            c.Outline(K);
            return c.ToSprite();
        });
    }

    public static Sprite Turret(Color a)
    {
        return Cached(Key("turret", a), () =>
        {
            var c = E(); Color b = Dk(a), l = Lt(a);
            c.Rect(3, 1, 11, 4, D); c.Rect(3, 4, 11, 4, S);
            c.Rect(8, 5, 11, 7, DD);
            c.Ell(12, 11, 7, 5.5f, a);
            c.Ell(10, 13, 2.5f, 1.5f, l);
            c.Px(4, 2, S); c.Px(6, 2, S);
            c.Rect(8, 10, 11, 11, R);
            c.MirrorLeft();
            c.Rect(10, 14, 13, 21, DD); c.Rect(10, 21, 13, 21, S); c.Rect(11, 20, 12, 21, K);
            c.Outline(K);
            return c.ToSprite();
        });
    }

    public static Sprite Sentry(Color a)
    {
        return Cached(Key("sentry", a), () =>
        {
            var c = E(); Color b = Dk(a), l = Lt(a);
            c.Line(9, 8, 5, 1, DD, 2);
            c.Rect(5, 0, 8, 1, D);
            c.Ell(12, 14, 7, 7, b);
            c.Ell(12, 14, 5.5f, 5.5f, a);
            c.Ell(12, 14, 3.5f, 3.5f, l);
            c.Ell(12, 14, 1.8f, 1.8f, W);
            c.Tri(1, 14, 5, 16, 5, 12, S);
            c.Tri(10, 22, 14, 22, 12, 19, S);
            c.Tri(4, 20, 6, 21, 7, 18, S);
            c.MirrorLeft();
            c.Outline(K);
            return c.ToSprite();
        });
    }

    public static Sprite Charger(Color a, bool crown = false)
    {
        return Cached(Key(crown ? "boar" : "charger", a), () =>
        {
            var c = E(); Color b = Dk(a), l = Lt(a);
            c.Ell(12, 9, 10, 7, a);
            c.Tri(5, 15, 3, 21, 9, 17, b);
            c.Ell(12, 12, 7, 6, a);
            c.Ell(12, 8, 4.5f, 3.2f, new Color(0.9f, 0.62f, 0.58f));
            c.Rect(10, 8, 10, 9, K);
            c.Rect(7, 13, 8, 14, R); c.Line(6, 16, 9, 14, K);
            c.Tri(6, 10, 3, 4, 8, 6, W);
            c.Rect(4, 0, 7, 3, K);
            c.MirrorLeft();
            if (crown)
            {
                c.Rect(8, 18, 15, 19, Y);
                c.Tri(8, 20, 10, 20, 9, 23, Y); c.Tri(11, 20, 13, 20, 12, 23, Y); c.Tri(14, 20, 16, 20, 15, 23, Y);
            }
            c.Outline(K);
            return c.ToSprite();
        });
    }

    public static Sprite Shaman(Color a)
    {
        return Cached(Key("shaman", a), () =>
        {
            var c = E(); Color b = Dk(a), l = Lt(a);
            c.Rect(4, 1, 11, 3, a);
            c.Rect(5, 4, 11, 8, a);
            c.Rect(6, 9, 11, 12, a);
            c.Rect(4, 1, 11, 1, Y);
            c.Rect(9, 4, 11, 10, b);
            c.Ell(12, 15.5f, 6, 6, b);
            c.Ell(12, 14.5f, 4, 3.5f, K);
            c.Rect(9, 14, 10, 15, Green);
            c.Ell(12, 20, 2, 1.2f, Bone);
            c.Rect(3, 8, 5, 11, b);
            c.MirrorLeft();
            c.Line(20, 1, 20, 17, Brown, 1.5f);
            c.Ell(20, 19, 2.3f, 2.3f, Green); c.Ell(20, 19, 1, 1, W);
            c.Outline(K);
            return c.ToSprite();
        });
    }

    public static Sprite Blinker(Color a)
    {
        return Cached(Key("blinker", a), () =>
        {
            var c = E(); Color b = Dk(a), l = Lt(a);
            c.Ring(12, 12, 8f, 10.5f, a);
            c.Ring(12, 12, 6.5f, 8f, b);
            c.Ell(12, 12, 6.5f, 6.5f, new Color(0.1f, 0.04f, 0.2f));
            c.Ell(12, 12, 5, 3.5f, W);
            c.Ell(12, 12, 2.3f, 2.3f, a);
            c.Rect(11, 10, 12, 14, K);
            c.Px(3, 20, l); c.Px(20, 4, l); c.Px(2, 5, a); c.Px(21, 19, a);
            c.Outline(K);
            return c.ToSprite();
        });
    }

    public static Sprite ShieldKnight(Color a)
    {
        return Cached(Key("shieldknight", a), () =>
        {
            var c = E(); Color b = Dk(a), l = Lt(a);
            c.Ell(12, 17, 5.5f, 5, S);
            c.Rect(8, 16, 11, 17, K);
            c.Rect(11, 21, 12, 23, R);
            c.Rect(6, 6, 11, 12, D);
            c.Rect(9, 8, 11, 10, a);
            c.Rect(3, 6, 5, 12, S);
            c.Rect(7, 1, 10, 5, D); c.Rect(7, 0, 10, 0, K);
            c.MirrorLeft();
            c.Line(21, 4, 21, 17, S, 1.5f); c.Rect(19, 5, 23, 5, Brown);
            c.Outline(K);
            return c.ToSprite();
        });
    }

    // отдельный щит - вращается к игроку
    public static Sprite Shield()
    {
        return Cached("shield", () =>
        {
            var c = new PixelCanvas(12, 20);
            c.Ell(6, 10, 4.5f, 9, D);
            c.Ell(6, 10, 3, 7.5f, S);
            c.Rect(5, 3, 6, 17, DD);
            c.Ell(6, 10, 1.5f, 1.5f, Y);
            c.Outline(K);
            return c.ToSprite(0.5f, 0.5f, 20);
        });
    }

    public static Sprite Mortar(Color a)
    {
        return Cached(Key("mortar", a), () =>
        {
            var c = E(); Color b = Dk(a), l = Lt(a);
            c.Rect(4, 4, 19, 8, Brown);
            c.Rect(4, 8, 19, 8, DBrown);
            c.Line(9, 8, 15, 20, D, 5); c.Line(9, 8, 15, 20, S, 2);
            c.Ell(16, 20.5f, 3, 1.5f, K);
            c.Ell(6, 4, 4.5f, 4.5f, DBrown); c.Ell(6, 4, 2.5f, 2.5f, D); c.Px(6, 4, S);
            c.Ell(18, 4, 4.5f, 4.5f, DBrown); c.Ell(18, 4, 2.5f, 2.5f, D); c.Px(18, 4, S);
            c.Ell(21, 10, 2, 2, K); c.Px(21, 12, Y); c.Px(22, 13, O);
            c.Outline(K);
            return c.ToSprite();
        });
    }

    public static Sprite Marksman(Color a)
    {
        return Cached(Key("marksman", a), () =>
        {
            var c = E(); Color b = Dk(a), l = Lt(a);
            c.Rect(4, 1, 11, 4, a); c.Rect(5, 5, 11, 10, a);
            c.Rect(9, 3, 11, 9, b);
            c.Ell(12, 15, 5.5f, 5.5f, b);
            c.Rect(5, 17, 11, 18, DBrown);
            c.Ell(12, 14.5f, 3.5f, 3, K);
            c.Rect(9, 14, 10, 15, R);
            c.MirrorLeft();
            c.Rect(1, 9, 23, 10, DD); c.Rect(1, 7, 5, 10, Brown);
            c.Rect(11, 11, 15, 12, K); c.Px(15, 11, R);
            c.Outline(K);
            return c.ToSprite();
        });
    }

    public static Sprite Ninja(Color a)
    {
        return Cached(Key("ninja", a), () =>
        {
            var c = E(); Color b = Dk(a), l = Lt(a);
            c.Ell(12, 16, 5.5f, 5, a);
            c.Rect(8, 15, 11, 16, Skin); c.Px(9, 15, W); c.Px(9, 16, K);
            c.Rect(6, 18, 11, 19, R);
            c.Rect(6, 5, 11, 12, a);
            c.Rect(6, 7, 11, 7, R);
            c.Rect(3, 6, 5, 12, a); c.Rect(3, 5, 4, 5, Skin);
            c.Rect(7, 0, 10, 4, b);
            c.MirrorLeft();
            c.Line(19, 19, 23, 22, R, 1.5f); c.Line(19, 18, 23, 16, R, 1.5f);
            c.Line(19, 8, 23, 8, W, 1); c.Line(21, 6, 21, 10, W, 1);
            c.Outline(K);
            return c.ToSprite();
        });
    }

    // ================= ГЕРОИ (32x32, аниме-стиль): персонаж = дизайн, скин = цвета одежды =================

    public static Sprite Hero(string kind, Color main, Color accent, bool female = false, Color? pants = null, Color? skirt = null, Color? hairColor = null)
    {
        return Cached(Key("heroA" + kind + (female ? "F" : "M"), main) + ColorUtility.ToHtmlStringRGBA(accent) +
                      (pants.HasValue ? ColorUtility.ToHtmlStringRGBA(pants.Value) : "-") + (skirt.HasValue ? ColorUtility.ToHtmlStringRGBA(skirt.Value) : "-") + (hairColor.HasValue ? ColorUtility.ToHtmlStringRGBA(hairColor.Value) : "-"), () =>
        {
            var c = new PixelCanvas(32, 32);
            Color dark = Dk(main, 0.6f);
            Color pantsC = pants ?? dark;      // штаны парней
            Color skirtC = skirt ?? main;      // юбка девушек
            Color skin = new Color(1f, 0.88f, 0.78f);
            Color hair, hairD, eye;
            switch (kind)
            {
                case "Rogue": hair = female ? new Color(0.55f, 0.3f, 0.85f) : new Color(0.16f, 0.16f, 0.32f); eye = female ? new Color(1f, 0.8f, 0.2f) : new Color(1f, 0.25f, 0.3f); break;
                case "Mage": hair = female ? new Color(1f, 0.6f, 0.8f) : new Color(0.9f, 0.93f, 1f); eye = female ? new Color(0.6f, 0.4f, 1f) : new Color(0.7f, 0.4f, 1f); break;
                case "Tank": hair = female ? new Color(1f, 0.55f, 0.15f) : new Color(0.85f, 0.2f, 0.15f); eye = female ? new Color(0.3f, 0.85f, 0.4f) : new Color(1f, 0.7f, 0.15f); break;
                case "Archer": hair = female ? new Color(0.5f, 0.85f, 0.45f) : new Color(0.3f, 0.6f, 0.25f); eye = female ? new Color(0.3f, 0.8f, 0.9f) : new Color(1f, 0.75f, 0.2f); break;
                case "Pyro": hair = female ? new Color(1f, 0.3f, 0.4f) : new Color(1f, 0.5f, 0.1f); eye = female ? new Color(1f, 0.6f, 0.1f) : new Color(1f, 0.85f, 0.2f); break;
                case "Samurai": hair = female ? new Color(0.2f, 0.25f, 0.5f) : new Color(0.12f, 0.1f, 0.15f); eye = female ? new Color(1f, 0.5f, 0.6f) : new Color(0.85f, 0.2f, 0.2f); break;
                case "Priest": hair = female ? new Color(1f, 0.95f, 0.75f) : new Color(0.9f, 0.8f, 0.55f); eye = female ? new Color(0.5f, 0.9f, 0.7f) : new Color(0.4f, 0.7f, 1f); break;
                case "Pirate": hair = female ? new Color(0.9f, 0.3f, 0.2f) : new Color(0.45f, 0.2f, 0.1f); eye = female ? new Color(0.2f, 0.8f, 0.7f) : new Color(0.3f, 0.7f, 0.9f); break;
                case "Ninja": hair = female ? new Color(0.85f, 0.8f, 0.95f) : new Color(0.2f, 0.2f, 0.3f); eye = female ? new Color(0.75f, 0.5f, 1f) : new Color(0.3f, 0.9f, 1f); break;
                case "School": hair = female ? new Color(0.32f, 0.18f, 0.12f) : new Color(0.15f, 0.12f, 0.12f); eye = female ? new Color(0.35f, 0.55f, 0.85f) : new Color(0.5f, 0.35f, 0.2f); break;
                case "Engineer": hair = female ? new Color(0.2f, 0.78f, 0.78f) : new Color(0.5f, 0.32f, 0.2f); eye = female ? new Color(1f, 0.6f, 0.2f) : new Color(0.3f, 0.85f, 0.4f); break;
                default: hair = female ? new Color(1f, 0.85f, 0.4f) : new Color(0.62f, 0.36f, 0.18f); eye = new Color(0.3f, 0.6f, 1f); break;
            }
            if (female && hairColor.HasValue) hair = hairColor.Value;   // скин задаёт волосы девушек
            hairD = Dk(hair, 0.7f);
            bool longHair = female || kind == "Mage";

            // --- задние волосы ---
            c.Ell(16, 21.5f, 9.6f, 9f, hair);
            if (longHair) { c.Rect(5, female ? 1 : 6, 15, 20, hair); c.Rect(5, female ? 1 : 6, 7, 12, hairD); }
            if (kind == "Mage" && female) { c.Ell(5.5f, 15, 3.2f, 8f, hair); }
            if (kind == "Engineer" && female) { c.Ell(5.5f, 22, 3f, 7f, hair); }
            if (kind == "Tank" && female) { c.Rect(5, 5, 15, 18, hair); }

            // --- тело ---
            c.Rect(12, 1, 14, 5, female ? skin : pantsC);
            if (!female) c.Rect(11, 5, 15, 6, pantsC);
            c.Rect(11, 0, 14, 1, K);
            c.Rect(11, 6, 15, 13, main);
            c.Rect(11, 8, 15, 8, accent);
            c.Rect(8, 7, 10, 12, main);
            c.Rect(8, 6, 9, 7, skin);
            if (female) { c.Rect(10, 3, 15, 8, main); c.Rect(10, 3, 15, 3, accent); c.Rect(12, 1, 14, 2, skin); c.Rect(11, 0, 14, 0, K); }

            // --- голова ---
            c.Ell(16, 21, 8.2f, 7.3f, skin);
            c.Rect(14, 13, 15, 14, skin);

            // --- глаза ---
            c.Rect(11, 18, 13, 22, W);
            c.Rect(11, 18, 13, 21, eye);
            c.Rect(11, 21, 13, 21, Dk(eye, 0.5f));
            c.Rect(12, 19, 12, 20, K);
            c.Px(11, 21, W); c.Px(13, 18, new Color(1, 1, 1, 1));
            c.Rect(10, 22, 13, 22, K); c.Px(10, 21, K); c.Px(10, 20, K);
            c.Rect(10, 17, 11, 17, new Color(1f, 0.6f, 0.68f));
            c.Px(15, 16, new Color(0.75f, 0.3f, 0.35f));

            // --- чёлка ---
            c.Ell(16, 26.5f, 9f, 4.3f, hair);
            c.Tri(9, 26, 13, 26, 11, 22.5f, hair);
            c.Tri(13, 27, 16, 27, 14.5f, 22.8f, hair);
            c.Rect(8, 15, 9, 24, hair);
            if (!longHair) c.Rect(8, 18, 8, 24, hair);
            c.Line(11, 27, 14, 30, hairD, 1f);

            // --- дизайн по классу ---
            switch (kind)
            {
                case "Knight":
                    c.Ell(8.5f, 13, 2.6f, 2f, accent);
                    c.Rect(12, 9, 15, 12, accent);
                    if (female) { c.Rect(10, 25, 15, 25, accent); c.Tri(9, 25, 4, 29, 9, 28, W); }
                    else { c.Tri(9, 28, 13, 28, 10, 31.9f, hair); c.Tri(13, 29, 17, 29, 15, 31.9f, hair); c.Rect(9, 24, 15, 24, accent); }
                    break;
                case "Rogue":
                    c.Rect(11, 13, 15, 14, accent);
                    c.Ell(9, 12, 3.8f, 2.4f, dark);
                    if (female) { c.Rect(10, 14, 15, 16, dark); c.Px(16, 16, dark); c.Rect(9, 24, 15, 24, accent); }
                    else { c.Tri(8, 26, 3, 23, 8, 21, hair); c.Tri(9, 28, 6, 31, 12, 28, hair); }
                    break;
                case "Mage":
                    c.Rect(10, 2, 15, 12, main);
                    c.Rect(10, 2, 15, 2, accent);
                    c.Rect(13, 6, 15, 6, accent);
                    c.Ell(16, 27.5f, 11.5f, 2.1f, main);
                    c.Tri(11, 28, 21, 28, 18, 31.9f, main);
                    c.Rect(11, 27, 21, 27, accent);
                    c.Px(16, 29, Y);
                    break;
                case "Tank":
                    c.Rect(9, 6, 10, 13, main);
                    c.Ell(8, 13, 3.3f, 2.8f, accent);
                    c.Rect(10, 13, 15, 14, female ? Bone : accent);
                    c.Rect(9, 24, 15, 24, accent);
                    if (female) { c.Tri(9, 27, 6, 31.5f, 12, 28, Bone); }
                    else { c.Tri(9, 28, 12, 28, 9, 31.9f, hair); c.Tri(12, 29, 16, 29, 14, 31.9f, hair); c.Line(10, 19, 10, 21, R, 1f); }
                    break;
                case "Archer":
                    c.Line(11, 13, 15, 7, accent, 1f);
                    c.Rect(8, 8, 9, 10, accent);
                    if (female)
                    {
                        // без капюшона: лента в волосах и юбка
                        c.Rect(9, 25, 15, 25, accent);
                        c.Rect(10, 3, 15, 7, main);
                        c.Rect(10, 3, 15, 3, accent);
                    }
                    else
                    {
                        // капюшон с острым верхом
                        c.Rect(8, 25, 15, 27, main);
                        c.Tri(8, 27, 16, 27, 13, 31.5f, main);
                        c.Rect(11, 3, 15, 5, pantsC);
                    }
                    break;
                case "Pyro":
                    c.Ell(9, 13, 3f, 2f, accent);
                    if (female)
                    {
                        // платье и пылающая диадема
                        c.Rect(10, 2, 15, 12, main);
                        c.Rect(10, 2, 15, 2, accent);
                        c.Ell(13.5f, 9, 1.4f, 1.7f, Y);
                        c.Tri(10, 27, 13, 27, 11.5f, 31.5f, O); c.Tri(13, 27, 16, 27, 14.5f, 31.9f, Y);
                    }
                    else
                    {
                        // куртка нараспашку и огненные вихры
                        c.Rect(11, 13, 15, 14, O);
                        c.Rect(12, 8, 13, 12, Y);
                        c.Tri(9, 28, 13, 28, 10, 31.9f, hair); c.Tri(12, 29, 16, 29, 14.5f, 31.9f, O);
                    }
                    break;
                case "Samurai":
                    c.Line(11, 13, 15, 8, accent, 1f);
                    c.Rect(9, 24, 15, 24, R);
                    if (female)
                    {
                        // широкие рукава кимоно и высокий хвост
                        c.Rect(5, 7, 8, 12, accent);
                        c.Rect(10, 3, 15, 7, main);
                        c.Rect(15, 27, 16, 28, R);
                    }
                    else
                    {
                        // наплечники и пучок
                        c.Rect(7, 12, 10, 14, accent);
                        c.Rect(6, 9, 7, 13, accent);
                        c.Ell(16, 29.5f, 2.4f, 2f, hair);
                        c.Rect(15, 27, 16, 27, R);
                    }
                    break;
                case "Priest":
                    c.Rect(10, 2, 15, 12, main);
                    c.Rect(10, 2, 15, 2, accent);
                    c.Rect(13, 8, 14, 12, Y); c.Rect(12, 11, 15, 11, Y);
                    c.Rect(11, 30, 15, 30, Y); c.Px(10, 29, Y);
                    if (female) { c.Rect(7, 12, 9, 25, main); c.Rect(8, 26, 15, 26, main); }
                    else { c.Rect(9, 24, 15, 24, accent); }
                    break;
                case "Pirate":
                    c.Rect(10, 10, 15, 13, accent);
                    c.Rect(10, 8, 15, 8, Y);
                    if (female)
                    {
                        // бандана
                        c.Rect(8, 25, 15, 26, accent);
                        c.Px(9, 17, Y);
                        c.Rect(10, 3, 15, 7, main);
                    }
                    else
                    {
                        // треуголка и борода
                        c.Ell(16, 26.5f, 11.5f, 2.2f, dark);
                        c.Rect(11, 27, 15, 29, dark);
                        c.Px(15, 28, W);
                        c.Rect(12, 14, 15, 15, hair);
                    }
                    break;
                case "Ninja":
                    c.Rect(10, 14, 15, 17, dark);
                    c.Rect(9, 24, 15, 24, S);
                    if (female)
                    {
                        c.Rect(10, 3, 15, 7, main);
                        c.Rect(10, 3, 15, 3, accent);
                        c.Rect(15, 26, 16, 27, accent);
                    }
                    else
                    {
                        c.Tri(9, 28, 13, 28, 10, 31.9f, hair); c.Tri(12, 29, 16, 29, 14.5f, 31.9f, hair);
                        c.Rect(11, 3, 15, 5, pantsC);
                    }
                    break;
                case "School":
                    c.Rect(14, 9, 15, 13, W);            // рубашка
                    c.Rect(15, 9, 15, 12, accent);       // галстук
                    c.Rect(11, 6, 11, 13, Dk(main, 0.85f));
                    if (female)
                    {
                        c.Rect(11, 12, 15, 13, W);       // воротник
                        c.Rect(15, 11, 15, 12, accent);  // бант
                        c.Rect(10, 25, 15, 25, accent);  // ободок
                    }
                    else
                    {
                        c.Tri(9, 28, 13, 28, 10, 30.5f, hair);
                    }
                    break;
                default: // Engineer
                    c.Rect(6, 7, 8, 12, accent);
                    c.Rect(9, 25, 15, 26, dark);
                    c.Rect(10, 25, 12, 26, Cyan);
                    c.Rect(9, 25, 9, 26, K);
                    c.Rect(11, 8, 15, 8, Y);
                    if (!female) { c.Tri(9, 28, 13, 28, 10, 31.5f, hair); c.Tri(13, 29, 17, 29, 15, 31.5f, hair); }
                    break;
            }

            // --- пол: у парней шире плечи, у девушек бант ---
            if (!female) { c.Rect(9, 11, 10, 13, main); c.Rect(9, 13, 10, 13, Lt(main)); }
            else if (kind != "Priest" && kind != "Pirate") { c.Rect(9, 27, 10, 28, accent); c.Px(8, 28, accent); c.Px(8, 27, accent); }

            // --- женский силуэт: талия, пышная юбка, чётко видимая грудь ---
            if (female)
            {
                // юбка-трапеция расширяется книзу
                for (int y = 2; y <= 8; y++) c.Rect(10 - (8 - y) / 2, y, 15, y, skirtC);
                c.Rect(7, 2, 15, 2, accent);
                // талия: пояс выделяет узкую линию
                c.Rect(11, 8, 15, 8, accent);
                // грудь: светлые выпуклости, тёмная линия под ними и по центру
                Color bustC = Color.Lerp(main, Color.white, 0.25f);
                if (kind != "School")
                {
                c.Ell(12.4f, 9.4f, 3.7f, 1.7f, Dk(main, 0.5f));   // тень под грудью
                c.Ell(12.2f, 11.4f, 3.9f, 3f, bustC);
                c.Rect(8, 10, 8, 12, Dk(main, 0.5f));
                c.Px(15, 10, Dk(main, 0.5f)); c.Px(15, 11, Dk(main, 0.5f)); c.Px(15, 12, Dk(main, 0.5f));
                c.Px(10, 13, Dk(main, 0.6f)); c.Px(11, 13, Dk(main, 0.6f));
                c.Px(10, 12, W); c.Px(11, 12, Lt(bustC)); c.Px(10, 11, Lt(bustC));
                }
                else
                {
                    // школьная юбка в складку и белые гольфы
                    for (int x = 8; x <= 15; x += 2) c.Rect(x, 3, x, 7, Dk(skirtC, 0.78f));
                    c.Rect(12, 1, 14, 2, W);
                }
                // вырез: полоска кожи у шеи
                c.Rect(14, 13, 15, 13, skin); c.Px(15, 12, skin);
                // длинные пряди спереди по обе стороны от плеч
                c.Rect(9, 12, 9, 18, hair);
                c.Px(10, 14, hair); c.Px(10, 15, hair);
            }

            c.MirrorLeft();

            // --- асимметрия справа ---
            if (female && (kind == "Knight" || kind == "Rogue"))
            {
                c.Line(24, 25, 28, 17, hair, 3f);
                c.Line(28, 17, 27, 10, hair, 2.4f);
                c.Rect(24, 24, 25, 25, accent);
            }
            if (kind == "Archer" && !female) c.Line(22, 27, 27, 31, accent, 1.4f);
            if (kind == "Archer" && female) { c.Line(24, 22, 27, 9, hair, 2.6f); c.Rect(25, 8, 26, 9, accent); }
            if (kind == "Samurai") { c.Line(20, 5, 26, 15, S, 1.4f); c.Rect(19, 4, 20, 5, Brown); }
            if (kind == "Samurai" && female) { c.Line(20, 28, 27, 24, hair, 2.4f); c.Line(27, 24, 26, 14, hair, 2.2f); }
            if (kind == "Pirate" && !female) { c.Rect(18, 19, 21, 22, K); c.Line(17, 23, 24, 21, K, 1f); }
            if (kind == "Pirate" && female) { c.Line(23, 25, 27, 22, accent, 2f); c.Line(23, 25, 27, 27, accent, 2f); }
            if (kind == "Ninja" && !female) c.Line(22, 14, 27, 9, accent, 2f);
            if (kind == "Ninja" && female) { c.Line(23, 26, 28, 20, hair, 3f); c.Line(28, 20, 27, 12, hair, 2.4f); c.Rect(23, 25, 24, 26, accent); }
            if (kind == "Priest" && female) c.Line(22, 26, 24, 14, main, 2f);
            if (kind == "School" && !female) { c.Rect(22, 7, 26, 15, accent); c.Rect(22, 15, 26, 15, Dk(accent, 0.7f)); c.Line(22, 15, 17, 13, accent, 1f); }
            if (kind == "School" && female) { c.Rect(21, 4, 26, 9, Brown); c.Rect(21, 9, 26, 9, DBrown); c.Line(21, 9, 16, 13, Brown, 1f); }
            if (!female && kind == "Rogue") c.Line(20, 13, 25, 8, accent, 2f);
            if (kind == "Tank" && !female) c.Rect(22, 18, 22, 20, R);
            if (kind == "Mage" && !female) c.Line(22, 13, 26, 6, hair, 2f);
            // подросток: голова та же, а тело и ноги вытянуты (32x32 -> 32x40), ноги остаются на месте
            var t = new PixelCanvas(32, 40);
            for (int ty = 0; ty < 40; ty++)
            {
                int sy = ty >= 22 ? ty - 8 : (ty * 14) / 22;
                for (int x = 0; x < 32; x++) t.px[ty * 32 + x] = c.px[sy * 32 + x];
            }
            t.Outline(K);
            return t.ToSprite(0.5f, 0.4f);
        });
    }

    public static Sprite Robot(Color a)
    {
        return Cached(Key("robot", a), () =>
        {
            var c = E(); Color b = Dk(a), l = Lt(a);
            c.Tri(8, 5, 16, 5, 12, 1, O);
            c.Ell(12, 10, 6.5f, 5.5f, a);
            c.Ell(12, 10, 4f, 3f, l);
            c.Ell(12, 16, 5f, 4f, S);
            c.Rect(8, 15, 15, 17, K);
            c.Rect(9, 16, 10, 16, Cyan); c.Rect(13, 16, 14, 16, Cyan);
            c.Rect(12, 20, 12, 21, D); c.Px(12, 22, R);
            c.Rect(17, 9, 22, 11, DD); c.Rect(22, 9, 22, 11, S);
            c.Rect(2, 8, 5, 11, b);
            c.Outline(K);
            return c.ToSprite();
        });
    }

    public static Sprite Vortex(Color a)
    {
        return Cached(Key("vortex", a), () =>
        {
            var c = E(); Color b = Dk(a), l = Lt(a);
            c.Ring(12, 12, 9f, 11.2f, a);
            c.Ring(12, 12, 6f, 8.2f, b);
            c.Ring(12, 12, 3f, 4.8f, l);
            c.Ell(12, 12, 2f, 2f, W);
            c.Line(12, 12, 3, 20, a, 1.4f); c.Line(12, 12, 21, 4, a, 1.4f);
            c.Px(3, 4, l); c.Px(20, 20, l); c.Px(2, 12, a); c.Px(21, 12, a);
            c.Outline(K);
            return c.ToSprite();
        });
    }

    public static Sprite Reaper(Color a)
    {
        return Cached(Key("reaper", a), () =>
        {
            var c = E(); Color b = Dk(a);
            c.Rect(5, 1, 11, 3, a); c.Rect(6, 4, 11, 9, a); c.Rect(7, 10, 11, 13, a);
            c.Px(6, 1, K); c.Px(9, 1, K); c.Px(7, 2, K);
            c.Ell(12, 16, 6f, 6f, b);
            c.Ell(12, 15, 3.6f, 3.6f, K);
            c.Rect(9, 15, 10, 16, R);
            c.Rect(10, 12, 11, 12, Bone);
            c.Rect(3, 8, 5, 11, b);
            c.MirrorLeft();
            c.Line(20, 1, 20, 20, Brown, 1.5f);
            c.Tri(19f, 22.5f, 11f, 19.5f, 19f, 18.5f, S);
            c.Outline(K);
            return c.ToSprite();
        });
    }

    public static Sprite Beamer(Color a)
    {
        return Cached(Key("beamer", a), () =>
        {
            var c = E(); Color b = Dk(a);
            c.Line(9, 9, 4, 1, DD, 1.6f);
            c.Rect(5, 0, 8, 1, D);
            c.Rect(6, 9, 11, 17, D); c.Rect(6, 17, 11, 17, S);
            c.Ell(12, 13, 5f, 5f, K);
            c.Ell(12, 13, 3.6f, 3.6f, b);
            c.Ell(12, 13, 2.4f, 2.4f, a);
            c.Ell(12, 13, 1.1f, 1.1f, W);
            c.Rect(11, 18, 11, 21, DD);
            c.MirrorLeft();
            c.Px(11, 22, R); c.Px(12, 22, R);
            c.Outline(K);
            return c.ToSprite();
        });
    }

    // ================= БОССЫ (32x32) =================

    public static Sprite Dragon()
    {
        return Cached("dragon", () =>
        {
            var c = new PixelCanvas(32, 32);
            Color a = new Color(0.8f, 0.15f, 0.12f), b = Dk(a), l = Lt(a);
            c.Tri(15, 20, 1, 30, 2, 8, b);
            c.Tri(15, 16, 6, 4, 2, 9, b);
            c.Line(15, 20, 1, 30, a, 1.5f); c.Line(15, 16, 2, 9, a, 1.5f);
            c.Ell(16, 12, 9, 9, a);
            c.Ell(16, 10, 5.5f, 6.5f, new Color(1f, 0.8f, 0.4f));
            c.Ell(16, 23, 6, 5, a);
            c.Ell(16, 20, 3.5f, 2.6f, l);
            c.Rect(12, 23, 14, 25, Y); c.Px(13, 24, K);
            c.Rect(13, 20, 13, 21, K);
            c.Tri(10, 26, 12, 26, 9, 31, Bone);
            c.Rect(11, 1, 14, 4, b);
            c.MirrorLeft();
            c.Tri(20, 4, 28, 2, 30, 8, a);
            c.Outline(K);
            return c.ToSprite();
        });
    }

    public static Sprite Necromancer()
    {
        return Cached("necromancer", () =>
        {
            var c = new PixelCanvas(32, 32);
            Color a = new Color(0.4f, 0.12f, 0.6f), b = Dk(a), l = Lt(a);
            c.Rect(5, 1, 15, 5, a); c.Rect(6, 6, 15, 12, a); c.Rect(7, 13, 15, 17, a);
            c.Rect(5, 1, 15, 1, Green);
            c.Rect(12, 5, 15, 16, b);
            c.Ell(16, 21, 7.5f, 7.5f, b);
            c.Ell(16, 20, 5, 5, Bone);
            c.Rect(12, 20, 13, 22, K); c.Rect(12, 20, 13, 20, Green);
            c.Rect(15, 17, 15, 18, K); c.Px(13, 17, K);
            c.Rect(12, 25, 15, 27, Bone);
            c.Rect(3, 10, 6, 15, b);
            c.MirrorLeft();
            c.Line(28, 2, 28, 24, Brown, 2);
            c.Ell(28, 27, 3, 3, Bone); c.Rect(27, 27, 27, 28, K); c.Rect(29, 27, 29, 28, Green);
            c.Ring(28, 27, 3.5f, 4.5f, Green);
            c.Outline(K);
            return c.ToSprite();
        });
    }

    // Фонарь Старого Хранителя (портрет в диалогах)
    public static Sprite Lantern()
    {
        return Cached("lantern", () =>
        {
            var c = new PixelCanvas(24, 24);
            Color glow = new Color(1f, 0.85f, 0.35f), brass = new Color(0.75f, 0.55f, 0.25f);
            c.Ell(12, 11, 9f, 9f, new Color(1f, 0.75f, 0.3f, 0.25f));
            c.Ring(12, 21, 1.5f, 2.6f, brass);
            c.Rect(8, 17, 15, 18, brass);
            c.Rect(7, 6, 16, 16, new Color(0.35f, 0.25f, 0.15f));
            c.Rect(8, 7, 15, 15, glow);
            c.Ell(11.5f, 10.5f, 2.2f, 3.2f, W);
            c.Ell(11.5f, 9.5f, 1.2f, 1.6f, O);
            c.Rect(6, 4, 17, 5, brass);
            c.Outline(K);
            return c.ToSprite();
        });
    }

    // Павший рыцарь: рогатый шлем, плащ и огромный меч
    public static Sprite GraveKnight()
    {
        return Cached("graveknight", () =>
        {
            var c = new PixelCanvas(32, 32);
            Color a = new Color(0.38f, 0.42f, 0.5f), b = Dk(a), l = Lt(a), cape = new Color(0.45f, 0.1f, 0.14f), glow = new Color(0.45f, 1f, 0.65f);
            c.Rect(6, 3, 15, 19, cape);
            c.Rect(11, 1, 14, 8, b); c.Rect(10, 1, 14, 2, DD);
            c.Ell(16, 13, 7f, 6.5f, a);
            c.Ell(16, 14, 4f, 4f, l);
            c.Rect(14, 9, 15, 17, b);
            c.Ell(8.5f, 17, 3f, 2.6f, l);
            c.Ell(16, 23, 5.5f, 5f, a);
            c.Rect(11, 22, 15, 23, K); c.Rect(12, 22, 13, 22, glow);
            c.Rect(15, 24, 15, 27, b);
            c.Tri(11, 26, 13, 27, 6, 31, Bone);
            c.MirrorLeft();
            c.Line(27, 3, 27, 27, S, 2.2f); c.Line(27, 6, 27, 27, W, 0.8f);
            c.Rect(24, 6, 30, 7, Y); c.Rect(26, 2, 28, 5, DBrown); c.Px(27, 1, Y);
            c.Outline(K);
            return c.ToSprite();
        });
    }

    // Снежная королева: платье-колокол, белые волосы, корона из кристаллов и посох
    public static Sprite FrostQueen()
    {
        return Cached("frostqueen", () =>
        {
            var c = new PixelCanvas(32, 32);
            Color a = new Color(0.45f, 0.7f, 0.95f), b = Dk(a), l = Lt(a), hair = new Color(0.92f, 0.96f, 1f), skin = new Color(0.85f, 0.9f, 1f);
            c.Tri(16, 18, 4, 1, 16, 1, a);
            c.Tri(16, 14, 8, 2, 16, 2, l);
            c.Rect(12, 13, 15, 19, b);
            c.Rect(13, 15, 15, 16, W);
            c.Rect(9, 13, 11, 19, a);
            c.Rect(10, 17, 12, 27, hair);
            c.Ell(16, 23.5f, 4.5f, 4.5f, skin);
            c.Rect(12, 26, 15, 28, hair);
            c.Px(14, 23, new Color(0.2f, 0.6f, 1f)); c.Px(14, 24, new Color(0.2f, 0.6f, 1f));
            c.Px(15, 21, new Color(0.6f, 0.7f, 0.9f));
            c.Tri(12, 28, 13, 31, 14, 28, Cyan); c.Tri(14.5f, 28, 15.5f, 31.5f, 16.5f, 28, Cyan);
            c.MirrorLeft();
            c.Line(28, 1, 28, 24, S, 1.4f);
            c.Tri(25.5f, 24, 30.5f, 24, 28, 31, Cyan); c.Px(28, 26, W);
            c.Outline(K);
            return c.ToSprite();
        });
    }

    // Кракен: купол-голова, жёлтые глаза и щупальца
    public static Sprite Kraken()
    {
        return Cached("kraken", () =>
        {
            var c = new PixelCanvas(32, 32);
            Color a = new Color(0.55f, 0.2f, 0.45f), b = Dk(a), l = Lt(a), sucker = new Color(1f, 0.75f, 0.7f);
            c.Line(9, 13, 2, 3, b, 2.6f); c.Line(2, 3, 5, 1, b, 1.6f);
            c.Line(12, 12, 8, 1, a, 2.6f);
            c.Line(15, 12, 14, 0, a, 2.2f);
            c.Px(4, 5, sucker); c.Px(6, 8, sucker); c.Px(9, 4, sucker); c.Px(10, 7, sucker); c.Px(14, 3, sucker); c.Px(14, 6, sucker);
            c.Ell(16, 20, 10.5f, 9.5f, a);
            c.Ell(16, 24, 7f, 5f, l);
            c.Ell(11.5f, 17.5f, 3f, 3f, Y); c.Rect(11, 16, 12, 19, K);
            c.Px(9, 25, b); c.Px(13, 28, b); c.Px(8, 21, b);
            c.Rect(14, 13, 15, 13, K);
            c.MirrorLeft();
            c.Outline(K);
            return c.ToSprite();
        });
    }

    // Повелитель демонов: крылья, рога, горящие глаза
    public static Sprite DemonLord()
    {
        return Cached("demonlord", () =>
        {
            var c = new PixelCanvas(32, 32);
            Color a = new Color(0.7f, 0.12f, 0.15f), b = Dk(a, 0.5f), l = Lt(a);
            c.Tri(13, 20, 0, 28, 1, 8, b);
            c.Line(13, 20, 0, 28, a, 1.2f); c.Line(13, 18, 1, 8, a, 1f);
            c.Rect(11, 1, 14, 7, b); c.Rect(10, 1, 14, 1, K);
            c.Ell(16, 13, 7f, 7.5f, a);
            c.Ell(16, 14, 4f, 4.5f, l);
            c.Rect(15, 9, 15, 18, b);
            c.Ell(16, 24, 5f, 4.5f, a);
            c.Rect(12, 24, 14, 25, K); c.Rect(13, 24, 14, 24, Y);
            c.Rect(13, 21, 15, 21, K); c.Px(14, 20, Bone);
            c.Tri(12, 26, 14, 27, 7, 31.5f, Bone); c.Tri(9, 30, 7, 31.5f, 9, 31.5f, O);
            c.MirrorLeft();
            c.Line(27, 2, 27, 22, DD, 1.4f);
            c.Rect(24, 22, 30, 23, D); c.Rect(24, 23, 24, 27, S); c.Rect(27, 23, 27, 29, S); c.Rect(30, 23, 30, 27, S);
            c.Outline(K);
            return c.ToSprite();
        });
    }

    // ================= ОРУЖИЕ (28x12, хват в x=8) =================

    public const int WeaponGripX = 8;
    const int WW = 28, WH = 12;

    public static Sprite Weapon(string name)
    {
        return Cached("w_" + name, () =>
        {
            var c = new PixelCanvas(WW, WH);
            DrawWeapon(c, name);
            c.Outline(K);
            return c.ToSprite(WeaponGripX / (float)WW, 0.5f, 20);
        });
    }

    static void Pistol(PixelCanvas c, Color body, int len, int oy = 0)
    {
        c.Rect(6, 6 + oy, 6 + len, 9 + oy, body);
        c.Rect(7, 9 + oy, 5 + len, 9 + oy, S);
        c.Rect(6 + len, 7 + oy, 8 + len, 8 + oy, S);
        c.Rect(6, 2 + oy, 9, 5 + oy, Brown);
        c.Rect(10, 5 + oy, 11, 5 + oy, DD);
    }

    static void Rifle(PixelCanvas c, Color body, Color wood, int len, bool scope, bool mag, bool drum = false)
    {
        c.Rect(0, 4, 7, 8, wood);
        c.Rect(7, 5, 7 + len, 8, body);
        c.Rect(7 + len, 6, 9 + len, 7, S);
        c.Rect(10, 8, 6 + len, 8, Lt(body));
        c.Rect(7, 1, 9, 5, DBrown);
        if (mag && !drum) c.Rect(12, 0, 14, 4, DD);
        if (drum) c.Ell(13, 3, 3.5f, 3.5f, DD);
        if (scope) { c.Rect(12, 9, 18, 10, K); c.Px(19, 9, Cyan); }
    }

    static void DrawWeapon(PixelCanvas c, string n)
    {
        switch (n)
        {
            case "Pistol": Pistol(c, D, 13); break;
            case "Dual": Pistol(c, D, 12); c.Rect(7, 10, 19, 11, S); c.Rect(19, 10, 21, 11, D); break;
            case "Revolver":
                Pistol(c, D, 10); c.Ell(13, 7.5f, 3.2f, 3.2f, S); c.Rect(16, 7, 24, 8, D); c.Px(13, 7, K); break;
            case "DesertEagle":
                c.Rect(6, 6, 22, 10, S); c.Rect(6, 6, 22, 6, D); c.Rect(22, 7, 25, 9, S);
                c.Rect(6, 1, 10, 5, DBrown); c.Rect(9, 11, 10, 11, K); c.Rect(19, 11, 20, 11, K); break;
            case "Shotgun":
                c.Rect(0, 3, 7, 7, Brown); c.Rect(7, 6, 26, 8, D); c.Rect(12, 4, 19, 6, Brown);
                c.Rect(7, 1, 9, 5, DBrown); c.Rect(26, 6, 27, 8, S); break;
            case "SuperShotgun":
                c.Rect(0, 3, 7, 7, Brown); c.Rect(7, 8, 26, 9, D); c.Rect(7, 6, 26, 7, DD);
                c.Rect(7, 1, 9, 5, DBrown); c.Rect(26, 6, 27, 9, S); c.Rect(14, 4, 18, 5, Y); break;
            case "TacticalSG":
                c.Rect(0, 4, 7, 7, DD); c.Rect(7, 5, 24, 8, DD); c.Rect(7, 9, 24, 9, S);
                c.Rect(11, 2, 16, 4, D); c.Rect(7, 1, 9, 5, DD); c.Rect(24, 6, 27, 7, S); break;
            case "Uzi": c.Rect(6, 5, 20, 9, DD); c.Rect(20, 6, 24, 7, S); c.Rect(7, 0, 9, 5, D); c.Rect(12, 1, 14, 4, D); c.Rect(6, 9, 20, 9, D); break;
            case "Mac10": c.Rect(6, 5, 17, 9, D); c.Rect(17, 6, 22, 7, S); c.Rect(7, 0, 9, 5, DD); c.Rect(12, 2, 13, 4, DD); c.Rect(6, 10, 9, 10, S); break;
            case "Thompson":
                c.Rect(0, 4, 7, 7, Brown); c.Rect(7, 5, 22, 8, DD); c.Rect(22, 6, 26, 7, S);
                c.Ell(13, 3, 3.5f, 3.5f, D); c.Rect(7, 1, 9, 5, Brown); c.Rect(16, 3, 21, 5, Brown); break;
            case "AK": Rifle(c, DD, Brown, 15, false, true); c.Rect(16, 0, 18, 3, DD); c.Rect(14, 3, 16, 4, DD); break;
            case "M4": Rifle(c, DD, DD, 15, true, true); break;
            case "LMG": Rifle(c, D, DD, 15, false, true, true); c.Line(22, 5, 25, 1, D, 1); c.Line(22, 5, 20, 1, D, 1); break;
            case "Famas": Rifle(c, D, Dk(Green, 0.6f), 12, false, true); c.Rect(2, 8, 6, 9, S); break;
            case "Sniper": Rifle(c, DD, DBrown, 17, true, false); c.Rect(12, 9, 20, 11, DD); c.Px(21, 10, Cyan); c.Line(24, 5, 26, 1, D, 1); break;
            case "AWP": Rifle(c, new Color(0.22f, 0.4f, 0.25f), new Color(0.22f, 0.4f, 0.25f), 17, true, false); c.Rect(12, 9, 20, 11, DD); c.Px(21, 10, R); break;
            case "Crossbow":
                c.Rect(5, 6, 22, 7, Brown); c.Rect(7, 3, 9, 6, DBrown);
                c.Line(20, 6, 15, 1, D, 2); c.Line(20, 7, 15, 11, D, 2); c.Line(15, 1, 15, 11, W, 1);
                c.Line(9, 7, 25, 7, S, 1); c.Tri(25, 5, 25, 9, 27, 7, S); break;
            case "LaserRifle":
                c.Rect(0, 5, 7, 8, DD); c.Rect(7, 5, 22, 8, W); c.Rect(7, 6, 22, 6, Cyan);
                c.Rect(22, 6, 26, 7, Cyan); c.Rect(7, 1, 9, 5, DD); c.Rect(12, 9, 17, 10, Cyan); break;
            case "Laser": c.Rect(6, 5, 18, 8, W); c.Rect(6, 6, 18, 6, Cyan); c.Rect(18, 6, 24, 7, Cyan); c.Rect(6, 1, 9, 5, DD); c.Px(10, 9, R); break;
            case "Plasma":
                c.Rect(6, 5, 16, 8, DD); c.Ell(20, 6.5f, 5, 5, new Color(0.5f, 0.2f, 1f)); c.Ell(20, 6.5f, 2.5f, 2.5f, W);
                c.Rect(6, 1, 9, 5, DD); break;
            case "Shock":
                c.Rect(6, 5, 14, 8, DD); c.Rect(14, 6, 24, 7, D);
                for (int x = 15; x < 24; x += 3) c.Rect(x, 4, x + 1, 9, Y);
                c.Rect(6, 1, 9, 5, DD); break;
            case "Thunder":
                c.Rect(6, 5, 12, 8, DD); c.Line(12, 6, 16, 10, Y, 1.5f); c.Line(16, 10, 19, 3, Y, 1.5f); c.Line(19, 3, 25, 7, Y, 1.5f);
                c.Rect(6, 1, 9, 5, DD); break;
            case "IceGun":
                c.Rect(6, 5, 15, 8, S); c.Tri(15, 4, 15, 10, 27, 7, Cyan); c.Tri(15, 6, 15, 8, 23, 7, W);
                c.Rect(6, 1, 9, 5, D); break;
            case "PoisonGun":
                c.Rect(6, 5, 20, 8, D); c.Ell(13, 10, 3.5f, 2.5f, Green); c.Rect(20, 6, 25, 7, Green);
                c.Rect(6, 1, 9, 5, DBrown); c.Px(13, 10, W); break;
            case "Rocket":
                c.Rect(0, 4, 6, 9, DD); c.Rect(6, 4, 24, 9, new Color(0.35f, 0.45f, 0.3f)); c.Rect(6, 9, 24, 9, S);
                c.Tri(24, 3, 24, 10, 27, 6.5f, R); c.Rect(7, 0, 9, 4, DD); c.Rect(14, 4, 15, 9, Y); break;
            case "Flamethrower":
                c.Rect(6, 5, 14, 9, D); c.Ell(9, 4, 4, 3, R); c.Rect(14, 6, 22, 7, DD); c.Rect(22, 5, 24, 8, D);
                c.Tri(24, 5, 24, 8, 27, 6.5f, O); c.Rect(6, 1, 8, 4, DBrown); break;
            case "HolyGrenade":
                c.Ell(13, 6, 6, 6, Y); c.Rect(12, 2, 13, 10, W); c.Rect(9, 6, 16, 7, W); c.Rect(12, 11, 14, 11, DD);
                c.Ell(11, 8, 1.5f, 1.5f, new Color(1f, 1f, 0.8f)); break;
            case "GrenadeLauncher":
                c.Rect(0, 4, 6, 7, Brown); c.Rect(6, 4, 20, 9, DD); c.Ell(13, 6.5f, 4, 4, D); c.Rect(20, 3, 26, 10, D);
                c.Rect(26, 4, 27, 9, K); c.Rect(6, 0, 9, 4, DBrown); break;
            case "Minigun":
                c.Rect(6, 4, 11, 9, DD); c.Rect(11, 3, 26, 4, D); c.Rect(11, 6, 26, 7, S); c.Rect(11, 9, 26, 10, D);
                c.Rect(24, 3, 27, 10, DD); c.Rect(6, 0, 9, 4, DBrown); c.Rect(7, 9, 9, 11, R); break;
            case "Boomerang":
                c.Line(6, 9, 15, 2, Brown, 3); c.Line(15, 2, 24, 9, Brown, 3);
                c.Line(6, 9, 15, 2, O, 1); c.Line(15, 2, 24, 9, O, 1); break;
            case "Star Wand":
                c.Line(2, 3, 18, 7, Brown, 1.5f); c.Ell(21, 7.5f, 4, 4, Y);
                c.Tri(21, 2, 19, 7, 23, 7, Y); c.Tri(15, 8, 27, 8, 21, 11, Y); c.Ell(21, 7.5f, 1.5f, 1.5f, W); break;
            case "FairyGun":
                c.Rect(6, 5, 18, 8, new Color(1f, 0.6f, 0.85f)); c.Ell(21, 6.5f, 3.5f, 3.5f, W);
                c.Tri(10, 9, 16, 9, 12, 12, Cyan); c.Tri(10, 4, 16, 4, 12, 0, Cyan); c.Rect(6, 1, 9, 5, DBrown); break;
            case "Sword":
                c.Rect(4, 5, 7, 7, DBrown); c.Rect(8, 2, 9, 10, Y); c.Rect(10, 5, 25, 8, S); c.Rect(10, 6, 25, 6, W);
                c.Tri(25, 5, 25, 8, 27, 7, S); break;
            case "Katana":
                c.Rect(3, 5, 8, 6, DD); c.Rect(9, 3, 9, 8, Y); c.Line(10, 6, 26, 8, S, 2); c.Line(10, 6, 26, 8, W, 1); break;
            case "Mace":
                c.Rect(2, 5, 17, 6, Brown); c.Ell(21, 6, 4.5f, 4.5f, D); c.Ell(21, 6, 2.5f, 2.5f, S);
                c.Tri(20, 10, 22, 10, 21, 12, S); c.Tri(20, 2, 22, 2, 21, 0, S); c.Tri(25, 5, 25, 7, 27, 6, S); break;
            case "Axe":
                c.Rect(2, 5, 20, 6, Brown); c.Tri(16, 6, 22, 6, 17, 12, S); c.Tri(16, 5, 22, 5, 17, 0, S);
                c.Rect(16, 3, 22, 9, D); c.Rect(21, 4, 24, 8, S); break;
            case "Scythe":
                c.Rect(0, 5, 20, 6, Brown); c.Line(19, 6, 22, 10, D, 2); c.Line(22, 10, 27, 9, S, 2); c.Line(27, 9, 27, 4, S, 1.5f); c.Line(21, 10, 26, 8, W, 1); break;
            case "RustyBlade":
                c.Rect(3, 5, 7, 7, DBrown); c.Rect(8, 2, 9, 10, D); c.Rect(10, 5, 24, 8, new Color(0.62f, 0.4f, 0.28f));
                c.Rect(10, 8, 24, 8, new Color(0.8f, 0.6f, 0.45f)); c.Tri(24, 5, 24, 8.5f, 27, 7, new Color(0.62f, 0.4f, 0.28f));
                c.Px(14, 6, DBrown); c.Px(18, 7, DBrown); c.Px(21, 5, DBrown); break;
            case "GoldenGun": Pistol(c, new Color(1f, 0.8f, 0.25f), 13); c.Rect(8, 9, 18, 9, W); break;
            case "Vector":
                c.Rect(6, 5, 19, 9, DD); c.Rect(19, 6, 24, 7, S); c.Rect(7, 0, 9, 5, D); c.Rect(12, 0, 13, 5, D); c.Rect(6, 10, 19, 10, R); break;
            case "SCAR": Rifle(c, new Color(0.7f, 0.6f, 0.4f), new Color(0.5f, 0.42f, 0.28f), 15, true, true); break;
            case "Blunderbuss":
                c.Rect(0, 3, 7, 7, Brown); c.Rect(7, 5, 17, 8, DBrown); c.Rect(7, 1, 9, 5, DBrown); c.Rect(8, 6, 17, 6, Y);
                c.Tri(17, 4.5f, 17, 9.5f, 27, 11.5f, S); c.Tri(17, 4.5f, 27, 0.5f, 27, 11.5f, D); break;
            case "Railgun":
                c.Rect(0, 4, 7, 7, DD); c.Rect(7, 5, 26, 8, D); c.Rect(9, 9, 26, 9, Cyan); c.Rect(9, 4, 26, 4, Cyan);
                c.Rect(13, 2, 14, 10, S); c.Rect(18, 2, 19, 10, S); c.Rect(7, 1, 9, 5, DD); break;
            case "ArcRifle":
                c.Rect(6, 5, 16, 8, DD); c.Rect(7, 1, 9, 5, DD); c.Rect(16, 3, 17, 10, S);
                c.Line(17, 6, 20, 10, Cyan, 1.5f); c.Line(20, 10, 22, 3, Cyan, 1.5f); c.Line(22, 3, 26, 8, Cyan, 1.5f); break;
            case "VoidBeam":
                c.Rect(6, 5, 14, 8, DD); c.Rect(6, 1, 9, 5, DD); c.Ell(19, 6.5f, 5.5f, 5.5f, new Color(0.25f, 0.08f, 0.4f));
                c.Ring(19, 6.5f, 3.5f, 5.5f, new Color(0.7f, 0.3f, 1f)); c.Ell(19, 6.5f, 1.5f, 1.5f, W); break;
            case "Spear":
                c.Rect(0, 5, 22, 6, Brown); c.Tri(21, 2.5f, 21, 9.5f, 27.5f, 6, S); c.Rect(20, 4, 20, 7, Y); break;
            case "Dagger":
                c.Rect(4, 5, 7, 6, DBrown); c.Rect(8, 3, 9, 8, Y); c.Rect(10, 5, 20, 6, S); c.Tri(20, 4.5f, 20, 7.5f, 25, 6, W); break;
            case "Hammer":
                c.Rect(2, 5, 17, 6, Brown); c.Rect(15, 1, 26, 10, D); c.Rect(15, 9, 26, 10, S); c.Rect(15, 1, 26, 2, DD); c.Rect(17, 4, 24, 7, DD); break;
            case "Chakram":
                c.Ring(14, 6, 3.5f, 5.8f, S); c.Ring(14, 6, 2f, 3.5f, D);
                for (int i = 0; i < 8; i++) { float a = i * 45f * Mathf.Deg2Rad; c.Px(14 + Mathf.RoundToInt(Mathf.Cos(a) * 6.5f), 6 + Mathf.RoundToInt(Mathf.Sin(a) * 6.5f), W); } break;
            case "ShurikenFan":
                c.Tri(14, 11.5f, 8, 3, 20, 3, S); c.Tri(14, 0.5f, 8, 9, 20, 9, D); c.Ell(14, 6, 1.8f, 1.8f, DD);
                c.Tri(3, 6, 8, 9, 8, 3, S); c.Tri(25, 6, 20, 9, 20, 3, S); break;
            case "Magnum":
                Pistol(c, S, 14); c.Ell(12, 7.5f, 3.4f, 3.4f, D); c.Px(12, 7, K); c.Rect(18, 9, 21, 10, DD); c.Rect(6, 2, 9, 5, DBrown); break;
            case "Flintlock":
                c.Rect(3, 3, 9, 6, Brown); c.Rect(6, 6, 24, 8, DBrown); c.Rect(9, 7, 24, 7, Y);
                c.Rect(10, 8, 12, 10, DD); c.Px(12, 10, D); c.Rect(24, 5, 26, 9, Y); break;
            case "P90":
                c.Rect(2, 4, 22, 9, new Color(0.25f, 0.3f, 0.25f)); c.Rect(6, 9, 20, 10, Green); c.Rect(22, 6, 25, 7, S);
                c.Rect(6, 1, 9, 4, DD); c.Rect(2, 4, 4, 8, DD); break;
            case "Skorpion":
                c.Rect(6, 5, 17, 8, DD); c.Rect(17, 6, 22, 7, S); c.Rect(6, 1, 8, 5, Brown); c.Rect(11, 0, 13, 5, D);
                c.Line(3, 8, 6, 8, D, 1); c.Line(3, 8, 3, 5, D, 1); break;
            case "AutoShotgun":
                c.Rect(0, 4, 7, 7, DD); c.Rect(7, 5, 25, 8, D); c.Rect(7, 9, 23, 9, S); c.Ell(14, 3, 3.5f, 3, DD);
                c.Rect(7, 1, 9, 5, DD); c.Rect(25, 6, 27, 7, S); break;
            case "DragonBreath":
                c.Rect(0, 3, 7, 7, new Color(0.5f, 0.12f, 0.1f)); c.Rect(7, 6, 23, 8, DD); c.Rect(7, 5, 23, 5, R);
                c.Rect(7, 1, 9, 5, DBrown); c.Tri(23, 4, 23, 10, 27, 7, O); c.Px(14, 7, Y); c.Px(18, 7, Y); break;
            case "BurstRifle":
                Rifle(c, new Color(0.3f, 0.36f, 0.45f), DD, 15, true, true); c.Rect(10, 8, 20, 8, Cyan); break;
            case "Longbow":
                c.Line(12, 0, 16, 6, Brown, 2); c.Line(16, 6, 12, 11, Brown, 2); c.Line(12, 0, 12, 11, W, 1);
                c.Line(6, 6, 25, 6, Lt(Brown), 1); c.Tri(25, 4.5f, 25, 7.5f, 27.5f, 6, S); c.Rect(4, 5, 6, 7, Green); break;
            case "Barrett":
                Rifle(c, new Color(0.3f, 0.3f, 0.26f), new Color(0.3f, 0.3f, 0.26f), 18, true, true);
                c.Rect(24, 4, 27, 9, DD); c.Line(18, 4, 21, 0, D, 1); c.Line(18, 4, 15, 0, D, 1); break;
            case "Tesla":
                c.Rect(6, 5, 14, 8, D); c.Rect(6, 1, 9, 5, DD); c.Rect(14, 6, 19, 7, DD);
                c.Ell(22, 6.5f, 4, 4, Cyan); c.Ring(22, 6.5f, 2.5f, 4, new Color(0.2f, 0.5f, 1f)); c.Ell(22, 6.5f, 1.2f, 1.2f, W);
                c.Rect(10, 9, 12, 10, Cyan); break;
            case "CryoCannon":
                c.Rect(0, 4, 6, 8, S); c.Rect(6, 4, 21, 9, new Color(0.35f, 0.55f, 0.75f)); c.Rect(6, 9, 21, 9, Cyan);
                c.Tri(21, 3, 21, 10, 27, 6.5f, Cyan); c.Tri(21, 5, 21, 8, 25, 6.5f, W); c.Rect(7, 0, 9, 4, D); c.Rect(12, 5, 15, 8, W); break;
            case "GatlingLaser":
                c.Rect(6, 4, 11, 9, W); c.Rect(11, 3, 25, 4, R); c.Rect(11, 6, 25, 7, S); c.Rect(11, 9, 25, 10, R);
                c.Rect(23, 3, 26, 10, DD); c.Rect(6, 0, 9, 4, DD); c.Px(26, 6, R); break;
            case "BlackHole":
                c.Rect(0, 4, 7, 8, DD); c.Rect(7, 4, 15, 9, new Color(0.2f, 0.1f, 0.3f)); c.Rect(7, 0, 9, 4, DD);
                c.Ell(20, 6.5f, 5.5f, 5.5f, K); c.Ring(20, 6.5f, 3.6f, 5.5f, new Color(0.55f, 0.25f, 0.95f)); c.Ell(20, 6.5f, 1.2f, 1.2f, new Color(0.9f, 0.7f, 1f)); break;
            case "ClusterLauncher":
                c.Rect(0, 4, 6, 7, DBrown); c.Rect(6, 3, 24, 10, new Color(0.4f, 0.42f, 0.3f));
                c.Ell(11, 6.5f, 1.6f, 1.6f, K); c.Ell(16, 6.5f, 1.6f, 1.6f, K); c.Ell(21, 6.5f, 1.6f, 1.6f, K);
                c.Rect(24, 3, 26, 10, DD); c.Rect(6, 0, 9, 3, DBrown); break;
            case "MeteorStaff":
                c.Line(1, 3, 19, 7, DBrown, 1.8f); c.Ell(22, 7, 4.2f, 4.2f, O); c.Ell(22, 7, 2.6f, 2.6f, Y); c.Ell(22, 7, 1.2f, 1.2f, W);
                c.Tri(18, 10, 20, 12, 21, 10, R); c.Tri(24, 10, 26, 12, 25, 9, R); break;
            case "BubbleGun":
                c.Rect(6, 5, 17, 8, new Color(0.3f, 0.7f, 1f)); c.Rect(6, 1, 9, 5, Y); c.Rect(17, 6, 20, 7, Y);
                c.Ring(23, 6.5f, 2.2f, 3.4f, Cyan); c.Px(22, 7, W); c.Ell(12, 10, 2.2f, 1.6f, new Color(1f, 0.6f, 0.85f)); break;
            case "Kunai":
                c.Rect(4, 5, 10, 6, DD); c.Ring(3, 5.5f, 1.2f, 2.2f, S); c.Rect(10, 4, 11, 7, D);
                c.Tri(11, 3, 11, 8, 24, 5.5f, S); c.Line(12, 5.5f, 22, 5.5f, W, 1); c.Rect(6, 5, 9, 6, R); break;
            case "Halberd":
                c.Rect(0, 5, 22, 6, Brown); c.Tri(20, 2, 20, 9, 27.5f, 5.5f, S); c.Rect(16, 6, 20, 11, S); c.Tri(16, 11, 16, 6, 13, 11, D);
                c.Rect(19, 4, 19, 7, Y); break;
            case "Claymore":
                c.Rect(2, 5, 6, 7, DBrown); c.Ell(1.5f, 6, 1.4f, 1.4f, Y); c.Rect(7, 1, 8, 11, Y); c.Rect(9, 4, 25, 8, S);
                c.Rect(9, 6, 25, 6, W); c.Tri(25, 4, 25, 8, 27.5f, 6, S); c.Px(8, 6, R); break;
            case "Nunchaku":
                c.Rect(3, 4, 11, 7, DBrown); c.Rect(3, 4, 4, 7, Y); c.Line(11, 5.5f, 15, 8, D, 1); c.Line(15, 8, 17, 6, D, 1);
                c.Line(17, 6, 25, 2, DBrown, 3); c.Px(24, 2, Y); break;
            default: Pistol(c, D, 13); break;
        }
    }

    // ================= ПУЛИ (16x16, летят вправо) =================

    public static Sprite BulletSprite(BulletStyle style, Color col)
    {
        return Cached(Key("b_" + style, col), () =>
        {
            var c = new PixelCanvas(16, 16);
            Color hi = Color.Lerp(col, Color.white, 0.6f);
            switch (style)
            {
                case BulletStyle.Slug: c.Rect(3, 6, 13, 9, col); c.Rect(4, 7, 12, 8, hi); c.Px(14, 7, col); c.Px(14, 8, col); break;
                case BulletStyle.Streak: c.Rect(0, 7, 15, 8, col); c.Rect(6, 7, 15, 8, hi); c.Rect(2, 6, 9, 9, new Color(col.r, col.g, col.b, 0.5f)); break;
                case BulletStyle.Laser: c.Rect(0, 6, 15, 9, new Color(col.r, col.g, col.b, 0.55f)); c.Rect(0, 7, 15, 8, hi); break;
                case BulletStyle.Orb:
                    c.Ell(8, 8, 8, 8, new Color(col.r, col.g, col.b, 0.35f)); c.Ell(8, 8, 5.5f, 5.5f, col); c.Ell(8, 8, 3, 3, hi); break;
                case BulletStyle.Rocket:
                    c.Rect(2, 6, 11, 9, S); c.Tri(11, 5, 11, 10, 15, 7.5f, R); c.Tri(2, 6, 2, 9, 0, 7.5f, O); c.Tri(3, 6, 5, 6, 3, 3, D); c.Tri(3, 9, 5, 9, 3, 12, D); break;
                case BulletStyle.Flame:
                    c.Ell(8, 8, 7, 6, new Color(1f, 0.35f, 0.05f, 0.8f)); c.Ell(9, 8, 5, 4, new Color(1f, 0.7f, 0.1f, 0.9f)); c.Ell(10, 8, 2.5f, 2, new Color(1f, 1f, 0.6f)); break;
                case BulletStyle.Slash:
                    for (int y = 0; y < 16; y++) for (int x = 0; x < 16; x++)
                        {
                            float dx = x + 0.5f - 1f, dy = y + 0.5f - 8f;
                            float d = Mathf.Sqrt(dx * dx + dy * dy);
                            if (d >= 8.5f && d <= 14.5f && dx > 0)
                            {
                                float edge = Mathf.InverseLerp(8.5f, 14.5f, d);
                                c.px[y * 16 + x] = Color.Lerp(col, hi, 1f - Mathf.Abs(edge - 0.6f) * 2f);
                                c.px[y * 16 + x].a = Mathf.Clamp01(1.3f - Mathf.Abs(dy) / 9f);
                            }
                        }
                    break;
                case BulletStyle.Boomerang:
                    c.Line(3, 13, 8, 3, col, 3); c.Line(8, 3, 13, 13, col, 3); c.Line(3, 13, 8, 3, hi, 1); c.Line(8, 3, 13, 13, hi, 1); break;
                case BulletStyle.Star:
                    c.Tri(8, 15.5f, 1, 4, 15, 4, col); c.Tri(8, 0.5f, 1, 11.5f, 15, 11.5f, col); c.Ell(8, 8, 2.2f, 2.2f, hi); break;
                case BulletStyle.Bolt:
                    c.Rect(1, 7, 12, 8, Brown); c.Tri(12, 5, 12, 10, 15, 7.5f, S); c.Tri(0, 5, 2, 7, 0, 7, col); c.Tri(0, 10, 2, 8, 0, 8, col); break;
                case BulletStyle.Shard:
                    c.Tri(2, 5, 2, 10, 15, 7.5f, col); c.Tri(4, 6.5f, 4, 8.5f, 12, 7.5f, hi); break;
                case BulletStyle.Grenade:
                    c.Ell(8, 8, 6, 6, col); c.Ell(6, 10, 2, 2, hi); c.Rect(7, 13, 9, 15, DD); break;
                case BulletStyle.Drop:
                    c.Ell(8, 8, 6.5f, 6.5f, col); c.Ell(6.5f, 9.5f, 2, 2, hi); break;
                default:
                    c.Ell(8, 8, 7.5f, 7.5f, col); c.Ell(6, 10, 3, 3, hi); break;
            }
            return c.ToSprite();
        });
    }

    // ================= ОКРУЖЕНИЕ =================

    public static Sprite DoorBars(Color glow)
    {
        return Cached(Key("door", glow), () =>
        {
            var c = new PixelCanvas(16, 16);
            c.Rect(0, 0, 15, 15, new Color(0.14f, 0.1f, 0.12f));
            for (int x = 1; x < 16; x += 4) { c.Rect(x, 0, x + 1, 15, D); c.Rect(x, 0, x, 15, S); }
            c.Rect(0, 3, 15, 4, DD); c.Rect(0, 11, 15, 12, DD);
            c.Rect(0, 0, 15, 0, glow); c.Rect(0, 15, 15, 15, glow);
            return c.ToSprite();
        });
    }

    public static Sprite Portal()
    {
        return Cached("portal", () =>
        {
            var c = new PixelCanvas(32, 32);
            c.Ell(16, 16, 15, 15, new Color(0.3f, 0.1f, 0.6f, 0.5f));
            c.Ring(16, 16, 10, 13, new Color(0.6f, 0.35f, 1f));
            c.Ring(16, 16, 6, 8.5f, new Color(0.4f, 0.8f, 1f));
            c.Ell(16, 16, 4, 4, W);
            for (int i = 0; i < 6; i++)
            {
                float ang = i * 60f * Mathf.Deg2Rad;
                c.Px(16 + Mathf.RoundToInt(Mathf.Cos(ang) * 14), 16 + Mathf.RoundToInt(Mathf.Sin(ang) * 14), Cyan);
            }
            return c.ToSprite();
        });
    }

    // ================= Таблица врагов =================

    // Возвращает спрайт и тинт (Color.white = без тонировки)
    public static Sprite Enemy(string type, out Color tint)
    {
        tint = Color.white;
        switch (type)
        {
            case "Slime": return Slime(new Color(0.9f, 0.25f, 0.25f));
            case "MiniSlime": return Slime(new Color(0.3f, 0.85f, 0.4f));
            case "BigSlime": return Slime(new Color(0.3f, 0.85f, 0.4f), true);
            case "Speedster": return Slime(new Color(0.25f, 0.85f, 0.95f));
            case "Goblin": return Goblin(new Color(0.35f, 0.75f, 0.25f));
            case "Skeleton": return SpriteGenerator.CreateSkeleton(32);
            case "Zombie": return Zombie(new Color(0.45f, 0.62f, 0.4f));
            case "Wolf": return Wolf(new Color(0.55f, 0.47f, 0.4f));
            case "Werewolf": return Werewolf(new Color(0.42f, 0.35f, 0.55f));
            case "Bat": return Bat(new Color(0.4f, 0.28f, 0.5f));
            case "Spider": return Spider(new Color(0.28f, 0.24f, 0.34f));
            case "Snake": return Snake(new Color(0.45f, 0.75f, 0.2f));
            case "Imp": return Imp(new Color(0.95f, 0.35f, 0.15f));
            case "Orc": return Orc(new Color(0.4f, 0.6f, 0.3f));
            case "Berserker": return Orc(new Color(0.75f, 0.3f, 0.25f));
            case "Troll": return Troll(new Color(0.5f, 0.66f, 0.36f));
            case "Abomination": return Troll(new Color(0.6f, 0.5f, 0.65f));
            case "Golem": return Golem(new Color(0.55f, 0.5f, 0.45f), false);
            case "CrystalGolem": return Golem(new Color(0.35f, 0.5f, 0.8f), true);
            case "Vortex": return Vortex(new Color(0.55f, 0.25f, 0.9f));
            case "Reaper": return Reaper(new Color(0.2f, 0.2f, 0.28f));
            case "Beamer": return Beamer(new Color(0.3f, 0.9f, 1f));
            case "Cultist": return Shaman(new Color(0.65f, 0.15f, 0.2f));
            case "Juggernaut": return Orc(new Color(0.5f, 0.52f, 0.62f));
            case "VoidEye": return Blinker(new Color(0.55f, 0.2f, 1f));
            case "Turret": return Turret(new Color(0.55f, 0.58f, 0.66f));
            case "Sentry": return Sentry(new Color(0.65f, 0.3f, 0.9f));
            case "Charger": return Charger(new Color(0.55f, 0.36f, 0.24f));
            case "Shaman": return Shaman(new Color(0.25f, 0.55f, 0.4f));
            case "Blinker": return Blinker(new Color(0.85f, 0.3f, 0.85f));
            case "ShieldKnight": return ShieldKnight(new Color(0.25f, 0.45f, 0.9f));
            case "Mortar": return Mortar(Color.white);
            case "Marksman": return Marksman(new Color(0.32f, 0.45f, 0.3f));
            case "Ninja": return Ninja(new Color(0.16f, 0.16f, 0.22f));
            case "Assassin": return Ninja(new Color(0.5f, 0.2f, 0.55f));

            case "DarkKnight": return SpriteGenerator.CreateDarkKnight(32);
            case "Guardian": tint = new Color(1f, 0.9f, 0.55f); return SpriteGenerator.CreateDarkKnight(32);
            case "Shooter": return SpriteGenerator.CreateShooter(32);
            case "Archer": tint = new Color(0.7f, 1f, 0.65f); return SpriteGenerator.CreateShooter(32);
            case "Mage": return SpriteGenerator.CreateMage(32);
            case "IceMage": tint = new Color(0.65f, 0.9f, 1f); return SpriteGenerator.CreateMage(32);
            case "FireMage": tint = new Color(1f, 0.6f, 0.4f); return SpriteGenerator.CreateMage(32);
            case "NecroMage": tint = new Color(0.75f, 0.5f, 1f); return SpriteGenerator.CreateMage(32);
            case "Lich": tint = new Color(0.65f, 1f, 0.85f); return SpriteGenerator.CreateMage(32);
            case "Warlock": tint = new Color(1f, 0.5f, 0.9f); return SpriteGenerator.CreateMage(32);
            case "StormMage": tint = new Color(1f, 1f, 0.55f); return SpriteGenerator.CreateMage(32);
            case "Ghost": return SpriteGenerator.CreateGhost(32);
            case "Wraith": tint = new Color(0.6f, 0.7f, 1f, 0.85f); return SpriteGenerator.CreateGhost(32);
            case "Shadow": tint = new Color(0.4f, 0.35f, 0.5f, 0.9f); return SpriteGenerator.CreateGhost(32);
            case "Bomber": return SpriteGenerator.CreateBomber(32);
            case "FireElemental": tint = new Color(1f, 0.6f, 0.2f); return SpriteGenerator.CreateBomber(32);
            case "LivingBomb": tint = new Color(1f, 0.35f, 0.35f); return SpriteGenerator.CreateBomber(32);
            case "Tank": return SpriteGenerator.CreateTank(32);
            case "Flyer": return SpriteGenerator.CreateFlyer(32);
            case "Harpy": tint = new Color(1f, 0.7f, 0.85f); return SpriteGenerator.CreateFlyer(32);
            case "Spawner": return SpriteGenerator.CreateBoss(48, new Color(0.6f, 0.2f, 0.6f));
            case "Nightmare": return SpriteGenerator.CreateBoss(36, new Color(0.3f, 0.1f, 0.4f));

            case "GolemKing": return Golem(new Color(0.42f, 0.42f, 0.55f), true);
            case "SpiderQueen": return Spider(new Color(0.5f, 0.15f, 0.55f));
            case "CrownedBoar": return Charger(new Color(0.65f, 0.4f, 0.2f), true);
            case "Dragon": return Dragon();
            case "Necromancer": return Necromancer();
            case "GraveKnight": return GraveKnight();
            case "FrostQueen": return FrostQueen();
            case "Kraken": return Kraken();
            case "DemonLord": return DemonLord();
            default: return Slime(new Color(0.9f, 0.25f, 0.25f));
        }
    }
}
