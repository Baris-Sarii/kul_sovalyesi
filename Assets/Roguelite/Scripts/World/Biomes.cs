using System.Collections.Generic;
using UnityEngine;

namespace Rogue
{
    public enum StageKind { Hub, Biome, Boss }
    public enum AmbientKind { None, Leaves, Fireflies, Dust, Embers, Spores, Rain }
    public enum LampStyle { None, Torch, RoadLamp, Crystal, FireBowl }

    public class BiomeDef
    {
        public string name, subtitle, music, blurb;
        public StageKind kind = StageKind.Biome;
        public int gridW = 4, gridH = 2, roomW = 30, roomH = 15;
        public bool vertical;
        public Color groundTint = Color.white, bgTint = new Color(0.5f, 0.45f, 0.42f), lightColor = Color.white;
        public float lightIntensity = 1f;
        public EnemyType[] pool = { EnemyType.Grunt };
        public float[] weights = { 1 };
        public float enemyDensity = 2f;
        public float eliteChance = 0.08f;
        public float spikeChance = 0.2f;
        public string[] decor = { };       // küçük zemin süsleri (çimen, taş)
        public string[] bigDecor = { };    // büyük zemin nesneleri (varil, çalı...)
        public string[] bgDecor = { };     // arka plan silüetleri (ağaç, çadır, duvar)
        public string[] hangDecor = { };   // tavandan sarkanlar (zincir, kumaş); "#stalactite" = sarkıt
        public LampStyle lamps = LampStyle.None;
        public float lampSpacing = 8f;
        public Color lampColor = new Color(1f, 0.65f, 0.35f);
        public AmbientKind ambient = AmbientKind.None;
        public float sideRoomChance = 0.35f;
        public float roomVariance = 0.25f;  // oda boyutlarının rastgeleliği (0 = hepsi aynı)
        public bool caves;                   // duvarları organik aşındır
        public BackWall backWall = BackWall.Bricks; // arka duvar deseni
        public int extraFeatures;            // oda başına ek platform/engel
        public Color Backdrop => new Color(bgTint.r * 0.22f, bgTint.g * 0.22f, bgTint.b * 0.25f);
    }

    public static class Biomes
    {
        // ------------------------------------------------------------ 1. bölge seçenekleri
        public static readonly BiomeDef Village = new BiomeDef
        {
            name = "Çürüyen Köy", subtitle = "Lanetin ilk dokunduğu yer", music = "Forest",
            blurb = "Gün ışığı · açık alanlar · kolay başlangıç",
            gridW = 5, gridH = 2, roomW = 30, roomH = 15, roomVariance = 0.3f,
            groundTint = Color.white, bgTint = new Color(0.78f, 0.62f, 0.46f), backWall = BackWall.Planks,
            lightColor = new Color(1f, 0.96f, 0.86f), lightIntensity = 1f,
            pool = new[] { EnemyType.Grunt, EnemyType.Leaper, EnemyType.Flyer, EnemyType.Archer },
            weights = new[] { 4f, 2f, 1f, 1.2f },
            enemyDensity = 2.0f, eliteChance = 0.05f, spikeChance = 0.12f,
            decor = new[] { "Grass 01", "Grass 02", "Grass 04", "Grass 05", "Grass 06", "Flower 01", "Flower 02", "Rock 03", "Grass 07", "Grass 08" },
            bigDecor = new[] { "Bush 01", "Bush 02", "Barrel", "Hay Bale", "Gravestone 02", "Wheat 02", "Sunflower 01", "Pumpkin 01", "Stump", "Road Sign 01", "Scarecrow", "Wheelbarrow", "Wood Logs" },
            bgDecor = new[] { "Tree 01", "Tree 02", "Tree 01", "Bush 03", "Wheat 04", "Sunflower 02" },
            ambient = AmbientKind.Leaves,
        };

        public static readonly BiomeDef NightMarket = new BiomeDef
        {
            name = "Fener Çarşısı", subtitle = "Gece hiç bitmez, fenerler hiç sönmez", music = "Mystery",
            blurb = "Karanlık · sokak lambaları · bol platform",
            gridW = 5, gridH = 2, roomW = 30, roomH = 16, roomVariance = 0.2f, extraFeatures = 1,
            groundTint = new Color(0.62f, 0.66f, 0.85f), bgTint = new Color(0.55f, 0.5f, 0.72f), backWall = BackWall.Planks,
            lightColor = new Color(0.42f, 0.48f, 0.85f), lightIntensity = 0.36f,
            pool = new[] { EnemyType.Rusher, EnemyType.Grunt, EnemyType.Archer, EnemyType.Leaper, EnemyType.Flyer },
            weights = new[] { 3f, 3f, 1.5f, 1.5f, 1f },
            enemyDensity = 2.2f, eliteChance = 0.07f, spikeChance = 0.1f,
            decor = new[] { "Grass 03", "Rock 01", "Basket", "Apple", "Bread" },
            bigDecor = new[] { "Stall Table", "Crate Small", "Crate Large", "Barrel", "Grain Box", "Basket", "Gunny Bag 01", "Kettle", "Table" },
            bgDecor = new[] { "Stall Tent", "Stall Tent", "Clother Hanger Pillar 01", "Billboard", "Fence 02 Pillar" },
            hangDecor = new[] { "Cloth 01", "Cloth 02", "Cloth 03", "Cloth 05", "Hanging Bag" },
            lamps = LampStyle.RoadLamp, lampSpacing = 7f, lampColor = new Color(1f, 0.78f, 0.45f),
            ambient = AmbientKind.Fireflies,
        };

