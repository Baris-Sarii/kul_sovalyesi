using System.Collections.Generic;
using UnityEngine;

namespace Rogue
{
    public static class Layers
    {
        public const int Ground = 8;
        public const int OneWay = 9;
        public const int Player = 10;
        public const int Enemy = 11;
        public const int Pickup = 12;
        public const int Projectile = 13;

        public static readonly int GroundMask = (1 << Ground) | (1 << OneWay);
        public static readonly int SolidMask = 1 << Ground;
        public static readonly int EnemyMask = 1 << Enemy;
        public static readonly int PlayerMask = 1 << Player;

        static bool configured;
        public static void Configure()
        {
            if (configured) return;
            configured = true;
            int[] ours = { Ground, OneWay, Player, Enemy, Pickup, Projectile };
            // Önce bizim katmanlarımızın diğer her şeyle çarpışmasını kapat, sonra gerekenleri aç.
            foreach (int a in ours)
                for (int b = 0; b < 32; b++)
                    Physics2D.IgnoreLayerCollision(a, b, true);

            void On(int a, int b) => Physics2D.IgnoreLayerCollision(a, b, false);
            On(Player, Ground); On(Player, OneWay);
            On(Enemy, Ground); On(Enemy, OneWay);
            On(Pickup, Ground); On(Pickup, OneWay);
            On(Projectile, Ground);
        }
    }

    public enum Team { Player, Enemy }

    /// <summary>Her silah bir "renge" (istatistiğe) bağlıdır; o rengin parşömenleri silahı güçlendirir.</summary>
    public enum StatColor { Kuvvet, Ustalik, Dayaniklilik }

    public enum Status { None, Burn, Bleed, Freeze, Stun }

    public struct DamageInfo
    {
        public float amount;
        public Vector2 sourcePos;
        public Vector2 knockback;
        public bool crit;
        public bool heavy;          // dengeyi bozar (stagger)
        public bool unblockable;
        public bool isProjectile;
        public Status status;
        public float statusDuration;
        public Team team;
        public object source;

        public static DamageInfo Make(float amount, Vector2 from, Team team)
        {
            return new DamageInfo { amount = amount, sourcePos = from, team = team };
        }
    }

    public interface IDamageable
    {
        Team Team { get; }
        bool IsAlive { get; }
        /// <summary>Gerçekte uygulanan hasarı döndürür (0 = engellendi / kaçınıldı).</summary>
        float TakeDamage(DamageInfo info);
        Transform transform { get; }
    }

    public static class StatColors
    {
        public static Color Of(StatColor c)
        {
            switch (c)
            {
                case StatColor.Kuvvet: return new Color(0.95f, 0.32f, 0.25f);
                case StatColor.Ustalik: return new Color(0.68f, 0.38f, 0.98f);
                default: return new Color(0.35f, 0.9f, 0.4f);
            }
        }
        public static string Name(StatColor c)
        {
            switch (c)
            {
                case StatColor.Kuvvet: return "Kuvvet";
                case StatColor.Ustalik: return "Ustalık";
                default: return "Dayanıklılık";
            }
        }
    }

    /// <summary>Asset gerektirmeyen, çalışma anında üretilen basit sprite'lar.</summary>
    public static class RuntimeSprites
    {
        static Sprite circle, square, glow, crescent, ring, triangle;

        public static Sprite Square
        {
            get
            {
                if (square == null)
                {
                    var t = new Texture2D(4, 4) { filterMode = FilterMode.Point };
                    var px = new Color[16];
                    for (int i = 0; i < 16; i++) px[i] = Color.white;
                    t.SetPixels(px); t.Apply();
                    square = Sprite.Create(t, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4);
                }
                return square;
            }
        }

        public static Sprite Circle
        {
            get
            {
                if (circle == null) circle = MakeRadial(32, (d) => d < 0.95f ? 1f : Mathf.Clamp01((1f - d) * 20f));
                return circle;
            }
        }

        public static Sprite Glow
        {
            get
            {
                if (glow == null) glow = MakeRadial(64, (d) => Mathf.Pow(Mathf.Clamp01(1f - d), 2.2f));
                return glow;
            }
        }

        public static Sprite Ring
        {
            get
            {
                if (ring == null) ring = MakeRadial(64, (d) => Mathf.Clamp01(1f - Mathf.Abs(d - 0.85f) * 9f));
                return ring;
            }
        }

        public static Sprite Triangle
        {
            get
            {
                if (triangle == null)
                {
                    int s = 32;
                    var t = new Texture2D(s, s) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
                    for (int y = 0; y < s; y++)
                        for (int x = 0; x < s; x++)
                        {
                            float half = (s - y) / 2f;
                            float a = Mathf.Abs(x - s / 2f) < half ? 1f : 0f;
                            t.SetPixel(x, y, new Color(1, 1, 1, a));
                        }
                    t.Apply();
                    triangle = Sprite.Create(t, new Rect(0, 0, s, s), new Vector2(0.5f, 0f), s);
                }
                return triangle;
            }
        }

