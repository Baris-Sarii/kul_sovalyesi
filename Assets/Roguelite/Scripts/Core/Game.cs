using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;

namespace Rogue
{
    /// <summary>
    /// Oyunun merkezi: koşu (run) akışı, aşama yükleme, oyuncu, kamera, ışık, müzik, ölüm ve zafer.
    /// Sahnede tek bir "Game" nesnesi bulunur (Roguelite > Kurulumu Çalıştır ile oluşturulur).
    /// </summary>
    public class Game : MonoBehaviour
    {
        public static Game I;

        [Header("Sahne referansları (kurulum doldurur)")]
        public GameAssets assets;
        public Camera cam;
        public Light2D globalLight;
        public GameObject pointLightTemplate;

        public RunState run;
        public int stage;
        public BiomeDef biome;
        public LevelData level;
        public bool Paused { get; private set; }
        public bool InMenu => Hud.I != null && Hud.I.MenuOpen;
        public Transform LevelRoot { get; private set; }
        public PlayerController Player => PlayerController.I;

        Tilemap ground, oneWay, background;
        TilemapCollider2D groundCol, oneWayCol;
        CompositeCollider2D groundComp, oneWayComp;
        bool loading;
        Boss boss;
        bool bossStarted;
        float minimapTimer;
        Interactable currentInteractable;
        bool runOver;

        void Awake()
        {
            I = this;
            Layers.Configure();
            Application.targetFrameRate = 120;
            if (assets == null) assets = GameAssets.I;
            if (cam == null) cam = Camera.main;
            if (cam.GetComponent<CameraRig>() == null) cam.gameObject.AddComponent<CameraRig>().cam = cam;
            if (cam.GetComponent<Ambient>() == null) cam.gameObject.AddComponent<Ambient>();
            if (globalLight == null) globalLight = FindFirstObjectByType<Light2D>();
            BuildTilemaps();
            new GameObject("HUD").AddComponent<Hud>();
            LevelRoot = new GameObject("Level").transform;
        }

        void Start()
        {
            Fx.ResetTime();
            biome = Biomes.Hub(0);
            ApplyAtmosphere(biome);
            Settings.Apply();
            if (PlayerPrefs.HasKey("rogue_set_fs")) Screen.fullScreen = PlayerPrefs.GetInt("rogue_set_fs") == 1;
            Sfx.Music("Mystery");
            Hud.I.ShowTitle();
        }

        /// <summary>Koşuyu bırakıp ana menüye dönmek için: oyuncuyu ve leveli temizler.</summary>
        public void AbandonRun()
        {
            StopAllCoroutines();
            loading = false;
            runOver = false;
            Fx.ResetTime();
            if (Player != null) Destroy(Player.gameObject);
            if (LevelRoot != null) Destroy(LevelRoot.gameObject);
            LevelRoot = new GameObject("Level").transform;
            foreach (var p in Projectile.Live.ToArray()) if (p != null) Destroy(p.gameObject);
            foreach (var e in Enemy.All.ToArray()) if (e != null) Destroy(e.gameObject);
            Hud.I.HideBoss();
            WeaponPickup.Choosing = null;
            Inputs.AttacksSuppressed = false;
            Sfx.Music("Mystery");
        }

        void BuildTilemaps()
        {
            var gridGo = new GameObject("Grid");
            gridGo.AddComponent<Grid>();

            background = MakeTilemap(gridGo.transform, "Background", -20, false, false, out _, out _);
            ground = MakeTilemap(gridGo.transform, "Ground", 0, true, false, out groundCol, out groundComp);
            oneWay = MakeTilemap(gridGo.transform, "OneWay", 1, true, true, out oneWayCol, out oneWayComp);
            ground.gameObject.layer = Layers.Ground;
            oneWay.gameObject.layer = Layers.OneWay;
        }

        Tilemap MakeTilemap(Transform parent, string name, int order, bool collide, bool effector, out TilemapCollider2D tc, out CompositeCollider2D comp)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var tm = go.AddComponent<Tilemap>();
            var tr = go.AddComponent<TilemapRenderer>();
            tr.sortingOrder = order;
            tr.mode = TilemapRenderer.Mode.Chunk;
            tc = null; comp = null;
            if (!collide) return tm;
            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Static;
            comp = go.AddComponent<CompositeCollider2D>();
            comp.geometryType = CompositeCollider2D.GeometryType.Polygons;
            tc = go.AddComponent<TilemapCollider2D>();
            tc.compositeOperation = Collider2D.CompositeOperation.Merge;
            if (effector)
            {
                var pe = go.AddComponent<PlatformEffector2D>();
                pe.useOneWay = true;
                pe.surfaceArc = 170f;
                pe.useColliderMask = false;
                comp.usedByEffector = true;
            }
            return tm;
        }

