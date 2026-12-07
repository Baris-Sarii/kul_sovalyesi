using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Rogue
{
    public enum BackWall { Dirt, Planks, Bricks, Stone, Cave }

    /// <summary>
    /// Arka duvar karoları: her biyom için kodla üretilen, kendini tekrarlayan 32x32 piksel desen
    /// (tahta, tuğla, taş blok, mağara kayası). Gri tonlu üretilir; renk biyomun bgTint'i ile verilir.
    /// Böylece arka plan, önündeki toprak zeminden net biçimde ayrılır.
    /// </summary>
    public static class Backdrops
    {
        static readonly Dictionary<BackWall, Tile> cache = new Dictionary<BackWall, Tile>();
        const int S = 32;

        public static TileBase Get(BackWall style)
        {
            if (style == BackWall.Dirt) return GameAssets.I.groundTiles[4];
            if (cache.TryGetValue(style, out var t) && t != null) return t;
            var px = new float[S * S];
            var rng = new System.Random(1234 + (int)style);
            switch (style)
            {
                case BackWall.Planks: Planks(px, rng); break;
                case BackWall.Bricks: Bricks(px, rng); break;
                case BackWall.Stone: Stone(px, rng); break;
                default: Cave(px, rng); break;
            }
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
            var cols = new Color[S * S];
            for (int i = 0; i < cols.Length; i++) { float v = Mathf.Clamp01(px[i]); cols[i] = new Color(v, v, v, 1); }
            tex.SetPixels(cols);
            tex.Apply();
            var tile = ScriptableObject.CreateInstance<Tile>();
            tile.sprite = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), S);
            tile.colliderType = Tile.ColliderType.None;
            cache[style] = tile;
            return tile;
        }

        static float N(System.Random r, float a) => ((float)r.NextDouble() * 2f - 1f) * a;

        static void Planks(float[] px, System.Random r)
        {
            int w = 8;
            for (int p = 0; p < S / w; p++)
            {
                float baseV = 0.5f + N(r, 0.06f);
                float grainPhase = (float)r.NextDouble() * 10f;
                for (int x = p * w; x < p * w + w; x++)
                    for (int y = 0; y < S; y++)
                    {
                        float v = baseV + Mathf.Sin(y * 0.45f + grainPhase + x * 0.9f) * 0.03f + N(r, 0.025f);
                        int lx = x - p * w;
                        if (lx == 0) v = 0.2f;                  // derz
                        else if (lx == 1) v += 0.08f;           // kenar ışığı
                        else if (lx == w - 1) v -= 0.08f;       // kenar gölgesi
                        px[y * S + x] = v;
                    }
                // çiviler
                px[3 * S + p * w + 4] = 0.25f; px[28 * S + p * w + 4] = 0.25f;
            }
            // yatay kiriş
            for (int x = 0; x < S; x++)
                for (int y = 14; y < 18; y++)
                    px[y * S + x] = y == 14 ? 0.2f : (y == 17 ? 0.28f : 0.42f + N(r, 0.02f));
        }

        static void Bricks(float[] px, System.Random r)
        {
            int bh = 8, bw = 16;
            for (int row = 0; row < S / bh; row++)
            {
                int off = row % 2 == 0 ? 0 : bw / 2;
                for (int b = -1; b < S / bw + 1; b++)
                {
                    float baseV = 0.52f + N(r, 0.07f);
                    for (int lx = 0; lx < bw; lx++)
                        for (int ly = 0; ly < bh; ly++)
                        {
                            int x = b * bw + off + lx, y = row * bh + ly;
                            if (x < 0 || x >= S) continue;
                            float v = baseV + N(r, 0.03f);
                            if (lx == 0 || ly == 0) v = 0.22f;          // harç
                            else if (ly == bh - 1) v += 0.07f;          // üst ışık
                            else if (ly == 1) v -= 0.06f;               // alt gölge
                            px[y * S + x] = v;
                        }
                }
            }
        }

        static void Stone(float[] px, System.Random r)
        {
            int bs = 16;
            for (int by = 0; by < 2; by++)
                for (int bx = -1; bx < 2; bx++)
                {
                    int off = by == 0 ? 0 : 8;
                    float baseV = 0.46f + N(r, 0.07f);
                    for (int lx = 0; lx < bs; lx++)
                        for (int ly = 0; ly < bs; ly++)
                        {
                            int x = bx * bs + off + lx, y = by * bs + ly;
                            if (x < 0 || x >= S) continue;
                            float v = baseV + N(r, 0.035f);
                            if (lx == 0 || ly == 0) v = 0.18f;
                            else if (lx == 1 || ly == bs - 1) v += 0.09f;
                            else if (lx == bs - 1 || ly == 1) v -= 0.08f;
                            px[y * S + x] = v;
                        }
                }
            // çatlak
            int cx = r.Next(4, 12), cy = r.Next(18, 28);
            for (int i = 0; i < 6; i++) { px[cy * S + cx] = 0.2f; cx += 1; cy += r.Next(-1, 2); cy = Mathf.Clamp(cy, 17, 30); }
        }

        static void Cave(float[] px, System.Random r)
        {
            float ox = (float)r.NextDouble() * 50f;
            for (int x = 0; x < S; x++)
                for (int y = 0; y < S; y++)
                {
                    // Döşenebilir gürültü: periyodik koordinatlarla
                    float a = x / (float)S * Mathf.PI * 2f, b = y / (float)S * Mathf.PI * 2f;
                    float n = Mathf.PerlinNoise(ox + Mathf.Cos(a) * 1.3f, Mathf.Sin(a) * 1.3f + Mathf.Cos(b) * 1.3f + Mathf.Sin(b) * 0.7f);
                    float v = 0.36f + n * 0.16f + N(r, 0.02f);
                    if (n > 0.62f) v += 0.03f;
                    if (n < 0.3f) v -= 0.04f;
                    px[y * S + x] = v;
                }
        }
    }
}
