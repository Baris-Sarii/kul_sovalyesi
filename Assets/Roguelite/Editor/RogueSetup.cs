using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;

namespace Rogue.EditorTools
{
    /// <summary>
    /// Tek tıkla kurulum: Roguelite > Kurulumu Çalıştır.
    /// - Katman isimlerini ekler
    /// - Karakterler için geçişsiz animator controller'lar üretir
    /// - Resources/RogueAssets.asset'i tile/sprite/ses/efekt referanslarıyla doldurur
    /// - Assets/Roguelite/Scenes/RogueScene.unity sahnesini kurar ve build listesinin başına ekler
    /// </summary>
    [InitializeOnLoad]
    public static class RogueSetup
    {
        const string Root = "Assets/Roguelite";
        const string AssetPath = Root + "/Resources/RogueAssets.asset";
        const string ScenePath = Root + "/Scenes/RogueScene.unity";
        const string ArmyAnim = "Assets/Miniature Army 2D V.1/Animation";
        const string ArmyPrefab = "Assets/Miniature Army 2D V.1/Prefab";
        const string Cainos = "Assets/Cainos/Pixel Art Platformer - Village Props";

        static RogueSetup()
        {
            EditorApplication.delayCall += () =>
            {
                if (Application.isBatchMode) return;
                if (!File.Exists(AssetPath) || !File.Exists(ScenePath))
                {
                    Debug.Log("[Roguelite] Kurulum bulunamadı, otomatik çalıştırılıyor...");
                    Run();
                }
            };
        }

        [MenuItem("Roguelite/Kurulumu Çalıştır (asset + sahne)")]
        public static void Run()
        {
            EnsureFolders();
            EnsureLayers();
            var controllers = BuildControllers();
            var mat = BuildFlashMaterial();
            var assets = BuildGameAssets(controllers, mat);
            BuildScene(assets);
            AssetDatabase.SaveAssets();
            Debug.Log("[Roguelite] Kurulum tamamlandı. Sahne: " + ScenePath);
        }

        [MenuItem("Roguelite/Sadece Asset Referanslarını Yenile")]
        public static void RefreshAssetsOnly()
        {
            EnsureFolders();
            var controllers = BuildControllers();
            var mat = BuildFlashMaterial();
            BuildGameAssets(controllers, mat);
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Roguelite/Kalıcı İlerlemeyi Sıfırla")]
        public static void ResetProgress()
        {
            Meta.ResetAll();
            Debug.Log("[Roguelite] Kalıcı ilerleme sıfırlandı.");
        }

        public static void RunBatch()
        {
            Run();
            EditorApplication.Exit(0);
        }

        [MenuItem("Roguelite/Windows Build Al")]
        public static void BuildWindows()
        {
            var opts = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = "Builds/KulSovalyesi/KulSovalyesi.exe",
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(opts);
            Debug.Log("[Roguelite] Build: " + report.summary.result + " -> " + opts.locationPathName + " (" + report.summary.totalErrors + " hata)");
            if (Application.isBatchMode) EditorApplication.Exit(report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded ? 0 : 1);
        }

        static void EnsureFolders()
        {
            foreach (var f in new[] { "Resources", "Generated", "Scenes" })
                if (!AssetDatabase.IsValidFolder(Root + "/" + f)) AssetDatabase.CreateFolder(Root, f);
        }

        static void EnsureLayers()
        {
            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tagManager.FindProperty("layers");
            var names = new Dictionary<int, string>
            {
                { Layers.Ground, "R_Ground" }, { Layers.OneWay, "R_OneWay" }, { Layers.Player, "R_Player" },
                { Layers.Enemy, "R_Enemy" }, { Layers.Pickup, "R_Pickup" }, { Layers.Projectile, "R_Projectile" },
            };
            foreach (var kv in names)
            {
                var p = layers.GetArrayElementAtIndex(kv.Key);
                if (string.IsNullOrEmpty(p.stringValue)) p.stringValue = kv.Value;
            }
            tagManager.ApplyModifiedPropertiesWithoutUndo();
        }

        static Dictionary<string, AnimatorController> BuildControllers()
        {
            var result = new Dictionary<string, AnimatorController>();
            foreach (var name in new[] { "Knight", "Soldier", "Priest", "Peasant", "Merchant", "Thief" })
            {
                string folder = ArmyAnim + "/" + name;
                var clips = AssetDatabase.FindAssets("t:AnimationClip", new[] { folder })
                    .Select(g => AssetDatabase.LoadAssetAtPath<AnimationClip>(AssetDatabase.GUIDToAssetPath(g)))
                    .Where(c => c != null).ToList();
                if (clips.Count == 0) { Debug.LogWarning("[Roguelite] Klip bulunamadı: " + folder); continue; }

                string path = Root + "/Generated/" + name + ".controller";
                AssetDatabase.DeleteAsset(path);
                var ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
                var sm = ctrl.layers[0].stateMachine;
                AnimatorState idle = null;
                foreach (var clip in clips)
                {
                    var st = sm.AddState(clip.name);
                    st.motion = clip;
                    st.writeDefaultValues = true;
                    if (clip.name == "idle") idle = st;
                }
                if (idle != null) sm.defaultState = idle;
                result[name] = ctrl;
            }
            return result;
        }

        static Material BuildFlashMaterial()
        {
            string path = Root + "/Generated/SpriteFlash.mat";
            var shader = Shader.Find("Roguelite/SpriteFlash");
            if (shader == null) { Debug.LogError("[Roguelite] SpriteFlash shader bulunamadı"); return null; }
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = shader;
            return mat;
        }

        static T Load<T>(string path) where T : Object
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (a == null) Debug.LogWarning("[Roguelite] Bulunamadı: " + path);
            return a;
        }