        // ================================================================== Koşu akışı

        public void NewRun()
        {
            runOver = false;
            Fx.ResetTime();
            int diff = Mathf.Clamp(Meta.MaxDifficulty, 0, 99);
            run = RunState.New(diff);
            Meta.Runs++;
            PlayerPrefs.Save();
            stage = 0;
            if (Player != null) Destroy(Player.gameObject);
            StartCoroutine(LoadStage(true));
        }

        public void NextStage()
        {
            if (loading || runOver) return;
            var current = Biomes.Stages[stage];
            if (current.kind == StageKind.Biome)
            {
                run.biome = current.biomeIndex + 1;
                Meta.BestBiome = Mathf.Max(Meta.BestBiome, run.biome);
            }
            stage++;
            if (stage >= Biomes.Stages.Count) { stage = Biomes.Stages.Count - 1; return; }
            StartCoroutine(LoadStage(false));
        }

        IEnumerator LoadStage(bool fresh)
        {
            loading = true;
            Inputs.Enabled = false;
            yield return Hud.I.Fade(1f, 0.35f);

            // Temizlik
            if (LevelRoot != null) Destroy(LevelRoot.gameObject);
            LevelRoot = new GameObject("Level").transform;
            foreach (var p in Projectile.Live.ToArray()) if (p != null) Destroy(p.gameObject);
            foreach (var e in Enemy.All.ToArray()) if (e != null) Destroy(e.gameObject);
            boss = null;
            bossStarted = false;
            yield return null;

            var s = Biomes.Stages[stage];
            if (s.kind == StageKind.Biome && run.route[s.biomeIndex] < 0) run.route[s.biomeIndex] = Random.Range(0, 2);
            biome = Biomes.ForStage(stage, run);
            var gen = new LevelGenerator();
            level = gen.Generate(biome, run.seed + stage * 7919);
            LevelGenerator.Paint(level, biome, ground, oneWay, background);
            groundCol.ProcessTilemapChanges();
            oneWayCol.ProcessTilemapChanges();
            groundComp.GenerateGeometry();
            oneWayComp.GenerateGeometry();
            Physics2D.SyncTransforms();

            // Oyuncu
            Vector3 start = level.playerStart + Vector2.up * 0.05f;
            if (Player == null)
            {
                var pc = PlayerController.Spawn(start);
                pc.maxHp = run.MaxHp;
                pc.hp = pc.maxHp;
            }
            else
            {
                Player.ResetForBiome(start);
                Player.RefreshMaxHp(run.MaxHp, false);
            }
            OnEquipmentChanged();

            gen.Populate(level, biome, run, LevelRoot);
            if (s.kind == StageKind.Hub) BuildHub(gen, s.biomeIndex);
            else if (s.kind == StageKind.Boss) BuildBoss(gen);
            else ExitDoor.Spawn(level.exitPos, "Çıkış: " + NextStageName());

            var rig = CameraRig.I;
            rig.target = Player.transform;
            rig.bounds = level.bounds;
            rig.useBounds = true;
            rig.Snap();

            ApplyAtmosphere(biome);
            Sfx.Music(biome.music);
            Hud.I.BuildMinimap(level);
            Hud.I.RefreshAll();
            run.damageTakenThisBiome = 0;

            yield return Hud.I.Fade(0f, 0.4f);
            Hud.I.Banner(biome.name, biome.subtitle + (run.difficulty > 0 ? $"   ·   Lanet {run.difficulty}" : ""));
            Inputs.Enabled = true;
            loading = false;
        }

        string NextStageName()
        {
            int n = stage + 1;
            return n < Biomes.Stages.Count ? Biomes.ForStage(n, run).name : "Son";
        }

