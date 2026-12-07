using System.Collections;
using System.IO;
using UnityEngine;

namespace Rogue
{
    /// <summary>
    /// Otomatik duman testi. Sadece "-rogueSmoke &lt;klasör&gt;" komut satırı argümanıyla çalışır; normal oyunda devre dışıdır.
    /// Her aşamayı yükler, oyuncuyu düşmanların yanına ışınlayıp saldırtır, ekran görüntüsü alır ve hataları sayar.
    /// </summary>
    public class SmokeTest : MonoBehaviour
    {
        string outDir;
        int errors, warnings;
        StreamWriter log;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
                if (args[i] == "-rogueSmoke" && i + 1 < args.Length)
                {
                    var go = new GameObject("[SmokeTest]");
                    var s = go.AddComponent<SmokeTest>();
                    s.outDir = args[i + 1];
                    DontDestroyOnLoad(go);
                }
        }

        void Start()
        {
            Directory.CreateDirectory(outDir);
            log = new StreamWriter(Path.Combine(outDir, "smoke.txt")) { AutoFlush = true };
            Application.logMessageReceived += OnLog;
            StartCoroutine(Run());
        }

        void OnLog(string msg, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            {
                errors++;
                log.WriteLine($"[{type}] {msg}\n{stack}");
            }
            else if (type == LogType.Warning) warnings++;
        }

        void Shot(string name)
        {
            string p = Path.Combine(outDir, name + ".png");
            ScreenCapture.CaptureScreenshot(p);
            log.WriteLine("shot " + p);
        }

        IEnumerator Run()
        {
            yield return new WaitForSecondsRealtime(1.5f);
            Shot("00_title");
            yield return new WaitForSecondsRealtime(0.3f);
            Hud.I.SendMessage("Close", SendMessageOptions.DontRequireReceiver);
            Game.I.NewRun();
            yield return new WaitForSecondsRealtime(2.5f);
            var run = Game.I.run;
            run.weapons[1] = new ItemInstance(WeaponLibrary.Get("bow"), 1);
            run.skills[0] = new ItemInstance(WeaponLibrary.Get("bomb"), 0);
            run.skills[1] = new ItemInstance(WeaponLibrary.Get("knives"), 0);
            Game.I.OnEquipmentChanged();
            Shot("01_hub_start");
            log.WriteLine($"stage 0 ok, rooms={Game.I.level.rooms.Count}");

            // Menü ekranları
            run.ruh = 60;
            Hud.I.OpenAltar();
            yield return new WaitForSecondsRealtime(0.5f);
            Shot("01_m_altar");
            yield return new WaitForSecondsRealtime(0.3f);
            Hud.I.OpenPause();
            yield return new WaitForSecondsRealtime(0.5f);
            Shot("01_m_pause");
            yield return new WaitForSecondsRealtime(0.3f);
            Hud.I.ShowSettings(Hud.I.OpenPause);
            yield return new WaitForSecondsRealtime(0.5f);
            Shot("01_m_settings");
            yield return new WaitForSecondsRealtime(0.3f);
            Hud.I.ShowControls(Hud.I.OpenPause);
            yield return new WaitForSecondsRealtime(0.5f);
            Shot("01_m_controls");
            yield return new WaitForSecondsRealtime(0.3f);
            Hud.I.SendMessage("Close", SendMessageOptions.DontRequireReceiver);
            yield return new WaitForSecondsRealtime(0.3f);

            // Rota: -rogueRoute N ile tüm bölge seçimleri sabitlenir
            var cli = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < cli.Length - 1; i++)
                if (cli[i] == "-rogueRoute" && int.TryParse(cli[i + 1], out int rr))
                    for (int k = 0; k < run.route.Length; k++) run.route[k] = rr;

            string[] weapons = { "sword", "spear", "daggers", "hammer", "firestaff", "shield" };
            for (int stage = 1; stage < Biomes.Stages.Count; stage++)
            {
                Game.I.NextStage();
                yield return new WaitForSecondsRealtime(2.2f);
                var pc = PlayerController.I;
                pc.SetInvulnerable(9999f);
                run.weapons[0] = new ItemInstance(WeaponLibrary.Get(weapons[stage % weapons.Length]), stage / 2);
                Game.I.OnEquipmentChanged();
                var lvl = Game.I.level;
                log.WriteLine($"stage {stage} '{Game.I.biome.name}' size={lvl.w}x{lvl.h} rooms={lvl.rooms.Count} enemies={Enemy.All.Count} interactables={Interactable.All.Count}");
                Shot($"{stage:00}_a_{Game.I.biome.kind}");

                if (Game.I.biome.kind == StageKind.Boss)
                {
                    pc.transform.position = lvl.playerStart + new Vector2(10f, 0.2f);
                    yield return new WaitForSecondsRealtime(1.5f);
                }

                // En yakın düşmana ışınlan ve savaş
                Enemy target = null; float best = float.MaxValue;
                foreach (var e in Enemy.All)
                {
                    if (e == null || e.dead) continue;
                    float d = Vector2.Distance(e.transform.position, pc.transform.position);
                    if (d < best) { best = d; target = e; }
                }
                if (target != null)
                {
                    pc.transform.position = target.transform.position + new Vector3(target.type == EnemyType.Boss ? -3f : -1.4f, 0.3f);
                    pc.rb.linearVelocity = Vector2.zero;
                    pc.SetFacing(1);
                    float t = 0;
                    bool shot = false, shot2 = false;
                    while (t < 4f)
                    {
                        t += Time.unscaledDeltaTime;
                        if (target != null && !target.dead) pc.SetFacing(target.transform.position.x > pc.transform.position.x ? 1 : -1);
                        pc.combat.ForceAttack(t > 2.5f ? 1 : 0);
                        if (t > 1.2f && t < 1.3f) pc.combat.ForceSkill(0);
                        if (!shot && t > 0.9f) { Shot($"{stage:00}_b_combat"); shot = true; }
                        if (!shot2 && t > 3.0f) { Shot($"{stage:00}_b_slot2"); shot2 = true; }
                        yield return null;
                    }
                    log.WriteLine($"  fought {target.displayName}: hp {(target != null ? target.hp : 0):0}/{(target != null ? target.maxHp : 0):0} dead={(target == null || target.dead)} kills={run.kills} gold={run.gold}");
                }
                // Rastgele bir odaya ışınlanıp genel görünümü kaydet
                if (lvl.rooms.Count > 2)
                {
                    var room = lvl.rooms[lvl.rooms.Count / 2];
                    pc.transform.position = new Vector3(room.interior.center.x, room.interior.yMin + 0.2f);
                    pc.rb.linearVelocity = Vector2.zero;
                    yield return new WaitForSecondsRealtime(0.8f);
                }
                Shot($"{stage:00}_c_after");
                yield return new WaitForSecondsRealtime(0.5f);
            }

            // Ölüm ekranı
            var p = PlayerController.I;
            p.SendMessage("ClearInvuln", SendMessageOptions.DontRequireReceiver);
            p.TakeDamage(new DamageInfo { amount = 99999, unblockable = true, team = Team.Enemy, sourcePos = p.transform.position });
            yield return new WaitForSecondsRealtime(3f);
            Shot("99_death");
            yield return new WaitForSecondsRealtime(0.5f);
            log.WriteLine($"DONE errors={errors} warnings={warnings}");
            log.Close();
            Application.Quit();
        }
    }
}
