using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Utilidades gráficas de ANDES-SIM: paleta, materiales (URP), texturas y sprites generados por código
/// y creación de primitivas. Todo el arte del escenario se genera aquí (sin assets de terceros).
/// </summary>
public static class AndesGfx
{
    // ------------------------------------------------------------------ paleta
    public static Color C(int r, int g, int b, float a = 1f) { return new Color(r / 255f, g / 255f, b / 255f, a); }
    public static readonly Color Ink      = C(5, 14, 23);
    public static readonly Color Navy     = C(9, 21, 34);
    public static readonly Color Panel    = C(12, 24, 38);
    public static readonly Color Emerald  = C(56, 242, 138);
    public static readonly Color Sky      = C(90, 184, 255);
    public static readonly Color Rose     = C(255, 90, 78);
    public static readonly Color Amber    = C(251, 191, 36);
    public static readonly Color Slate    = C(148, 163, 184);
    public static readonly Color Ice      = C(226, 245, 238);
    public static readonly Color Metal    = C(51, 65, 85);
    public static readonly Color Wood     = C(34, 52, 74);

    public static Color A(this Color c, float a) { return new Color(c.r, c.g, c.b, a); }
    public static Color Mul(this Color c, float k) { return new Color(c.r * k, c.g * k, c.b * k, c.a); }

    // ------------------------------------------------------------------ materiales
    static Material _litBase, _unlitBase, _addBase, _alphaBase;
    static readonly Dictionary<string, Material> _cache = new Dictionary<string, Material>();
    static Texture2D _white;

    public static Texture2D White
    {
        get
        {
            if (_white == null)
            {
                _white = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                _white.SetPixels32(new[] { new Color32(255, 255, 255, 255), new Color32(255, 255, 255, 255), new Color32(255, 255, 255, 255), new Color32(255, 255, 255, 255) });
                _white.Apply();
            }
            return _white;
        }
    }

    static Shader Sh(params string[] names)
    {
        foreach (var n in names)
        {
            var s = Shader.Find(n);
            if (s != null) return s;
        }
        return null;
    }

    static Material LoadBase(string resName, params string[] shaderNames)
    {
        var m = Resources.Load<Material>("ANDES_Mats/" + resName);
        if (m != null) return m;
        var sh = Sh(shaderNames);
        if (sh == null) sh = Shader.Find("Sprites/Default");
        return new Material(sh);
    }

    static void EnsureBases()
    {
        if (_litBase != null) return;
        _litBase = LoadBase("ANDES_Lit", "Universal Render Pipeline/Lit", "Universal Render Pipeline/Simple Lit", "Standard");
        _unlitBase = LoadBase("ANDES_Unlit", "Universal Render Pipeline/Unlit", "Unlit/Texture", "Sprites/Default");
        _addBase = LoadBase("ANDES_Additive", "Legacy Shaders/Particles/Additive", "Mobile/Particles/Additive", "Sprites/Default");
        _alphaBase = LoadBase("ANDES_Alpha", "Sprites/Default");
    }

    public static void SetColor(Material m, Color c)
    {
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Color")) m.SetColor("_Color", c);
    }

    public static void SetTex(Material m, Texture t)
    {
        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", t);
        if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", t);
    }

    public static void SetTiling(Material m, Vector2 s)
    {
        if (m.HasProperty("_BaseMap")) m.SetTextureScale("_BaseMap", s);
        if (m.HasProperty("_MainTex")) m.SetTextureScale("_MainTex", s);
    }

    /// <summary>Color de un material aditivo (la intensidad se controla con el alfa).</summary>
    public static void SetGlowColor(Material m, Color c)
    {
        if (m.HasProperty("_TintColor")) m.SetColor("_TintColor", new Color(c.r * 0.5f, c.g * 0.5f, c.b * 0.5f, c.a * 0.5f));
        else SetColor(m, c);
    }

    static Material Cached(string key, Func<Material> make)
    {
        Material m;
        if (_cache.TryGetValue(key, out m) && m != null) return m;
        m = make();
        _cache[key] = m;
        return m;
    }

    public static Material Lit(Color c, float smooth = 0.5f, float metal = 0f)
    {
        EnsureBases();
        string key = "L" + ColorUtility.ToHtmlStringRGBA(c) + smooth.ToString("F2") + metal.ToString("F2");
        return Cached(key, () =>
        {
            var m = new Material(_litBase);
            SetColor(m, c);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
            return m;
        });
    }