        // ------------------------------------------------------------ 2. bölge seçenekleri
        public static readonly BiomeDef Crypt = new BiomeDef
        {
            name = "Batık Mahzenler", subtitle = "Karanlıkta fısıltılar", music = "Darkness",
            blurb = "Dikey iniş · meşaleler · tuzaklar",
            gridW = 3, gridH = 4, roomW = 28, roomH = 15, vertical = true, roomVariance = 0.2f,
            groundTint = new Color(0.72f, 0.76f, 0.88f), bgTint = new Color(0.62f, 0.7f, 0.88f), backWall = BackWall.Stone,
            lightColor = new Color(0.55f, 0.63f, 0.95f), lightIntensity = 0.5f,
            pool = new[] { EnemyType.Grunt, EnemyType.Rusher, EnemyType.Caster, EnemyType.Flyer, EnemyType.Shielder },
            weights = new[] { 2f, 3f, 2f, 2f, 1f },
            enemyDensity = 2.5f, eliteChance = 0.1f, spikeChance = 0.3f,
            decor = new[] { "Rock 01", "Rock 03", "Pot 02", "Grass 03" },
            bigDecor = new[] { "Barrel", "Crate Small", "Pot 01", "Pot 03", "Gunny Bag 01", "Gravestone 01", "Gravestone 04", "Cauldron", "Bucket" },
            bgDecor = new[] { "Gravestone 03", "Statue", "Gravestone 01", "Weapon Rack" },
            hangDecor = new[] { "Chain 01", "Chain 02", "Chain 01" },
            lamps = LampStyle.Torch, lampSpacing = 8f,
            ambient = AmbientKind.Dust,
        };

        public static readonly BiomeDef CrystalCaves = new BiomeDef
        {
            name = "Kristal Oyuklar", subtitle = "Taşın kalbi hâlâ parlıyor", music = "Space Walk",
            blurb = "Zifiri karanlık · parlayan kristaller · mağara",
            gridW = 4, gridH = 3, roomW = 26, roomH = 15, roomVariance = 0.15f, caves = true,
            groundTint = new Color(0.6f, 0.6f, 0.82f), bgTint = new Color(0.36f, 0.3f, 0.56f), backWall = BackWall.Cave,
            lightColor = new Color(0.45f, 0.4f, 0.85f), lightIntensity = 0.22f,
            pool = new[] { EnemyType.Caster, EnemyType.Flyer, EnemyType.Leaper, EnemyType.Rusher, EnemyType.Shielder },
            weights = new[] { 3f, 2.5f, 2f, 1.5f, 1f },
            enemyDensity = 2.6f, eliteChance = 0.12f, spikeChance = 0.2f,
            decor = new[] { "Rock 01", "Rock 02", "Rock 03" },
            bigDecor = new[] { "Rock 02", "Stump", "Pot 03" },
            hangDecor = new[] { "#stalactite", "#stalactite", "#stalactite", "Chain 02" },
            lamps = LampStyle.Crystal, lampSpacing = 6f, lampColor = new Color(0.45f, 0.85f, 1f),
            ambient = AmbientKind.Spores,
        };

        // ------------------------------------------------------------ 3. bölge seçenekleri
        public static readonly BiomeDef Ramparts = new BiomeDef
        {
            name = "Kale Surları", subtitle = "Rüzgâr ve çelik", music = "Space Walk",
            blurb = "Gün batımı · uzun koridorlar · okçular",
            gridW = 6, gridH = 2, roomW = 30, roomH = 15, roomVariance = 0.25f,
            groundTint = new Color(1f, 0.88f, 0.78f), bgTint = new Color(0.92f, 0.66f, 0.54f), backWall = BackWall.Bricks,
            lightColor = new Color(1f, 0.78f, 0.6f), lightIntensity = 0.85f,
            pool = new[] { EnemyType.Shielder, EnemyType.Archer, EnemyType.Caster, EnemyType.Rusher, EnemyType.Flyer, EnemyType.Leaper },
            weights = new[] { 3f, 3f, 2f, 2f, 1.5f, 1f },
            enemyDensity = 3.0f, eliteChance = 0.15f, spikeChance = 0.25f,
            decor = new[] { "Rock 01", "Rock 02", "Grass 09" },
            bigDecor = new[] { "Barricade", "Barrel", "Crate Large", "Anvil", "Training Dummy", "Archert Target", "Weapon Rack" },
            bgDecor = new[] { "Brick Wall", "Banner Pillar", "Brick Wall", "Weapon Rack", "Statue" },
            hangDecor = new[] { "Banner" },
            lamps = LampStyle.FireBowl, lampSpacing = 10f, lampColor = new Color(1f, 0.6f, 0.3f),
            ambient = AmbientKind.Embers,
        };