        void BuildHub(LevelGenerator gen, int index)
        {
            var room = level.rooms[0];
            int x0 = room.interior.xMin;
            Vector2 At(int dx) => gen.FloorPoint(room, x0 + dx);

            if (index == 0)
            {
                WeaponPickup.Spawn(At(8), new ItemInstance(WeaponLibrary.Get("bow"), 0));
                WeaponPickup.Spawn(At(11), new ItemInstance(WeaponLibrary.Get("shield"), 0));
                WeaponPickup.Spawn(At(14), new ItemInstance(WeaponLibrary.Get("knives"), 0));
                Hud.I.WorldSign(At(11) + Vector2.up * 3.4f, $"Başlangıç teçhizatı: birini seç\n<size=70%>{Binds.Name(Act.Interact)}: al</size>");
                RuhAltar.Spawn(At(20));
                DifficultyStone.Spawn(At(26));
                Hud.I.WorldSign(At(32) + Vector2.up * 3.4f,
                    $"<size=70%>Hareket {Binds.Name(Act.Left)}/{Binds.Name(Act.Right)} · Zıpla {Binds.Name(Act.Jump)} (2x) · Yuvarlan {Binds.Name(Act.Roll)}\n" +
                    $"Saldırı {Binds.Name(Act.Attack1)} / {Binds.Name(Act.Attack2)} · Kalkan {Binds.Name(Act.Shield)} · Yetenek {Binds.Name(Act.Skill1)} / {Binds.Name(Act.Skill2)}\n" +
                    $"İksir {Binds.Name(Act.Flask)} · Etkileşim {Binds.Name(Act.Interact)} · Menü {Binds.Name(Act.Pause)}</size>");
            }
            else
            {
                ScrollPickup.Spawn(At(5) + Vector2.up, (StatColor)Random.Range(0, 3));
                Fountain.Spawn(At(9));
                Merchant.Spawn(At(14));
                float priceMul = 1f + 0.5f * run.biome + 0.3f * run.difficulty;
                for (int i = 0; i < 3; i++)
                {
                    var def = WeaponLibrary.RandomDrop(i == 2);
                    int tier = run.LootTier + 1;
                    WeaponPickup.Spawn(At(17 + i * 3), new ItemInstance(def, tier), Mathf.RoundToInt(def.basePrice * priceMul));
                }
                Hud.I.WorldSign(At(20) + Vector2.up * 3.6f, "Tüccar");
                RuhAltar.Spawn(At(29));
            }

            // Çıkış: sonraki aşama bir bölgeyse iki yol seçeneği sunulur
            int next = stage + 1;
            if (next < Biomes.Stages.Count && Biomes.Stages[next].kind == StageKind.Biome)
            {
                int slot = Biomes.Stages[next].biomeIndex;
                var opts = Biomes.Slots[slot];
                Hud.I.WorldSign(At(room.interior.width - 8) + Vector2.up * 4.6f, "<size=80%>Yolunu seç</size>");
                for (int i = 0; i < opts.Length; i++)
                {
                    int choice = i;
                    var o = opts[i];
                    Color glow = Color.Lerp(o.lightColor, o.lampColor, 0.5f); glow.a = 0.6f;
                    ExitDoor.Spawn(At(room.interior.width - 12 + i * 8), o.name, o.blurb, () => run.route[slot] = choice, glow);
                }
            }
            else ExitDoor.Spawn(At(room.interior.width - 4), "Devam: " + NextStageName());
        }

        void BuildBoss(LevelGenerator gen)
        {
            var room = level.rooms[0];
            var I0 = room.interior;
            // Yan platformlar
            for (int x = I0.xMin + 3; x < I0.xMin + 9; x++) level.oneWay[x, I0.yMin + 5] = true;
            for (int x = I0.xMax - 9; x < I0.xMax - 3; x++) level.oneWay[x, I0.yMin + 5] = true;
            for (int x = I0.xMin + 20; x < I0.xMin + 28; x++) level.oneWay[x, I0.yMin + 9] = true;
            LevelGenerator.Paint(level, biome, ground, oneWay, background);
            oneWayCol.ProcessTilemapChanges();
            oneWayComp.GenerateGeometry();

            boss = (Boss)EnemyFactory.Spawn(EnemyType.Boss, level.bossPos + Vector2.up * 0.1f, run, false);
            RegisterLevelObject(boss.gameObject);
            Hud.I.WorldSign(new Vector2(I0.xMin + 6, I0.yMin + 4.5f), "<size=80%>Hazırlan...</size>");
        }

        public void RegisterLevelObject(GameObject go)
        {
            if (go != null && LevelRoot != null) go.transform.SetParent(LevelRoot, true);
        }

        void ApplyAtmosphere(BiomeDef b)
        {
            if (cam != null) cam.backgroundColor = b.Backdrop;
            if (Ambient.I != null) Ambient.I.Set(b.ambient);
            if (globalLight != null)
            {
                globalLight.color = b.lightColor;
                globalLight.intensity = b.lightIntensity;
            }
        }

        public void SpawnPointLight(Vector3 pos, Color color, float radius, float intensity, Transform parent)
        {
            if (pointLightTemplate == null) return;
            var go = Instantiate(pointLightTemplate, pos, Quaternion.identity, parent);
            var l = go.GetComponent<Light2D>();
            if (l != null)
            {
                l.color = color;
                l.intensity = intensity;
                l.pointLightOuterRadius = radius;
                l.pointLightInnerRadius = radius * 0.15f;
            }
            go.SetActive(true);
        }

        // ================================================================== Döngü

