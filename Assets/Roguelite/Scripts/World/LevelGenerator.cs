using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Rogue
{
    public class RoomInfo
    {
        public int cx, cy;
        public RectInt interior;
        public bool onPath, side, start, end;
        public bool left, right, up, down;
        public int shaftUpX = -1, shaftDownX = -1;
    }

    public class LevelData
    {
        public int w, h;
        public bool[,] solid;
        public bool[,] oneWay;
        public bool[,] interior;
        public List<RoomInfo> rooms = new List<RoomInfo>();
        public Vector2 playerStart;
        public Vector2 exitPos;
        public Rect bounds;
        public Vector2 bossPos;
        public List<Vector2> chests = new List<Vector2>();

        public bool Solid(int x, int y) => x < 0 || y < 0 || x >= w || y >= h || solid[x, y];
        public bool Free(int x, int y) => x >= 0 && y >= 0 && x < w && y < h && !solid[x, y] && !oneWay[x, y];
        public bool Standable(int x, int y) => (Solid(x, y - 1) || (y - 1 >= 0 && oneWay[x, y - 1])) && Free(x, y) && Free(x, y + 1);
    }

    /// <summary>
    /// Prosedürel level üretimi:
    ///  1) Oda ızgarasında başlangıçtan bitişe rastgele bir ana yol yürünür (yatay veya dikey ağırlıklı biyoma göre).
    ///  2) Ana yola bağlı ölü-uç yan odalar eklenir (hazine, parşömen, silah).
    ///  3) Odalar oyulur; yatay bağlantılar kapı, dikey bağlantılar tek yönlü platform bacalarıyla açılır.
    ///  4) Her odaya rastgele özellikler (çıkıntılar, bloklar, sütunlar, asma kütleler, ara kat, dikenler) eklenir.
    ///  5) Tilemap'lere otomatik kenar seçimiyle (autotile) basılır, düşman/ganimet/dekor yerleştirilir.
    /// </summary>
    public class LevelGenerator
    {
        const int T = 2; // odalar arası duvar kalınlığı
        BiomeDef biome;
        LevelData data;
        System.Random rng;

        int R(int min, int maxExclusive) => rng.Next(min, maxExclusive);
        float F() => (float)rng.NextDouble();

        public LevelData Generate(BiomeDef b, int seed)
        {
            biome = b;
            rng = new System.Random(seed);
            int cw = b.roomW + T, ch = b.roomH + T;
            data = new LevelData { w = b.gridW * cw + T, h = b.gridH * ch + T };
            data.solid = new bool[data.w, data.h];
            data.oneWay = new bool[data.w, data.h];
            data.interior = new bool[data.w, data.h];
            for (int x = 0; x < data.w; x++) for (int y = 0; y < data.h; y++) data.solid[x, y] = true;

            var grid = new RoomInfo[b.gridW, b.gridH];
            for (int cx = 0; cx < b.gridW; cx++)
                for (int cy = 0; cy < b.gridH; cy++)
                    grid[cx, cy] = new RoomInfo
                    {
                        cx = cx, cy = cy,
                        interior = new RectInt(T + cx * cw, T + cy * ch, b.roomW, b.roomH)
                    };

            // 1) Ana yol
            var path = new List<RoomInfo>();
            if (b.gridW == 1 && b.gridH == 1)
            {
                path.Add(grid[0, 0]);
            }
            else if (!b.vertical)
            {
                int cx = 0, cy = R(0, b.gridH);
                path.Add(grid[cx, cy]);
                while (cx < b.gridW - 1)
                {
                    var options = new List<Vector2Int> { new Vector2Int(1, 0), new Vector2Int(1, 0), new Vector2Int(1, 0) };
                    if (cy + 1 < b.gridH && !grid[cx, cy + 1].onPath && !path.Contains(grid[cx, cy + 1])) options.Add(new Vector2Int(0, 1));
                    if (cy - 1 >= 0 && !path.Contains(grid[cx, cy - 1])) options.Add(new Vector2Int(0, -1));
                    var m = options[R(0, options.Count)];
                    Connect(grid[cx, cy], grid[cx + m.x, cy + m.y]);
                    cx += m.x; cy += m.y;
                    path.Add(grid[cx, cy]);
                }
            }
            else
            {
                int cx = R(0, b.gridW), cy = b.gridH - 1;
                path.Add(grid[cx, cy]);
                int lateral = 0;
                while (cy > 0)
                {
                    var options = new List<Vector2Int> { new Vector2Int(0, -1), new Vector2Int(0, -1) };
                    if (lateral < 2)
                    {
                        if (cx + 1 < b.gridW && !path.Contains(grid[cx + 1, cy])) { options.Add(new Vector2Int(1, 0)); options.Add(new Vector2Int(1, 0)); }
                        if (cx - 1 >= 0 && !path.Contains(grid[cx - 1, cy])) { options.Add(new Vector2Int(-1, 0)); options.Add(new Vector2Int(-1, 0)); }
                    }
                    var m = options[R(0, options.Count)];
                    lateral = m.y == 0 ? lateral + 1 : 0;
                    Connect(grid[cx, cy], grid[cx + m.x, cy + m.y]);
                    cx += m.x; cy += m.y;
                    path.Add(grid[cx, cy]);
                }
            }
            foreach (var r in path) r.onPath = true;
            path[0].start = true;
            path[path.Count - 1].end = true;

            // 2) Yan odalar
            var used = new List<RoomInfo>(path);
            foreach (var r in path)
            {
                if (r.start || r.end) continue;
                foreach (var d in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
                {
                    int nx = r.cx + d.x, ny = r.cy + d.y;
                    if (nx < 0 || ny < 0 || nx >= b.gridW || ny >= b.gridH) continue;
                    var n = grid[nx, ny];
                    if (used.Contains(n) || F() > b.sideRoomChance) continue;
                    n.side = true;
                    Connect(r, n);
                    used.Add(n);
                }
            }
            data.rooms = used;

            // 2b) Oda boyutu çeşitliliği: her oda kendi hücresinde farklı genişlik/yükseklikte
            if (b.roomVariance > 0 && used.Count > 1)
            {
                foreach (var r in used) Resize(r, b);
                foreach (var r in used)
                {
                    if (!r.up) continue;
                    var u = grid[r.cx, r.cy + 1];
                    int lo = Mathf.Max(r.interior.xMin, u.interior.xMin), hi = Mathf.Min(r.interior.xMax, u.interior.xMax);
                    if (hi - lo < 10) { r.interior = FullRect(r, b); u.interior = FullRect(u, b); }
                }
            }

            // 3) Oyma
            foreach (var r in used) Carve(r.interior);
            foreach (var r in used)
            {
                if (r.right) CarveDoor(r, grid[r.cx + 1, r.cy]);
                if (r.up) CarveShaft(r, grid[r.cx, r.cy + 1]);
            }

            if (b.caves) Erode();

            // 4) Oda özellikleri
            foreach (var r in used) Decorate(r);

            var startRoom = path[0];
            var endRoom = path[path.Count - 1];
            data.playerStart = FloorPoint(startRoom, startRoom.interior.xMin + 3);
            data.exitPos = FloorPoint(endRoom, endRoom.interior.xMax - 4);
            data.bossPos = FloorPoint(startRoom, startRoom.interior.xMin + startRoom.interior.width * 2 / 3);
            data.bounds = new Rect(0, 0, data.w, data.h);
            return data;
        }

        RectInt FullRect(RoomInfo r, BiomeDef b) => new RectInt(T + r.cx * (b.roomW + T), T + r.cy * (b.roomH + T), b.roomW, b.roomH);

        void Resize(RoomInfo r, BiomeDef b)
        {
            var full = FullRect(r, b);
            int w = Mathf.Clamp(Mathf.RoundToInt(full.width * (1f - F() * b.roomVariance * 1.3f)), 14, full.width);
            int h = Mathf.Clamp(Mathf.RoundToInt(full.height * (1f - F() * b.roomVariance * 1.8f)), 9, full.height);
            int x = full.xMin + R(0, full.width - w + 1);
            r.interior = new RectInt(x, full.yMin, w, h);
        }

        /// <summary>Mağara biyomları: oda kenarlarındaki kayayı gürültüyle aşındırarak organik duvarlar oluşturur.</summary>
        void Erode()
        {
            float ox = F() * 100f, oy = F() * 100f;
            var carve = new List<Vector2Int>();
            for (int x = 3; x < data.w - 3; x++)
                for (int y = 3; y < data.h - 3; y++)
                {
                    if (!data.solid[x, y]) continue;
                    bool near = false;
                    for (int dx = -2; dx <= 2 && !near; dx++)
                        for (int dy = -2; dy <= 2 && !near; dy++)
                            if (data.interior[x + dx, y + dy]) near = true;
                    if (!near) continue;
                    if (Mathf.PerlinNoise(ox + x * 0.23f, oy + y * 0.23f) > 0.57f) carve.Add(new Vector2Int(x, y));
                }
            foreach (var c in carve) data.solid[c.x, c.y] = false;
        }

        void Connect(RoomInfo a, RoomInfo b)
        {
            if (b.cx > a.cx) { a.right = true; b.left = true; }
            else if (b.cx < a.cx) { a.left = true; b.right = true; }
            else if (b.cy > a.cy) { a.up = true; b.down = true; }
            else { a.down = true; b.up = true; }
        }

        void Carve(RectInt r)
        {
            for (int x = r.xMin; x < r.xMax; x++)
                for (int y = r.yMin; y < r.yMax; y++)
                {
                    data.solid[x, y] = false;
                    data.interior[x, y] = true;
                }
        }

        void CarveDoor(RoomInfo a, RoomInfo b)
        {
            int y0 = a.interior.yMin;
            for (int x = a.interior.xMax; x < b.interior.xMin; x++)
                for (int y = y0; y < y0 + 5; y++)
                {
                    data.solid[x, y] = false;
                    data.interior[x, y] = true;
                }
        }

        /// <summary>a altta, b üstte. Duvarda 3 geniş baca açar; alttan yukarı zikzak basamaklar, üst odanın zemininde tek yönlü kapak.</summary>
        void CarveShaft(RoomInfo a, RoomInfo b)
        {
            int lo = Mathf.Max(a.interior.xMin, b.interior.xMin) + 2;
            int hi = Mathf.Min(a.interior.xMax, b.interior.xMax) - 5;
            int xs = hi > lo ? R(lo, hi + 1) : lo;
            a.shaftUpX = xs; b.shaftDownX = xs;
            int top = b.interior.yMin - 1;
            for (int x = xs; x < xs + 3; x++)
                for (int y = a.interior.yMax; y <= top; y++)
                {
                    data.solid[x, y] = false;
                    data.interior[x, y] = true;
                }

            int side = F() < 0.5f ? 1 : -1;
            for (int y = a.interior.yMin + 3; y < top - 1; y += 3)
            {
                int px = y >= a.interior.yMax - 3 ? xs : Mathf.Clamp(xs + side * 3, a.interior.xMin + 1, a.interior.xMax - 4);
                for (int x = px; x < px + 3; x++) if (!data.solid[x, y]) data.oneWay[x, y] = true;
                side = -side;
            }
            for (int x = xs; x < xs + 3; x++) data.oneWay[x, top] = true;
        }

        bool Reserved(RoomInfo r, int x)
        {
            if (r.left && x < r.interior.xMin + 3) return true;
            if (r.right && x >= r.interior.xMax - 3) return true;
            if (r.shaftUpX >= 0 && x >= r.shaftUpX - 3 && x <= r.shaftUpX + 5) return true;
            if (r.shaftDownX >= 0 && x >= r.shaftDownX - 1 && x <= r.shaftDownX + 3) return true;
            return false;
        }

        void Decorate(RoomInfo r)
        {
            if (biome.kind != StageKind.Biome) return;
            var I = r.interior;
            int features = R(1, 4) + biome.extraFeatures;
            for (int f = 0; f < features; f++)
            {
                int kind = R(0, 6);
                switch (kind)
                {
                    case 0: // çıkıntı (tek yönlü)
                    {
                        int w = R(3, 8);
                        int x = R(I.xMin + 1, I.xMax - w - 1);
                        int y = I.yMin + (F() < 0.5f ? R(4, 6) : R(8, 10));
                        bool ok = true;
                        for (int i = x; i < x + w; i++) if (r.shaftUpX >= 0 && i >= r.shaftUpX - 3 && i <= r.shaftUpX + 5) ok = false;
                        if (!ok) break;
                        for (int i = x; i < x + w; i++) data.oneWay[i, y] = true;
                        break;
                    }
                    case 1: // yer bloğu
                    {
                        int w = R(2, 6), h = R(1, 3);
                        int x = R(I.xMin + 2, I.xMax - w - 2);
                        if (AnyReserved(r, x, w)) break;
                        for (int i = x; i < x + w; i++) for (int j = I.yMin; j < I.yMin + h; j++) data.solid[i, j] = true;
                        break;
                    }
                    case 2: // sütun + basamak
                    {
                        int x = R(I.xMin + 4, I.xMax - 6);
                        if (AnyReserved(r, x - 3, 6)) break;
                        int h = R(3, 5);
                        for (int i = x; i < x + 2; i++) for (int j = I.yMin; j < I.yMin + h; j++) data.solid[i, j] = true;
                        if (h >= 4) for (int i = x - 3; i < x; i++) data.oneWay[i, I.yMin + 2] = true;
                        break;
                    }
                    case 3: // tavandan asılı kütle
                    {
                        int w = R(3, 7), h = R(2, 4);
                        int x = R(I.xMin + 1, I.xMax - w - 1);
                        if (AnyReserved(r, x, w)) break;
                        for (int i = x; i < x + w; i++) for (int j = I.yMax - h; j < I.yMax; j++) data.solid[i, j] = true;
                        break;
                    }
                    case 4: // ara kat (tek yönlü uzun platform)
                    {
                        int w = Mathf.RoundToInt(I.width * (0.35f + F() * 0.25f));
                        bool leftSide = F() < 0.5f;
                        int x = leftSide ? I.xMin + 1 : I.xMax - w - 1;
                        int y = I.yMin + R(6, 8);
                        bool ok = true;
                        for (int i = x; i < x + w; i++) if (r.shaftUpX >= 0 && i >= r.shaftUpX - 3 && i <= r.shaftUpX + 5) ok = false;
                        if (!ok) break;
                        for (int i = x; i < x + w; i++) data.oneWay[i, y] = true;
                        int sx = leftSide ? x + w : x - 3;
                        sx = Mathf.Clamp(sx, I.xMin + 1, I.xMax - 4);
                        for (int i = sx; i < sx + 3; i++) data.oneWay[i, y - 3] = true;
                        break;
                    }
                    default: // basamaklı yükselti
                    {
                        int x = R(I.xMin + 3, I.xMax - 9);
                        if (AnyReserved(r, x, 7)) break;
                        for (int i = 0; i < 7; i++)
                        {
                            int h = i < 2 ? 1 : (i < 5 ? 2 : 1);
                            for (int j = I.yMin; j < I.yMin + h; j++) data.solid[x + i, j] = true;
                        }
                        break;
                    }
                }
            }
        }

        bool AnyReserved(RoomInfo r, int x, int w)
        {
            for (int i = x; i < x + w; i++) if (Reserved(r, i)) return true;
            return false;
        }

        public Vector2 FloorPoint(RoomInfo r, int x)
        {
            x = Mathf.Clamp(x, r.interior.xMin + 1, r.interior.xMax - 2);
            for (int y = r.interior.yMin; y < r.interior.yMax - 2; y++)
                if (data.Standable(x, y)) return new Vector2(x + 0.5f, y);
            return new Vector2(x + 0.5f, r.interior.yMin);
        }

        /// <summary>Odada rastgele durulabilir bir nokta (zemin veya platform üstü).</summary>
        public bool RandomStand(RoomInfo r, out Vector2 pos, int marginX = 2)
        {
            for (int tries = 0; tries < 30; tries++)
            {
                int x = R(r.interior.xMin + marginX, r.interior.xMax - marginX);
                var spots = new List<int>();
                for (int y = r.interior.yMin; y < r.interior.yMax - 2; y++)
                    if (data.Standable(x, y) && data.Standable(x - 1, y) && data.Standable(x + 1, y)) spots.Add(y);
                if (spots.Count == 0) continue;
                int sy = spots[R(0, spots.Count)];
                pos = new Vector2(x + 0.5f, sy);
                return true;
            }
            pos = Vector2.zero;
            return false;
        }

        // ================================================================== Tilemap'e basma

        public static void Paint(LevelData d, BiomeDef b, Tilemap ground, Tilemap oneWay, Tilemap background)
        {
            var a = GameAssets.I;
            ground.ClearAllTiles();
            oneWay.ClearAllTiles();
            background.ClearAllTiles();
            int n = d.w * d.h;
            var positions = new List<Vector3Int>(n);
            var tiles = new List<TileBase>(n);
            var owPos = new List<Vector3Int>();
            var owTiles = new List<TileBase>();
            var bgPos = new List<Vector3Int>();
            var bgTiles = new List<TileBase>();
            var backTile = Backdrops.Get(b.backWall);
            const int pad = 12;

            for (int x = -pad; x < d.w + pad; x++)
                for (int y = -pad; y < d.h + pad; y++)
                {
                    bool s = d.Solid(x, y);
                    if (s)
                    {
                        bool up = d.Solid(x, y + 1), down = d.Solid(x, y - 1), left = d.Solid(x - 1, y), right = d.Solid(x + 1, y);
                        int row = !up ? 0 : (!down ? 2 : 1);
                        int colI = !left ? 0 : (!right ? 2 : 1);
                        positions.Add(new Vector3Int(x, y, 0));
                        tiles.Add(a.groundTiles[row * 3 + colI]);
                    }
                    else
                    {
                        bgPos.Add(new Vector3Int(x, y, 0));
                        bgTiles.Add(backTile);
                    }
                    if (x >= 0 && y >= 0 && x < d.w && y < d.h && d.oneWay[x, y])
                    {
                        bool l = x > 0 && d.oneWay[x - 1, y];
                        bool r = x < d.w - 1 && d.oneWay[x + 1, y];
                        int idx = !l ? 0 : (!r ? 2 : 1);
                        owPos.Add(new Vector3Int(x, y, 0));
                        owTiles.Add(a.oneWayTiles[idx]);
                    }
                }
            ground.SetTiles(positions.ToArray(), tiles.ToArray());
            oneWay.SetTiles(owPos.ToArray(), owTiles.ToArray());
            background.SetTiles(bgPos.ToArray(), bgTiles.ToArray());
            ground.color = b.groundTint;
            oneWay.color = b.groundTint;
            background.color = b.bgTint;
        }

        // ================================================================== Doldurma

        public void Populate(LevelData d, BiomeDef b, RunState run, Transform root)
        {
            if (b.kind != StageKind.Biome) { PlaceDecor(d, b, root); return; }

            var rooms = d.rooms;
            // Garantili bir parşömen ve bir elit
            var pathRooms = rooms.FindAll(r => r.onPath && !r.start && !r.end);
            RoomInfo scrollRoom = pathRooms.Count > 0 ? pathRooms[R(0, pathRooms.Count)] : null;
            RoomInfo eliteRoom = pathRooms.Count > 1 ? pathRooms[R(0, pathRooms.Count)] : null;

            foreach (var r in rooms)
            {
                if (r.start) continue;

                // Düşmanlar
                int count = Mathf.RoundToInt(b.enemyDensity * (0.6f + F() * 0.8f) * (r.side ? 0.6f : 1f) + run.difficulty * 0.5f);
                if (r.end) count = Mathf.Max(count, 2);
                for (int i = 0; i < count; i++)
                {
                    var type = Util.PickWeighted(b.pool, b.weights);
                    bool elite = r == eliteRoom && i == 0 || F() < b.eliteChance + run.difficulty * 0.04f;
                    if (type == EnemyType.Flyer)
                    {
                        if (RandomAir(r, out var ap)) Game.I.RegisterLevelObject(EnemyFactory.Spawn(type, ap, run, elite).gameObject);
                    }
                    else if (RandomStand(r, out var p, 3))
                    {
                        if (r.end && Vector2.Distance(p, d.exitPos) < 3f) continue;
                        Game.I.RegisterLevelObject(EnemyFactory.Spawn(type, p + Vector2.up * 0.05f, run, elite).gameObject);
                    }
                }

                // Hazine
                if (r.side)
                {
                    float roll = F();
                    Vector2 p = FloorPoint(r, r.interior.xMin + r.interior.width / 2);
                    if (roll < 0.5f) Chest.Spawn(p, F() < 0.2f);
                    else if (roll < 0.8f) WeaponPickup.Spawn(p, new ItemInstance(WeaponLibrary.RandomDrop(F() < 0.4f), run.LootTier));
                    else ScrollPickup.Spawn(p + Vector2.up, (StatColor)R(0, 3));
                    if (F() < 0.5f && RandomStand(r, out var fp)) Pickup.SpawnFood(fp + Vector2.up);
                }
                if (r == scrollRoom && RandomStand(r, out var sp)) ScrollPickup.Spawn(sp + Vector2.up, (StatColor)R(0, 3));
                if (r.onPath && F() < 0.25f && RandomStand(r, out var cp)) Chest.Spawn(cp, false);

                // Kırılabilirler
                int breakables = R(0, 3);
                for (int i = 0; i < breakables; i++)
                    if (RandomStand(r, out var bp)) Breakable.Spawn(bp, F() < 0.5f ? "Barrel" : "Crate Small");

                // Dikenler
                if (!r.end && F() < b.spikeChance) PlaceSpikes(d, r);
            }
            PlaceDecor(d, b, root);
        }

        bool RandomAir(RoomInfo r, out Vector2 pos)
        {
            for (int t = 0; t < 30; t++)
            {
                int x = R(r.interior.xMin + 2, r.interior.xMax - 2);
                int y = R(r.interior.yMin + 4, r.interior.yMax - 2);
                if (data.Free(x, y) && data.Free(x + 1, y) && data.Free(x, y + 1)) { pos = new Vector2(x + 0.5f, y + 0.5f); return true; }
            }
            pos = Vector2.zero;
            return false;
        }

        void PlaceSpikes(LevelData d, RoomInfo r)
        {
            int y = r.interior.yMin;
            for (int t = 0; t < 10; t++)
            {
                int w = R(2, 4);
                int x = R(r.interior.xMin + 4, r.interior.xMax - w - 4);
                if (AnyReserved(r, x - 1, w + 2)) continue;
                bool ok = true;
                for (int i = x - 1; i < x + w + 1; i++) if (!d.Standable(i, y)) ok = false;
                if (!ok) continue;
                Spikes.Spawn(new Vector3(x, y), w);
                return;
            }
        }

        void PlaceDecor(LevelData d, BiomeDef b, Transform root)
        {
            var a = GameAssets.I;
            var decorRoot = new GameObject("Decor").transform;
            decorRoot.SetParent(root, false);
            Color fg = Color.Lerp(Color.white, b.groundTint, 0.5f);
            Color bgCol = Color.Lerp(b.bgTint, Color.black, 0.3f);

            for (int x = 1; x < d.w - 1; x++)
                for (int y = 1; y < d.h - 2; y++)
                {
                    // Tavandan sarkanlar
                    if (b.hangDecor.Length > 0 && d.Free(x, y) && d.Solid(x, y + 1) && d.Free(x, y - 1) && d.Free(x, y - 2) && F() < 0.07f)
                        PlaceHanging(decorRoot, b, b.hangDecor[R(0, b.hangDecor.Length)], new Vector3(x + 0.5f, y + 1f));

                    if (!d.Standable(x, y) || !d.Solid(x, y - 1)) continue;
                    float r = F();
                    if (b.bgDecor.Length > 0 && r < 0.045f && d.Free(x, y + 3) && d.Free(x, y + 4))
                    {
                        var sp = a.Sprite(b.bgDecor[R(0, b.bgDecor.Length)]);
                        if (sp != null)
                        {
                            float sc = 1f + F() * 0.6f;
                            var sr = Util.MakeSprite("BgDecor", sp, decorRoot, Util.OnGround(new Vector3(x + 0.5f, y), sp, sc), bgCol, -10, sc);
                            sr.flipX = F() < 0.5f;
                        }
                    }
                    else if (b.bigDecor.Length > 0 && r < 0.09f && d.Standable(x + 1, y) && d.Free(x, y + 2))
                    {
                        var sp = a.Sprite(b.bigDecor[R(0, b.bigDecor.Length)]);
                        if (sp != null)
                        {
                            var sr = Util.MakeSprite("Decor", sp, decorRoot, Util.OnGround(new Vector3(x + 0.5f, y), sp), fg, -2, 1f);
                            sr.flipX = F() < 0.5f;
                        }
                    }
                    else if (b.decor.Length > 0 && r < 0.3f)
                    {
                        var sp = a.Sprite(b.decor[R(0, b.decor.Length)]);
                        if (sp != null) Util.MakeSprite("Grass", sp, decorRoot, Util.OnGround(new Vector3(x + F(), y), sp), Color.Lerp(Color.white, b.groundTint, 0.6f), 2, 1f);
                    }
                }

            PlaceLamps(d, b, decorRoot);
        }

        void PlaceHanging(Transform parent, BiomeDef b, string key, Vector3 ceiling)
        {
            if (key == "#stalactite")
            {
                float w = 0.5f + F() * 0.6f, h = 0.8f + F() * 1.6f;
                var sr = Util.MakeSprite("Stalactite", RuntimeSprites.Triangle, parent, ceiling, b.groundTint * new Color(0.42f, 0.38f, 0.45f), -3, 1f);
                sr.transform.localScale = new Vector3(w, h, 1);
                sr.transform.rotation = Quaternion.Euler(0, 0, 180);
                if (F() < 0.3f) // ucunda parlayan damla
                    Util.MakeSprite("Drip", RuntimeSprites.Glow, parent, ceiling + Vector3.down * h, b.lampColor * new Color(1, 1, 1, 0.5f), -2, 0.35f).gameObject.AddComponent<Flicker>();
                return;
            }
            var sp = GameAssets.I.Sprite(key);
            if (sp == null) return;
            Util.MakeSprite("Hang", sp, parent, Util.Hanging(ceiling, sp), Color.Lerp(Color.white, b.groundTint, 0.5f), -3, 1f);
        }

        void PlaceLamps(LevelData d, BiomeDef b, Transform parent)
        {
            if (b.lamps == LampStyle.None) return;
            var a = GameAssets.I;
            foreach (var room in d.rooms)
            {
                var I = room.interior;
                for (float fx = I.xMin + 2 + F() * 3; fx < I.xMax - 2; fx += b.lampSpacing * (0.8f + F() * 0.5f))
                {
                    int x = (int)fx;
                    int fy = -1;
                    for (int y = I.yMin; y < I.yMax - 3; y++)
                        if (d.Standable(x, y) && d.Solid(x, y - 1) && d.Free(x, y + 3)) { fy = y; break; }
                    if (fy < 0) continue;
                    Vector3 feet = new Vector3(x + 0.5f, fy);
                    switch (b.lamps)
                    {
                        case LampStyle.Torch:
                        {
                            var torch = a.Sprite("Torch");
                            Vector3 p = feet + Vector3.up * 2.2f;
                            if (torch != null) Util.MakeSprite("Torch", torch, parent, p, Color.white, -1, 1f);
                            Light(parent, p + Vector3.up * 0.45f, b.lampColor, 6f, 0.95f, 2.2f);
                            break;
                        }
                        case LampStyle.RoadLamp:
                        {
                            var pillar = a.Sprite("Road Lamp Pillar");
                            var head = a.Sprite("Road Lamp Light On");
                            float top = fy;
                            if (pillar != null)
                            {
                                Util.MakeSprite("LampPillar", pillar, parent, Util.OnGround(feet, pillar), Color.Lerp(Color.white, b.groundTint, 0.4f), -4, 1f);
                                top = fy + pillar.bounds.size.y;
                            }
                            Vector3 hp = new Vector3(feet.x, top);
                            if (head != null) { Util.MakeSprite("LampHead", head, parent, Util.OnGround(hp + Vector3.down * 0.1f, head), Color.white, -3, 1f); hp += Vector3.up * head.bounds.size.y * 0.5f; }
                            Light(parent, hp, b.lampColor, 7.5f, 1.15f, 2.6f);
                            break;
                        }
                        case LampStyle.Crystal:
                        {
                            int n = R(1, 4);
                            for (int i = 0; i < n; i++)
                            {
                                float sc = i == 0 ? 1.2f + F() * 0.6f : 0.6f + F() * 0.4f;
                                var c = Util.MakeSprite("Crystal", RuntimeSprites.Crystal, parent, feet + new Vector3((i == 0 ? 0 : (i == 1 ? -0.45f : 0.45f)), -0.05f), Color.Lerp(b.lampColor, Color.white, 0.25f), -1 + (i == 0 ? 1 : 0), sc);
                                c.transform.rotation = Quaternion.Euler(0, 0, i == 0 ? R(-8, 9) : (i == 1 ? 22 : -22));
                            }
                            Color col = F() < 0.35f ? new Color(0.9f, 0.45f, 1f) : b.lampColor;
                            Light(parent, feet + Vector3.up * 0.9f, col, 6.5f, 1.2f, 2.4f);
                            break;
                        }
                        case LampStyle.FireBowl:
                        {
                            var bowl = a.Sprite("Fire Bowl");
                            float h = 1f;
                            if (bowl != null) { Util.MakeSprite("FireBowl", bowl, parent, Util.OnGround(feet, bowl), Color.white, -1, 1f); h = bowl.bounds.size.y; }
                            var flame = Util.MakeSprite("Flame", RuntimeSprites.Glow, parent, feet + Vector3.up * (h + 0.2f), new Color(1f, 0.55f, 0.15f, 0.9f), 0, 0.9f);
                            flame.gameObject.AddComponent<Flicker>();
                            Light(parent, feet + Vector3.up * (h + 0.4f), b.lampColor, 7f, 1.1f, 2.6f);
                            break;
                        }
                    }
                }
            }
        }

        static void Light(Transform parent, Vector3 p, Color c, float radius, float intensity, float glowSize)
        {
            Util.MakeSprite("LampGlow", RuntimeSprites.Glow, parent, p, new Color(c.r, c.g, c.b, 0.32f), -1, glowSize).gameObject.AddComponent<Flicker>();
            Game.I.SpawnPointLight(p, c, radius, intensity, parent);
        }
    }

    public class Flicker : MonoBehaviour
    {
        SpriteRenderer sr; Color c; float seed;
        void Start() { sr = GetComponent<SpriteRenderer>(); c = sr.color; seed = Random.value * 10f; }
        void Update()
        {
            float k = 0.8f + Mathf.PerlinNoise(seed, Time.time * 6f) * 0.4f;
            sr.color = new Color(c.r, c.g, c.b, c.a * k);
        }
    }
}