        static GameAssets BuildGameAssets(Dictionary<string, AnimatorController> controllers, Material flash)
        {
            var a = AssetDatabase.LoadAssetAtPath<GameAssets>(AssetPath);
            if (a == null)
            {
                a = ScriptableObject.CreateInstance<GameAssets>();
                AssetDatabase.CreateAsset(a, AssetPath);
            }

            a.characters.Clear();
            foreach (var kv in controllers)
                a.characters.Add(new CharacterArt { id = kv.Key, prefab = Load<GameObject>(ArmyPrefab + "/" + kv.Key + ".prefab"), controller = kv.Value });

            string tileDir = Cainos + "/Tileset Palette/TP Ground/TX Tileset Ground_";
            a.groundTiles = new TileBase[9];
            for (int i = 0; i < 9; i++) a.groundTiles[i] = Load<TileBase>(tileDir + i + ".asset");
            a.oneWayTiles = new[] { Load<TileBase>(tileDir + "108.asset"), Load<TileBase>(tileDir + "109.asset"), Load<TileBase>(tileDir + "110.asset") };

            a.sprites = AssetDatabase.LoadAllAssetsAtPath(Cainos + "/Texture/TX Village Props.png").OfType<Sprite>().ToList();

            // Karakter prefablarındaki parça sprite'ları (silah ikonları için): anahtar "Prefab/ParçaAdı"
            a.extraKeys = new List<string>(); a.extraSprites = new List<Sprite>();
            foreach (var ch in a.characters)
            {
                if (ch.prefab == null) continue;
                foreach (var sr in ch.prefab.GetComponentsInChildren<SpriteRenderer>(true))
                    if (sr.sprite != null) { a.extraKeys.Add(ch.id + "/" + sr.gameObject.name); a.extraSprites.Add(sr.sprite); }
            }
            // Karakter sayfasındaki tüm parçalar (boss'un özel zırhı/silahı için): anahtar "army/parça-adı"
            foreach (var sp in AssetDatabase.LoadAllAssetsAtPath("Assets/Miniature Army 2D V.1/Sprite/miniature-army1024x768.png").OfType<Sprite>())
            { a.extraKeys.Add("army/" + sp.name); a.extraSprites.Add(sp); }

            var coin = Load<GameObject>("Assets/1A_Game_Time/Prefabler/Coin.prefab");
            a.coinSprite = coin != null ? coin.GetComponent<SpriteRenderer>()?.sprite : null;
            var heart = Load<GameObject>("Assets/1A_Game_Time/Prefabler/Heart.prefab");
            a.heartSprite = heart != null ? heart.GetComponent<SpriteRenderer>()?.sprite : null;

            a.sounds = new List<AudioClip>();
            foreach (var dir in new[] { "Assets/1A_Game_Time/ResourceItems/Gorseller/Sesler/Sesler", "Assets/Casual Game Sounds U6/CasualGameSounds" })
                a.sounds.AddRange(AssetDatabase.FindAssets("t:AudioClip", new[] { dir })
                    .Select(g => AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(g))).Where(c => c != null));
            a.music = AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Casual & Relaxing Game Music" })
                .Select(g => AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(g))).Where(c => c != null).ToList();