        /// <summary>Kılıç savuruş izi: sağa bakan hilal.</summary>
        public static Sprite Crescent
        {
            get
            {
                if (crescent == null)
                {
                    int w = 128, h = 128;
                    var t = new Texture2D(w, h) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
                    Vector2 c1 = new Vector2(w * 0.35f, h * 0.5f);
                    Vector2 c2 = new Vector2(w * 0.22f, h * 0.5f);
                    float r1 = w * 0.6f, r2 = w * 0.58f;
                    for (int y = 0; y < h; y++)
                        for (int x = 0; x < w; x++)
                        {
                            var p = new Vector2(x, y);
                            float d1 = (p - c1).magnitude;
                            float d2 = (p - c2).magnitude;
                            float a = Mathf.Clamp01((r1 - d1) / 3f) * Mathf.Clamp01((d2 - r2) / 6f);
                            float edge = Mathf.Clamp01((float)x / w * 1.6f);
                            a *= edge;
                            t.SetPixel(x, y, new Color(1, 1, 1, a));
                        }
                    t.Apply();
                    crescent = Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.3f, 0.5f), 64);
                }
                return crescent;
            }
        }

        static Sprite crystal;

        /// <summary>Piksel sanat kristal (beyaz/gri tonlarda; renk SpriteRenderer.color ile verilir). Pivot alt orta.</summary>
        public static Sprite Crystal
        {
            get
            {
                if (crystal == null)
                    crystal = FromAscii(new[]
                    {
                        "....o....",
                        "...oHo...",
                        "...oHLo..",
                        "..oHLLo..",
                        "..oHLDo..",
                        "..oHLDo..",
                        ".oHLLDDo.",
                        ".oHLLDDo.",
                        ".oHLLDDo.",
                        ".oHLLDDo.",
                        ".oHLLDDo.",
                        ".oHLLDDo.",
                        ".oLLLDDo.",
                        "..oLLDo..",
                        "...ooo...",
                    }, new Dictionary<char, Color>
                    {
                        { 'o', new Color(0.35f, 0.35f, 0.45f) }, { 'H', Color.white }, { 'L', new Color(0.82f, 0.86f, 0.95f) }, { 'D', new Color(0.55f, 0.58f, 0.72f) },
                    }, new Vector2(0.5f, 0f), 12);
                return crystal;
            }
        }

        /// <summary>ASCII satırlarından piksel sanat sprite üretir ('.' saydam). İlk satır en üsttür.</summary>
        public static Sprite FromAscii(string[] rows, Dictionary<char, Color> palette, Vector2 pivot, float ppu)
        {
            int h = rows.Length, w = 0;
            foreach (var r in rows) w = Mathf.Max(w, r.Length);
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                string row = rows[h - 1 - y];
                for (int x = 0; x < w; x++)
                {
                    char ch = x < row.Length ? row[x] : '.';
                    px[y * w + x] = palette.TryGetValue(ch, out var c) ? c : new Color(0, 0, 0, 0);
                }
            }
            t.SetPixels(px);
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, w, h), pivot, ppu);
        }

        static Sprite MakeRadial(int size, System.Func<float, float> alpha)
        {
            var t = new Texture2D(size, size) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            float r = size / 2f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = new Vector2(x + 0.5f - r, y + 0.5f - r).magnitude / r;
                    t.SetPixel(x, y, new Color(1, 1, 1, alpha(d)));
                }
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }
    }

    public static class Util
    {
        public static T Pick<T>(IList<T> list) => list[Random.Range(0, list.Count)];

        public static T PickWeighted<T>(IList<T> items, IList<float> weights)
        {
            float total = 0;
            for (int i = 0; i < weights.Count; i++) total += weights[i];
            float r = Random.value * total;
            for (int i = 0; i < items.Count; i++)
            {
                r -= weights[i];
                if (r <= 0) return items[i];
            }
            return items[items.Count - 1];
        }

        public static SpriteRenderer MakeSprite(string name, Sprite sprite, Transform parent, Vector3 pos, Color color, int order, float scale = 1f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = order;
            return sr;
        }

        /// <summary>Sprite'ın görünen alt kenarı "feet" noktasına oturacak şekilde konum döndürür (pivot ne olursa olsun).</summary>
        public static Vector3 OnGround(Vector3 feet, Sprite sprite, float scale = 1f)
        {
            if (sprite == null) return feet;
            return feet + Vector3.up * (-sprite.bounds.min.y * scale);
        }

        /// <summary>Sprite'ın üst kenarı "ceiling" noktasına asılı olacak şekilde konum döndürür.</summary>
        public static Vector3 Hanging(Vector3 ceiling, Sprite sprite, float scale = 1f)
        {
            if (sprite == null) return ceiling;
            return ceiling - Vector3.up * (sprite.bounds.max.y * scale);
        }

        public static void SetLayerRecursive(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform t in go.transform) SetLayerRecursive(t.gameObject, layer);
        }

        static readonly List<Collider2D> hitBuffer = new List<Collider2D>(32);

        /// <summary>Kutu alanındaki, verilen takıma ait olmayan canlı hedefleri döndürür (tekrarsız).</summary>
        public static List<IDamageable> FindTargets(Vector2 center, Vector2 size, Team attacker, List<IDamageable> results)
        {
            results.Clear();
            var filter = new ContactFilter2D();
            filter.SetLayerMask(attacker == Team.Player ? Layers.EnemyMask : Layers.PlayerMask);
            filter.useTriggers = true;
            hitBuffer.Clear();
            Physics2D.OverlapBox(center, size, 0f, filter, hitBuffer);
            foreach (var c in hitBuffer)
            {
                var d = c.GetComponentInParent<IDamageable>();
                if (d != null && d.IsAlive && d.Team != attacker && !results.Contains(d)) results.Add(d);
            }
            return results;
        }

        public static List<IDamageable> FindTargetsCircle(Vector2 center, float radius, Team attacker, List<IDamageable> results)
        {
            results.Clear();
            var filter = new ContactFilter2D();
            filter.SetLayerMask(attacker == Team.Player ? Layers.EnemyMask : Layers.PlayerMask);
            filter.useTriggers = true;
            hitBuffer.Clear();
            Physics2D.OverlapCircle(center, radius, filter, hitBuffer);
            foreach (var c in hitBuffer)
            {
                var d = c.GetComponentInParent<IDamageable>();
                if (d != null && d.IsAlive && d.Team != attacker && !results.Contains(d)) results.Add(d);
            }
            return results;
        }
    }
}