        public static readonly BiomeDef BellTower = new BiomeDef
        {
            name = "Çan Kulesi", subtitle = "Yağmur dinmez, çan susmaz", music = "Darkness",
            blurb = "Yağmurlu gece · dikey tırmanış · zor düşmanlar",
            gridW = 2, gridH = 5, roomW = 26, roomH = 14, vertical = true, roomVariance = 0.15f, extraFeatures = 1,
            groundTint = new Color(0.78f, 0.74f, 0.9f), bgTint = new Color(0.62f, 0.56f, 0.82f), backWall = BackWall.Bricks,
            lightColor = new Color(0.6f, 0.52f, 0.9f), lightIntensity = 0.4f,
            pool = new[] { EnemyType.Shielder, EnemyType.Caster, EnemyType.Archer, EnemyType.Flyer, EnemyType.Rusher },
            weights = new[] { 2.5f, 2.5f, 2f, 2f, 1.5f },
            enemyDensity = 3.0f, eliteChance = 0.18f, spikeChance = 0.25f,
            decor = new[] { "Rock 01", "Grass 03" },
            bigDecor = new[] { "Crate Large", "Barrel", "Statue", "Anvil", "Bucket" },
            bgDecor = new[] { "Brick Wall", "Ladder 02 Pillar A", "Brick Wall" },
            hangDecor = new[] { "Chain 01", "Chain 02", "Elevator  Pully" },
            lamps = LampStyle.Torch, lampSpacing = 6f, lampColor = new Color(1f, 0.55f, 0.3f),
            ambient = AmbientKind.Rain,
        };

        public static readonly BiomeDef Throne = new BiomeDef
        {
            name = "Taht Salonu", subtitle = "Kara Şövalye bekliyor", music = "Darkness", kind = StageKind.Boss,
            gridW = 1, gridH = 1, roomW = 48, roomH = 18,
            groundTint = new Color(0.75f, 0.62f, 0.66f), bgTint = new Color(0.78f, 0.42f, 0.46f), backWall = BackWall.Stone,
            lightColor = new Color(1f, 0.45f, 0.4f), lightIntensity = 0.45f,
            bigDecor = new[] { "Statue", "Fire Bowl" },
            bgDecor = new[] { "Banner Pillar", "Statue", "Brick Wall" },
            hangDecor = new[] { "Banner", "Chain 01" },
            lamps = LampStyle.FireBowl, lampSpacing = 9f, lampColor = new Color(1f, 0.4f, 0.25f),
            ambient = AmbientKind.Embers,
        };

        public static BiomeDef Hub(int index)
        {
            return new BiomeDef
            {
                name = index == 0 ? "Başlangıç Hücresi" : "Geçit " + index,
                subtitle = index == 0 ? "Bir koşu daha..." : "Güvenli bölge: alışveriş yap, ruhlarını harca, yolunu seç",
                music = "Happy", kind = StageKind.Hub,
                gridW = 1, gridH = 1, roomW = 54, roomH = 13,
                groundTint = new Color(0.95f, 0.93f, 0.88f), bgTint = new Color(0.82f, 0.72f, 0.62f), backWall = BackWall.Bricks,
                lightColor = new Color(1f, 0.88f, 0.72f), lightIntensity = 0.6f,
                bigDecor = new[] { "Barrel", "Crate Small", "Hay Pile", "Log Bench", "Wood Logs" },
                bgDecor = new[] { "Brick Wall", "Banner Pillar" },
                hangDecor = new[] { "Chain 01" },
                lamps = LampStyle.Torch, lampSpacing = 7f,
                ambient = AmbientKind.Dust,
            };
        }

        /// <summary>Koşunun aşamaları: Hub0, Bölge1, Geçit1, Bölge2, Geçit2, Bölge3, Geçit3, Boss.</summary>
        public static readonly List<(StageKind kind, int biomeIndex)> Stages = new List<(StageKind, int)>
        {
            (StageKind.Hub, 0), (StageKind.Biome, 0), (StageKind.Hub, 1), (StageKind.Biome, 1),
            (StageKind.Hub, 2), (StageKind.Biome, 2), (StageKind.Hub, 3), (StageKind.Boss, 3)
        };

        /// <summary>Her bölge sırası için iki seçenek. Geçit kapılarında oyuncu seçer.</summary>
        public static readonly BiomeDef[][] Slots =
        {
            new[] { Village, NightMarket },
            new[] { Crypt, CrystalCaves },
            new[] { Ramparts, BellTower },
        };

        public static BiomeDef ForStage(int stage, RunState run)
        {
            var s = Stages[Mathf.Clamp(stage, 0, Stages.Count - 1)];
            switch (s.kind)
            {
                case StageKind.Hub: return Hub(s.biomeIndex);
                case StageKind.Boss: return Throne;
                default:
                    int choice = run != null && run.route[s.biomeIndex] >= 0 ? run.route[s.biomeIndex] : 0;
                    return Slots[s.biomeIndex][choice];
            }
        }
    }
}