            a.bloodEffect = Load<GameObject>("Assets/1A_Game_Time/Prefabler/BloodEffect.prefab");
            a.enemyBloodEffect = Load<GameObject>("Assets/1A_Game_Time/Prefabler/EnemyBloodEffect.prefab");
            a.coinEffect = Load<GameObject>("Assets/1A_Game_Time/Prefabler/CoinCollectEffect.prefab");
            a.flashMaterial = flash;

            EditorUtility.SetDirty(a);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Roguelite] RogueAssets: {a.characters.Count} karakter, {a.sprites.Count} sprite, {a.sounds.Count} ses, {a.music.Count} müzik");
            return a;
        }

        static void BuildScene(GameAssets assets)
        {
            if (!File.Exists(ScenePath))
            {
                const string template = "Assets/Settings/Scenes/URP2DSceneTemplate.unity";
                if (!AssetDatabase.CopyAsset(template, ScenePath))
                {
                    var s = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
                    EditorSceneManager.SaveScene(s, ScenePath);
                }
            }
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            Camera cam = Object.FindFirstObjectByType<Camera>();
            if (cam == null)
            {
                cam = new GameObject("Main Camera").AddComponent<Camera>();
                cam.tag = "MainCamera";
            }
            cam.orthographic = true;
            cam.orthographicSize = 7.2f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.1f, 0.1f, 0.14f);
            cam.transform.position = new Vector3(0, 0, -10);
            if (cam.GetComponent<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();

            Light2D global = Object.FindObjectsByType<Light2D>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .FirstOrDefault(l => l.lightType == Light2D.LightType.Global);
            if (global == null) Debug.LogWarning("[Roguelite] Global Light 2D bulunamadı; ışık renkleri uygulanmayacak.");

            var old = GameObject.Find("PointLightTemplate");
            if (old != null) Object.DestroyImmediate(old);
            GameObject pointTemplate = null;
            if (global != null)
            {
                global.gameObject.SetActive(false);
                pointTemplate = Object.Instantiate(global.gameObject);
                pointTemplate.SetActive(false);
                global.gameObject.SetActive(true);
                pointTemplate.name = "PointLightTemplate";
                var so = new SerializedObject(pointTemplate.GetComponent<Light2D>());
                so.FindProperty("m_LightType").intValue = (int)Light2D.LightType.Point;
                var outer = so.FindProperty("m_PointLightOuterRadius"); if (outer != null) outer.floatValue = 5f;
                var inner = so.FindProperty("m_PointLightInnerRadius"); if (inner != null) inner.floatValue = 0.5f;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            var gameGo = GameObject.Find("Game") ?? new GameObject("Game");
            var game = gameGo.GetComponent<Game>() ?? gameGo.AddComponent<Game>();
            game.assets = assets;
            game.cam = cam;
            game.globalLight = global;
            game.pointLightTemplate = pointTemplate;
            EditorUtility.SetDirty(game);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            var list = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).ToList();
            list.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