    public static Material LitTex(Texture t, Color c, Vector2 tiling, float smooth = 0.5f, float metal = 0f)
    {
        EnsureBases();
        var m = new Material(_litBase);
        SetColor(m, c);
        SetTex(m, t);
        SetTiling(m, tiling);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
        return m;
    }

    public static Material Unlit(Color c, Texture t = null, bool shared = true)
    {
        EnsureBases();
        if (t == null && shared)
        {
            string key = "U" + ColorUtility.ToHtmlStringRGBA(c);
            return Cached(key, () => { var m = new Material(_unlitBase); SetColor(m, c); return m; });
        }
        var mm = new Material(_unlitBase);
        SetColor(mm, c);
        if (t != null) SetTex(mm, t);
        return mm;
    }

    /// <summary>Material aditivo (halos, haces de luz, pulsos). Siempre instancia propia si hay textura.</summary>
    public static Material Glow(Color c, Texture t = null)
    {
        EnsureBases();
        var m = new Material(_addBase);
        SetGlowColor(m, c);
        SetTex(m, t != null ? t : Halo);
        m.renderQueue = 3100;
        return m;
    }

    /// <summary>Material transparente (vidrio, paneles holográficos).</summary>
    public static Material Alpha(Color c, Texture t = null)
    {
        EnsureBases();
        var m = new Material(_alphaBase);
        SetColor(m, c);
        SetTex(m, t != null ? t : White);
        m.renderQueue = 3000;
        return m;
    }