        void Update()
        {
            // Menü kendi Esc/geri tuşunu yönetir; burada yalnızca oyun sırasında duraklatma menüsü açılır.
            if (Inputs.PausePressed && !loading && Player != null && !runOver && !Hud.I.MenuOpen && Hud.I.LastMenuCloseFrame < Time.frameCount - 1)
                Hud.I.OpenPause();
            if (Player == null || loading || runOver) { Hud.I.SetPrompt(null); return; }

            // Etkileşim
            if (!InMenu && !Player.dead)
            {
                currentInteractable = Interactable.Nearest((Vector2)Player.transform.position);
                Hud.I.SetPrompt(currentInteractable != null ? currentInteractable.Prompt : null);
                var choosing = WeaponPickup.Choosing;
                if (choosing != null && (currentInteractable != choosing || Player.state == PlayerController.State.Roll))
                    WeaponPickup.Choosing = choosing = null; // uzaklaştı: seçim iptal
                Inputs.AttacksSuppressed = choosing != null;
                if (choosing != null)
                {
                    bool skill = choosing.item.def.isSkill;
                    if (skill ? Inputs.RawSkill1 : Inputs.RawAttack1) { choosing.Interact(1); Inputs.BlockThisFrame(); }
                    else if (skill ? Inputs.RawSkill2 : Inputs.RawAttack2) { choosing.Interact(2); Inputs.BlockThisFrame(); }
                    else if (Inputs.InteractPressed) WeaponPickup.Choosing = null;
                    if (WeaponPickup.Choosing == null) Inputs.AttacksSuppressed = false;
                }
                else if (currentInteractable != null && Player.state != PlayerController.State.Roll && Inputs.InteractPressed)
                    currentInteractable.Interact(0);
            }
            else Hud.I.SetPrompt(null);

            // Boss tetiklenmesi
            if (boss != null && !bossStarted && Player.transform.position.x > level.rooms[0].interior.xMin + 11)
            {
                bossStarted = true;
                boss.BeginFight();
                Hud.I.ShowBoss(boss);
                Hud.I.Banner(boss.displayName, "Taht Salonunun Bekçisi");
                Sfx.Music("Darkness");
            }

            // Düşme güvenliği
            if (Player.transform.position.y < -5f && !Player.dead)
            {
                Player.TakeDamage(new DamageInfo { amount = 15, sourcePos = Player.transform.position, team = Team.Enemy, unblockable = true });
                Player.ResetForBiome(level.playerStart + Vector2.up * 0.1f);
            }

            minimapTimer -= Time.unscaledDeltaTime;
            if (minimapTimer <= 0)
            {
                minimapTimer = 0.12f;
                Hud.I.UpdateMinimap(Player.transform.position);
            }
        }

        public void SetPaused(bool paused)
        {
            Paused = paused;
            Time.timeScale = paused ? 0f : 1f;
            Inputs.Enabled = !paused && !loading;
        }

        // ================================================================== Olaylar

        public void OnEquipmentChanged()
        {
            if (Player == null) return;
            Player.anim.ShowPart("shield", true); // kalkan her zaman var (Kalkan tuşu)
            if (Player.held != null) Player.held.Sync(run.weapons);
            if (Hud.I != null) Hud.I.RefreshAll();
        }

        public void OnStatsChanged(bool heal)
        {
            if (Player != null) Player.RefreshMaxHp(run.MaxHp, heal);
            if (Hud.I != null) Hud.I.RefreshAll();
        }

        public void OnEnemyKilled(Enemy e)
        {
            run.kills++;
        }

        public void OnPlayerDeath()
        {
            if (runOver) return;
            runOver = true;
            StartCoroutine(DeathRoutine());
        }

        IEnumerator DeathRoutine()
        {
            Inputs.Enabled = false;
            Sfx.Music("Darkness");
            yield return new WaitForSecondsRealtime(2f);
            Hud.I.ShowDeath();
        }

        public void OnBossKilled()
        {
            StartCoroutine(VictoryRoutine());
        }

        IEnumerator VictoryRoutine()
        {
            Hud.I.HideBoss();
            yield return new WaitForSeconds(1.5f);
            Sfx.Play("victory", 0.9f);
            Hud.I.Banner("ZAFER", "Kara Şövalye düştü");
            run.won = true;
            Meta.Wins++;
            Meta.MaxDifficulty = Mathf.Max(Meta.MaxDifficulty, run.difficulty + 1);
            Meta.BestBiome = Mathf.Max(Meta.BestBiome, 4);
            PlayerPrefs.Save();
            yield return new WaitForSeconds(3.5f);
            runOver = true;
            Inputs.Enabled = false;
            Hud.I.ShowVictory();
        }
    }
}