    // ------------------------------------------------------------------ texturas
    public static Texture2D MakeTexture(int w, int h, Func<float, float, Color> f, bool mips = false, TextureWrapMode wrap = TextureWrapMode.Clamp, int aniso = 1)
    {
        var t = new Texture2D(w, h, TextureFormat.RGBA32, mips, false);
        var px = new Color32[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                px[y * w + x] = (Color32)f((x + 0.5f) / w, (y + 0.5f) / h);
        t.SetPixels32(px);
        t.wrapMode = wrap;
        t.filterMode = FilterMode.Bilinear;
        t.anisoLevel = aniso;
        t.Apply(mips, true);
        return t;
    }

    static Texture2D _halo, _ring, _beam, _floor, _sky, _hex, _dots;

    /// <summary>Gradiente radial blanco con alfa (para halos/brillos aditivos).</summary>
    public static Texture2D Halo
    {
        get
        {
            if (_halo == null)
                _halo = MakeTexture(128, 128, (u, v) =>
                {
                    float d = Mathf.Clamp01(new Vector2(u - 0.5f, v - 0.5f).magnitude * 2f);
                    float a = Mathf.Pow(1f - d, 2.2f);
                    return new Color(1, 1, 1, a);
                });
            return _halo;
        }
    }

    /// <summary>Anillo con marcas (pads de teletransporte y portal).</summary>
    public static Texture2D RingTex
    {
        get
        {
            if (_ring == null)
                _ring = MakeTexture(256, 256, (u, v) =>
                {
                    Vector2 p = new Vector2(u - 0.5f, v - 0.5f) * 2f;
                    float r = p.magnitude;
                    float a = 0f;
                    float ring1 = 1f - Mathf.Clamp01(Mathf.Abs(r - 0.90f) / 0.045f);
                    float ring2 = 1f - Mathf.Clamp01(Mathf.Abs(r - 0.70f) / 0.025f);
                    float ang = Mathf.Atan2(p.y, p.x);
                    float dash = (Mathf.Sin(ang * 18f) > 0.15f) ? 1f : 0f;
                    float ring3 = (1f - Mathf.Clamp01(Mathf.Abs(r - 0.80f) / 0.05f)) * dash;
                    float fill = Mathf.Clamp01((0.62f - r) / 0.62f) * 0.35f;
                    a = Mathf.Max(Mathf.Max(ring1, ring2 * 0.8f), Mathf.Max(ring3 * 0.9f, fill));
                    return new Color(1, 1, 1, Mathf.Clamp01(a));
                });
            return _ring;
        }
    }

    /// <summary>Haz de luz vertical (degradado hacia arriba).</summary>
    public static Texture2D BeamTex
    {
        get
        {
            if (_beam == null)
                _beam = MakeTexture(64, 128, (u, v) =>
                {
                    float x = 1f - Mathf.Abs(u - 0.5f) * 2f;
                    float a = Mathf.Pow(Mathf.Clamp01(x), 1.6f) * Mathf.Pow(1f - v, 1.8f);
                    return new Color(1, 1, 1, a);
                });
            return _beam;
        }
    }

    public static Texture2D DotsTex
    {
        get
        {
            if (_dots == null)
                _dots = MakeTexture(64, 64, (u, v) =>
                {
                    float d = new Vector2(u - 0.5f, v - 0.5f).magnitude * 2f;
                    return new Color(1, 1, 1, Mathf.Clamp01((1f - d) * 3f));
                });
            return _dots;
        }
    }

    public static Texture2D FloorTex
    {
        get
        {
            if (_floor == null)
            {
                var rnd = new System.Random(11);
                _floor = MakeTexture(256, 256, (u, v) =>
                {
                    float n = (float)rnd.NextDouble() * 0.025f;
                    Color baseC = new Color(0.045f + n, 0.095f + n, 0.15f + n, 1f);
                    float ex = Mathf.Min(u, 1f - u), ey = Mathf.Min(v, 1f - v);
                    float edge = Mathf.Min(ex, ey);
                    float line = 1f - Mathf.Clamp01(edge / 0.012f);
                    float soft = 1f - Mathf.Clamp01(edge / 0.09f);
                    Color lineC = new Color(0.16f, 0.5f, 0.62f, 1f);
                    Color c = Color.Lerp(baseC, baseC * 1.45f, soft * 0.35f);
                    c = Color.Lerp(c, lineC, line * 0.85f);
                    return c;
                }, true, TextureWrapMode.Repeat, 8);
            }
            return _floor;
        }
    }

    public static Texture2D HexTex
    {
        get
        {
            if (_hex == null)
                _hex = MakeTexture(256, 256, (u, v) =>
                {
                    float scale = 7f;
                    Vector2 p = new Vector2(u * scale, v * scale * 1.0f);
                    Vector2 r = new Vector2(1f, 1.7320508f);
                    Vector2 h = r * 0.5f;
                    Vector2 a = new Vector2(Mod(p.x, r.x) - h.x, Mod(p.y, r.y) - h.y);
                    Vector2 q = p - h;
                    Vector2 b = new Vector2(Mod(q.x, r.x) - h.x, Mod(q.y, r.y) - h.y);
                    Vector2 gv = Vector2.Dot(a, a) < Vector2.Dot(b, b) ? a : b;
                    Vector2 ap = new Vector2(Mathf.Abs(gv.x), Mathf.Abs(gv.y));
                    float d = Mathf.Max(Vector2.Dot(ap, new Vector2(0.5f, 0.8660254f)), ap.x);
                    float edge = Mathf.Clamp01((d - 0.40f) / 0.09f);
                    float fill = 0.10f + 0.08f * Mathf.Sin(u * 12f + v * 9f);
                    return new Color(1, 1, 1, Mathf.Clamp01(edge * 0.9f + fill));
                }, true, TextureWrapMode.Repeat, 4);
            return _hex;
        }
    }

    static float Mod(float x, float y) { return x - y * Mathf.Floor(x / y); }

    public static Texture2D SkylineTex
    {
        get
        {
            if (_sky == null)
            {
                int w = 1024, h = 256;
                var rnd = new System.Random(7);
                var px = new Color32[w * h];
                for (int y = 0; y < h; y++)
                {
                    float t = y / (float)(h - 1);
                    Color c = Color.Lerp(AndesGfx.C(14, 44, 74), AndesGfx.C(2, 6, 18), t);
                    for (int x = 0; x < w; x++) px[y * w + x] = c;
                }
                for (int i = 0; i < 160; i++)
                {
                    int sx = rnd.Next(0, w), sy = rnd.Next(h / 2, h);
                    px[sy * w + sx] = new Color32(220, 235, 255, 255);
                }
                int bx = 0;
                while (bx < w)
                {
                    int bw = rnd.Next(40, 110);
                    int bh = rnd.Next(60, 190);
                    Color body = AndesGfx.C(6 + rnd.Next(0, 8), 16 + rnd.Next(0, 10), 30 + rnd.Next(0, 14));
                    for (int x = bx; x < Mathf.Min(bx + bw, w); x++)
                        for (int y = 0; y < bh; y++)
                            px[y * w + x] = body;
                    for (int wy = 10; wy < bh - 8; wy += 14)
                        for (int wx = bx + 8; wx < Mathf.Min(bx + bw, w) - 8; wx += 12)
                        {
                            if (rnd.NextDouble() < 0.55)
                            {
                                Color wc = rnd.NextDouble() < 0.3 ? AndesGfx.C(253, 224, 71) : AndesGfx.C(90, 184, 255);
                                for (int yy = 0; yy < 6; yy++)
                                    for (int xx = 0; xx < 5; xx++)
                                        px[(wy + yy) * w + (wx + xx)] = wc;
                            }
                        }
                    bx += bw + rnd.Next(2, 12);
                }
                _sky = new Texture2D(w, h, TextureFormat.RGBA32, true, false);
                _sky.SetPixels32(px);
                _sky.wrapMode = TextureWrapMode.Clamp;
                _sky.filterMode = FilterMode.Bilinear;
                _sky.anisoLevel = 4;
                _sky.Apply(true, true);
            }
            return _sky;
        }
    }

    // ------------------------------------------------------------------ sprites SDF (UI e íconos)
    static float SdBox(Vector2 p, Vector2 c, Vector2 h, float r)
    {
        var q = new Vector2(Mathf.Abs(p.x - c.x) - h.x + r, Mathf.Abs(p.y - c.y) - h.y + r);
        return new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - r;
    }

    static float SdSeg(Vector2 p, Vector2 a, Vector2 b)
    {
        var pa = p - a; var ba = b - a;
        float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Vector2.Dot(ba, ba));
        return (pa - ba * h).magnitude;
    }

    static float SdCircle(Vector2 p, Vector2 c, float r) { return (p - c).magnitude - r; }

    static float SdPoly(Vector2 p, Vector2[] v)
    {
        float d = -1e9f;
        for (int i = 0; i < v.Length; i++)
        {
            Vector2 a = v[i], b = v[(i + 1) % v.Length];
            Vector2 e = b - a;
            Vector2 n = new Vector2(e.y, -e.x).normalized;
            d = Mathf.Max(d, Vector2.Dot(p - a, n));
        }
        return d;
    }

    public static Sprite SdfSprite(int size, Func<Vector2, float> sdf, float borderPx = 0f)
    {
        var t = new Texture2D(size, size, TextureFormat.RGBA32, false, false);
        var px = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                var p = new Vector2((x + 0.5f) / size * 2f - 1f, (y + 0.5f) / size * 2f - 1f);
                float d = sdf(p);
                float a = Mathf.Clamp01(0.5f - d * size * 0.5f);
                px[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
            }
        t.SetPixels32(px);
        t.wrapMode = TextureWrapMode.Clamp;
        t.filterMode = FilterMode.Bilinear;
        t.Apply(false, true);
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect,
            new Vector4(borderPx, borderPx, borderPx, borderPx));
    }

    static Sprite _rr, _rrOutline, _circle, _ringSprite, _square;

    public static Sprite Square
    {
        get
        {
            if (_square == null) _square = Sprite.Create(White, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 100f);
            return _square;
        }
    }

    public static Sprite RoundRect { get { if (_rr == null) _rr = SdfSprite(64, p => SdBox(p, Vector2.zero, Vector2.one, 0.5f), 18f); return _rr; } }
    public static Sprite RoundRectOutline
    {
        get
        {
            if (_rrOutline == null)
                _rrOutline = SdfSprite(64, p => Mathf.Max(SdBox(p, Vector2.zero, Vector2.one, 0.5f), -SdBox(p, Vector2.zero, Vector2.one * 0.90f, 0.42f)), 18f);
            return _rrOutline;
        }
    }
    public static Sprite Circle { get { if (_circle == null) _circle = SdfSprite(64, p => SdCircle(p, Vector2.zero, 0.96f)); return _circle; } }
    public static Sprite RingSprite { get { if (_ringSprite == null) _ringSprite = SdfSprite(128, p => Mathf.Abs(p.magnitude - 0.86f) - 0.12f); return _ringSprite; } }

    public enum Icon { Warning, Shield, Flag, Mail, Lock, Check, Cross, Play, Pause, Next, Replay, Network, Key, Info, Eye, Swap, Credits }
    static readonly Dictionary<Icon, Sprite> _icons = new Dictionary<Icon, Sprite>();

    public static Sprite GetIcon(Icon i)
    {
        Sprite s;
        if (_icons.TryGetValue(i, out s) && s != null) return s;
        s = SdfSprite(128, IconSdf(i));
        _icons[i] = s;
        return s;
    }

    static Func<Vector2, float> IconSdf(Icon icon)
    {
        switch (icon)
        {
            case Icon.Warning:
                return p =>
                {
                    var tri = new[] { new Vector2(0f, 0.86f), new Vector2(-0.95f, -0.72f), new Vector2(0.95f, -0.72f) };
                    float d = SdPoly(p, tri) - 0.0f;
                    float bar = SdBox(p, new Vector2(0f, 0.04f), new Vector2(0.08f, 0.30f), 0.06f);
                    float dot = SdCircle(p, new Vector2(0f, -0.47f), 0.10f);
                    return Mathf.Max(d, -Mathf.Min(bar, dot));
                };
            case Icon.Shield:
                return p =>
                {
                    var v = new[] { new Vector2(-0.72f, 0.82f), new Vector2(-0.72f, 0.05f), new Vector2(0f, -0.92f), new Vector2(0.72f, 0.05f), new Vector2(0.72f, 0.82f) };
                    float d = SdPoly(p, v);
                    float c1 = SdSeg(p, new Vector2(-0.34f, 0.0f), new Vector2(-0.07f, -0.30f)) - 0.09f;
                    float c2 = SdSeg(p, new Vector2(-0.07f, -0.30f), new Vector2(0.38f, 0.28f)) - 0.09f;
                    return Mathf.Max(d, -Mathf.Min(c1, c2));
                };
            case Icon.Flag:
                return p =>
                {
                    float pole = SdBox(p, new Vector2(-0.62f, -0.05f), new Vector2(0.07f, 0.9f), 0.03f);
                    float cloth = SdBox(p, new Vector2(0.06f, 0.38f), new Vector2(0.66f, 0.46f), 0.02f);
                    float cx = Mathf.Floor((p.x + 0.60f) / 0.22f), cy = Mathf.Floor((p.y + 0.08f) / 0.23f);
                    if (((int)(cx + cy)) % 2 == 0 && p.x > -0.6f && p.y > -0.08f) cloth = Mathf.Max(cloth, 0.02f);
                    return Mathf.Min(pole, cloth);
                };
            case Icon.Mail:
                return p =>
                {
                    float d = SdBox(p, Vector2.zero, new Vector2(0.88f, 0.60f), 0.10f);
                    float l1 = SdSeg(p, new Vector2(-0.88f, 0.60f), new Vector2(0f, -0.08f)) - 0.05f;
                    float l2 = SdSeg(p, new Vector2(0.88f, 0.60f), new Vector2(0f, -0.08f)) - 0.05f;
                    return Mathf.Max(d, -Mathf.Min(l1, l2));
                };
            case Icon.Lock:
                return p =>
                {
                    float body = SdBox(p, new Vector2(0f, -0.28f), new Vector2(0.62f, 0.50f), 0.12f);
                    float sh = Mathf.Max(Mathf.Abs((p - new Vector2(0f, 0.32f)).magnitude - 0.34f) - 0.08f, -(p.y - 0.30f));
                    float d = Mathf.Min(body, sh);
                    float hole = Mathf.Min(SdCircle(p, new Vector2(0f, -0.22f), 0.10f), SdBox(p, new Vector2(0f, -0.42f), new Vector2(0.04f, 0.16f), 0.02f));
                    return Mathf.Max(d, -hole);
                };
            case Icon.Check:
                return p => Mathf.Min(SdSeg(p, new Vector2(-0.62f, -0.02f), new Vector2(-0.2f, -0.46f)), SdSeg(p, new Vector2(-0.2f, -0.46f), new Vector2(0.64f, 0.5f))) - 0.12f;
            case Icon.Cross:
                return p => Mathf.Min(SdSeg(p, new Vector2(-0.55f, -0.55f), new Vector2(0.55f, 0.55f)), SdSeg(p, new Vector2(-0.55f, 0.55f), new Vector2(0.55f, -0.55f))) - 0.12f;
            case Icon.Play:
                return p => SdPoly(p, new[] { new Vector2(-0.55f, 0.75f), new Vector2(-0.55f, -0.75f), new Vector2(0.80f, 0f) });
            case Icon.Pause:
                return p => Mathf.Min(SdBox(p, new Vector2(-0.34f, 0f), new Vector2(0.18f, 0.66f), 0.05f), SdBox(p, new Vector2(0.34f, 0f), new Vector2(0.18f, 0.66f), 0.05f));
            case Icon.Next:
                return p => Mathf.Min(SdPoly(p, new[] { new Vector2(-0.70f, 0.66f), new Vector2(-0.70f, -0.66f), new Vector2(0.38f, 0f) }),
                                      SdBox(p, new Vector2(0.58f, 0f), new Vector2(0.13f, 0.66f), 0.03f));
            case Icon.Replay:
                return p =>
                {
                    float r = Mathf.Abs(p.magnitude - 0.58f) - 0.13f;
                    float ang = Mathf.Atan2(p.y, p.x) * Mathf.Rad2Deg;
                    if (ang > 20f && ang < 95f) r = Mathf.Max(r, 0.3f);
                    float head = SdPoly(p, new[] { new Vector2(0.20f, 0.95f), new Vector2(0.20f, 0.40f), new Vector2(0.78f, 0.67f) });
                    return Mathf.Min(r, head);
                };
            case Icon.Network:
                return p =>
                {
                    float n1 = SdCircle(p, new Vector2(0f, 0.55f), 0.24f);
                    float n2 = SdCircle(p, new Vector2(-0.6f, -0.5f), 0.24f);
                    float n3 = SdCircle(p, new Vector2(0.6f, -0.5f), 0.24f);
                    float l = Mathf.Min(SdSeg(p, new Vector2(0f, 0.55f), new Vector2(-0.6f, -0.5f)), Mathf.Min(SdSeg(p, new Vector2(0f, 0.55f), new Vector2(0.6f, -0.5f)), SdSeg(p, new Vector2(-0.6f, -0.5f), new Vector2(0.6f, -0.5f)))) - 0.06f;
                    return Mathf.Min(Mathf.Min(n1, n2), Mathf.Min(n3, l));
                };
            case Icon.Key:
                return p =>
                {
                    float ring = Mathf.Abs(SdCircle(p, new Vector2(-0.45f, 0.05f), 0.34f)) - 0.11f;
                    float shaft = SdSeg(p, new Vector2(-0.12f, 0.05f), new Vector2(0.80f, 0.05f)) - 0.10f;
                    float t1 = SdSeg(p, new Vector2(0.50f, 0.05f), new Vector2(0.50f, -0.30f)) - 0.08f;
                    float t2 = SdSeg(p, new Vector2(0.75f, 0.05f), new Vector2(0.75f, -0.24f)) - 0.08f;
                    return Mathf.Min(Mathf.Min(ring, shaft), Mathf.Min(t1, t2));
                };
            case Icon.Info:
                return p =>
                {
                    float d = SdCircle(p, Vector2.zero, 0.92f);
                    float dot = SdCircle(p, new Vector2(0f, 0.46f), 0.11f);
                    float bar = SdBox(p, new Vector2(0f, -0.10f), new Vector2(0.10f, 0.36f), 0.05f);
                    return Mathf.Max(d, -Mathf.Min(dot, bar));
                };
            case Icon.Eye:
                return p =>
                {
                    float lens = Mathf.Max(SdCircle(p, new Vector2(0f, -0.62f), 1.05f), SdCircle(p, new Vector2(0f, 0.62f), 1.05f));
                    float outer = lens;
                    float ring = Mathf.Max(outer, -(lens + 0.16f));
                    float pupil = SdCircle(p, Vector2.zero, 0.26f);
                    return Mathf.Min(ring, pupil);
                };
            case Icon.Swap:
                return p =>
                {
                    float a = Mathf.Min(SdSeg(p, new Vector2(-0.75f, 0.42f), new Vector2(0.45f, 0.42f)) - 0.09f,
                                        SdPoly(p, new[] { new Vector2(0.40f, 0.76f), new Vector2(0.40f, 0.08f), new Vector2(0.92f, 0.42f) }));
                    float b = Mathf.Min(SdSeg(p, new Vector2(0.75f, -0.42f), new Vector2(-0.45f, -0.42f)) - 0.09f,
                                        SdPoly(p, new[] { new Vector2(-0.40f, -0.08f), new Vector2(-0.40f, -0.76f), new Vector2(-0.92f, -0.42f) }));
                    return Mathf.Min(a, b);
                };
            default: // Credits: libro simple
                return p => Mathf.Max(SdBox(p, Vector2.zero, new Vector2(0.78f, 0.80f), 0.10f),
                                      -Mathf.Min(SdSeg(p, new Vector2(-0.40f, 0.40f), new Vector2(0.40f, 0.40f)), Mathf.Min(SdSeg(p, new Vector2(-0.40f, 0.05f), new Vector2(0.40f, 0.05f)), SdSeg(p, new Vector2(-0.40f, -0.30f), new Vector2(0.15f, -0.30f)))) + 0.07f);
        }
    }

    // ------------------------------------------------------------------ primitivas
    public static class Prim
    {
        public static GameObject Make(PrimitiveType type, Transform parent, string name, Vector3 localPos, Vector3 localScale, Material mat, bool collider = false)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            var col = go.GetComponent<Collider>();
            if (col != null && !collider) UnityEngine.Object.Destroy(col);
            var r = go.GetComponent<Renderer>();
            if (r != null)
            {
                r.sharedMaterial = mat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            return go;
        }

        public static GameObject Cube(Transform p, string n, Vector3 pos, Vector3 size, Material m, bool col = false)
        { return Make(PrimitiveType.Cube, p, n, pos, size, m, col); }

        public static GameObject Sphere(Transform p, string n, Vector3 pos, float diameter, Material m, bool col = false)
        { return Make(PrimitiveType.Sphere, p, n, pos, Vector3.one * diameter, m, col); }

        /// <summary>Cilindro vertical con altura y diámetro reales.</summary>
        public static GameObject Cyl(Transform p, string n, Vector3 pos, float diameter, float height, Material m, bool col = false)
        { return Make(PrimitiveType.Cylinder, p, n, pos, new Vector3(diameter, height * 0.5f, diameter), m, col); }

        /// <summary>Quad cuyo lado visible apunta hacia <paramref name="facing"/>.</summary>
        public static GameObject Quad(Transform p, string n, Vector3 pos, Vector2 size, Vector3 facing, Material m, bool col = false)
        {
            var go = Make(PrimitiveType.Quad, p, n, pos, new Vector3(size.x, size.y, 1f), m, col);
            go.transform.localRotation = Quaternion.LookRotation(-facing.normalized, Mathf.Abs(facing.normalized.y) > 0.99f ? Vector3.forward : Vector3.up);
            return go;
        }

        public static GameObject FloorQuad(Transform p, string n, Vector3 pos, Vector2 size, Material m)
        {
            var go = Make(PrimitiveType.Quad, p, n, pos, new Vector3(size.x, size.y, 1f), m, false);
            go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            return go;
        }

        /// <summary>Halo aditivo que siempre mira a la cámara.</summary>
        public static GameObject HaloBillboard(Transform p, string n, Vector3 pos, float size, Color c)
        {
            var go = Make(PrimitiveType.Quad, p, n, pos, new Vector3(size, size, 1f), Glow(c), false);
            go.AddComponent<AndesBillboard>();
            return go;
        }

        public static GameObject Empty(Transform p, string n, Vector3 pos)
        {
            var go = new GameObject(n);
            go.transform.SetParent(p, false);
            go.transform.localPosition = pos;
            return go;
        }

        /// <summary>Marco de alambre (12 aristas) alrededor de un volumen.</summary>
        public static GameObject WireBox(Transform p, string n, Vector3 center, Vector3 size, float t, Material m)
        {
            var root = Empty(p, n, center);
            Vector3 h = size * 0.5f;
            for (int ix = -1; ix <= 1; ix += 2)
                for (int iy = -1; iy <= 1; iy += 2)
                {
                    Cube(root.transform, "ez", new Vector3(ix * h.x, iy * h.y, 0f), new Vector3(t, t, size.z + t), m);
                    Cube(root.transform, "ey", new Vector3(ix * h.x, 0f, iy * h.z), new Vector3(t, size.y + t, t), m);
                    Cube(root.transform, "ex", new Vector3(0f, ix * h.y, iy * h.z), new Vector3(size.x + t, t, t), m);
                }
            return root;
        }
    }
}
