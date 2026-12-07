using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Rogue
{
    /// <summary>Ses efektleri ve müzik. Anahtar isimleri tek yerden dosya adlarına eşlenir.</summary>
    public static class Sfx
    {
        static readonly Dictionary<string, string> map = new Dictionary<string, string>
        {
            { "swing", "Attack" },
            { "swingHeavy", "DM-CGS-09" },
            { "hit", "DM-CGS-28" },
            { "crit", "DM-CGS-45" },
            { "hurt", "Damage" },
            { "jump", "Jump2" },
            { "roll", "DM-CGS-03" },
            { "gold", "CollectCoin3" },
            { "heal", "CollectHeart" },
            { "pickup", "DM-CGS-20" },
            { "door", "DM-CGS-17" },
            { "buy", "DM-CGS-33" },
            { "explode", "DM-CGS-40" },
            { "parry", "DM-CGS-47" },
            { "block", "DM-CGS-13" },
            { "enemyDie", "DM-CGS-49" },
            { "levelup", "DM-CGS-36" },
            { "shoot", "DM-CGS-08" },
            { "telegraph", "DM-CGS-22" },
            { "land", "DM-CGS-05" },
            { "chest", "DM-CGS-38" },
            { "victory", "Victory" },
            { "denied", "DM-CGS-15" },
        };

        static AudioSource[] pool;
        static int next;
        static AudioSource musicA, musicB;
        static bool musicOnA = true;
        public static float sfxVolume = 0.7f;
        public static float musicVolume = 0.45f;
        static Coroutine fadeRoutine;

        static void Ensure()
        {
            if (pool != null && pool[0] != null) return;
            var go = new GameObject("[Audio]");
            Object.DontDestroyOnLoad(go);
            pool = new AudioSource[16];
            for (int i = 0; i < pool.Length; i++)
            {
                pool[i] = go.AddComponent<AudioSource>();
                pool[i].playOnAwake = false;
            }
            musicA = go.AddComponent<AudioSource>();
            musicB = go.AddComponent<AudioSource>();
            musicA.loop = musicB.loop = true;
            musicA.playOnAwake = musicB.playOnAwake = false;
        }

        public static void Play(string key, float volume = 1f, float pitchVar = 0.08f, float pitch = 1f)
        {
            if (GameAssets.I == null) return;
            Ensure();
            string file = map.TryGetValue(key, out var f) ? f : key;
            var clip = GameAssets.I.Sound(file);
            if (clip == null) return;
            var src = pool[next];
            next = (next + 1) % pool.Length;
            src.pitch = pitch + Random.Range(-pitchVar, pitchVar);
            src.volume = volume * sfxVolume;
            src.clip = clip;
            src.Play();
        }

        public static void Music(string clipName)
        {
            if (GameAssets.I == null || Game.I == null) return;
            Ensure();
            var clip = GameAssets.I.Sound(clipName);
            var from = musicOnA ? musicA : musicB;
            var to = musicOnA ? musicB : musicA;
            if (from.clip == clip && from.isPlaying) return;
            musicOnA = !musicOnA;
            to.clip = clip;
            to.volume = 0;
            if (clip != null) to.Play();
            if (fadeRoutine != null) Game.I.StopCoroutine(fadeRoutine);
            fadeRoutine = Game.I.StartCoroutine(Fade(from, to));
        }

        static IEnumerator Fade(AudioSource from, AudioSource to)
        {
            float t = 0;
            float startFrom = from.volume;
            while (t < 1.2f)
            {
                t += Time.unscaledDeltaTime;
                float k = t / 1.2f;
                from.volume = Mathf.Lerp(startFrom, 0, k);
                to.volume = Mathf.Lerp(0, musicVolume, k);
                yield return null;
            }
            from.Stop();
            to.volume = musicVolume;
        }

        public static void SetMusicVolume(float v)
        {
            musicVolume = v;
            Ensure();
            var cur = musicOnA ? musicA : musicB;
            cur.volume = v;
        }
    }

    /// <summary>Vuruş hissi: hit-stop, sarsıntı, beyaz parlama, hasar sayıları, partiküller.</summary>
    public static class Fx
    {
        static float hitStopUntil;
        static bool hitStopRunning;

        public static void HitStop(float duration)
        {
            if (Game.I == null || duration <= 0) return;
            hitStopUntil = Mathf.Max(hitStopUntil, Time.unscaledTime + duration);
            if (!hitStopRunning) Game.I.StartCoroutine(HitStopRoutine());
        }

        static IEnumerator HitStopRoutine()
        {
            hitStopRunning = true;
            while (Time.unscaledTime < hitStopUntil)
            {
                if (!Game.I.Paused) Time.timeScale = 0.03f;
                yield return null;
            }
            if (!Game.I.Paused) Time.timeScale = 1f;
            hitStopRunning = false;
        }

        public static void ResetTime()
        {
            hitStopUntil = 0;
            Time.timeScale = 1f;
        }

        public static void Shake(float trauma)
        {
            if (CameraRig.I != null) CameraRig.I.AddTrauma(trauma);
        }

        public static void Flash(GameObject root, Color color, float duration = 0.08f)
        {
            if (root == null) return;
            var f = root.GetComponent<FlashFx>();
            if (f == null) f = root.AddComponent<FlashFx>();
            f.Flash(color, duration);
        }

        public static void DamageNumber(Vector3 pos, float amount, bool crit, Color? color = null)
        {
            if (!Settings.DamageNumbers) return;
            var go = new GameObject("DmgNum");
            go.transform.position = pos + new Vector3(Random.Range(-0.3f, 0.3f), 0.3f, 0);
            var tmp = go.AddComponent<TextMeshPro>();
            tmp.text = crit ? Mathf.RoundToInt(amount) + "!" : Mathf.RoundToInt(amount).ToString();
            tmp.fontSize = crit ? 7.5f : 5f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = color ?? (crit ? new Color(1f, 0.85f, 0.2f) : Color.white);
            tmp.fontStyle = FontStyles.Bold;
            tmp.outlineWidth = 0.25f;
            tmp.outlineColor = new Color32(0, 0, 0, 255);
            tmp.sortingOrder = 200;
            go.AddComponent<FloatingText>().Init(crit ? 1.6f : 1.1f, crit);
        }

        public static void Text(Vector3 pos, string text, Color color, float size = 4f, float life = 1.2f)
        {
            var go = new GameObject("FxText");
            go.transform.position = pos;
            var tmp = go.AddComponent<TextMeshPro>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = color;
            tmp.fontStyle = FontStyles.Bold;
            tmp.outlineWidth = 0.25f;
            tmp.outlineColor = new Color32(0, 0, 0, 255);
            tmp.sortingOrder = 200;
            go.AddComponent<FloatingText>().Init(life, false);
        }

        public static void Burst(GameObject prefab, Vector3 pos, float life = 2f)
        {
            if (prefab == null) return;
            var go = Object.Instantiate(prefab, pos, Quaternion.identity);
            Object.Destroy(go, life);
        }

        public static void Debris(Vector3 pos, Color color, int count, float speed = 6f, float size = 0.12f, float life = 0.6f)
        {
            for (int i = 0; i < count; i++)
            {
                var sr = Util.MakeSprite("Debris", RuntimeSprites.Square, null, pos, color, 150, size * Random.Range(0.6f, 1.4f));
                Vector2 v = Random.insideUnitCircle.normalized * speed * Random.Range(0.4f, 1f) + Vector2.up * speed * 0.4f;
                sr.gameObject.AddComponent<DebrisParticle>().Init(v, life * Random.Range(0.7f, 1.2f));
            }
        }

        public static void Slash(Vector3 pos, int facing, float scale, Color color, float angle = 0f, float life = 0.13f)
        {
            var sr = Util.MakeSprite("Slash", RuntimeSprites.Crescent, null, pos, color, 120);
            sr.transform.localScale = new Vector3(scale * facing, scale, 1);
            sr.transform.rotation = Quaternion.Euler(0, 0, angle * facing);
            sr.gameObject.AddComponent<FadeScale>().Init(life, 1.15f);
        }

        public static void Ring(Vector3 pos, float radius, Color color, float life = 0.3f)
        {
            var sr = Util.MakeSprite("Ring", RuntimeSprites.Ring, null, pos, color, 120, radius * 0.4f);
            sr.gameObject.AddComponent<FadeScale>().Init(life, 2.5f);
        }

        public static void Glow(Vector3 pos, float radius, Color color, float life = 0.25f)
        {
            var sr = Util.MakeSprite("Glow", RuntimeSprites.Glow, null, pos, color, 119, radius);
            sr.gameObject.AddComponent<FadeScale>().Init(life, 1.4f);
        }
    }

    public class FloatingText : MonoBehaviour
    {
        float life, t;
        TextMeshPro tmp;
        Vector3 vel;
        bool pop;

        public void Init(float life, bool pop)
        {
            this.life = life;
            this.pop = pop;
            tmp = GetComponent<TextMeshPro>();
            vel = new Vector3(Random.Range(-0.6f, 0.6f), 3.2f, 0);
        }

        void Update()
        {
            t += Time.unscaledDeltaTime;
            vel.y -= 6f * Time.unscaledDeltaTime;
            transform.position += vel * Time.unscaledDeltaTime;
            float s = pop ? 1f + Mathf.Max(0, 0.6f - t * 3f) : 1f;
            transform.localScale = Vector3.one * s;
            if (tmp != null)
            {
                var c = tmp.color;
                c.a = Mathf.Clamp01((life - t) / (life * 0.4f));
                tmp.color = c;
            }
            if (t >= life) Destroy(gameObject);
        }
    }

    public class DebrisParticle : MonoBehaviour
    {
        Vector2 v; float life, t; SpriteRenderer sr; Color c0;
        public void Init(Vector2 velocity, float life) { v = velocity; this.life = life; sr = GetComponent<SpriteRenderer>(); c0 = sr.color; }
        void Update()
        {
            t += Time.deltaTime;
            v.y -= 25f * Time.deltaTime;
            transform.position += (Vector3)(v * Time.deltaTime);
            transform.Rotate(0, 0, 400 * Time.deltaTime);
            c0.a = 1f - t / life; sr.color = c0;
            if (t >= life) Destroy(gameObject);
        }
    }

    public class FadeScale : MonoBehaviour
    {
        float life, t, grow; SpriteRenderer sr; Color c0; Vector3 s0;
        public void Init(float life, float grow) { this.life = life; this.grow = grow; sr = GetComponent<SpriteRenderer>(); c0 = sr.color; s0 = transform.localScale; }
        void Update()
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / life);
            transform.localScale = Vector3.Lerp(s0, s0 * grow, k);
            var c = c0; c.a = c0.a * (1f - k); sr.color = c;
            if (t >= life) Destroy(gameObject);
        }
    }

    /// <summary>Tüm SpriteRenderer'ları kısa süreliğine tek renge boyar (beyaz vuruş parlaması).</summary>
    public class FlashFx : MonoBehaviour
    {
        SpriteRenderer[] renderers;
        Material[] originals;
        float until;
        bool active;
        MaterialPropertyBlock mpb;
        static readonly int FlashColorId = Shader.PropertyToID("_FlashColor");

        void Cache()
        {
            renderers = GetComponentsInChildren<SpriteRenderer>(true);
            originals = new Material[renderers.Length];
            for (int i = 0; i < renderers.Length; i++) originals[i] = renderers[i].sharedMaterial;
            mpb = new MaterialPropertyBlock();
        }

        public void Flash(Color color, float duration)
        {
            var mat = GameAssets.I != null ? GameAssets.I.flashMaterial : null;
            if (mat == null) return;
            if (renderers == null) Cache();
            until = Time.unscaledTime + duration;
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null) continue;
                renderers[i].sharedMaterial = mat;
                renderers[i].GetPropertyBlock(mpb);
                mpb.SetColor(FlashColorId, color);
                renderers[i].SetPropertyBlock(mpb);
            }
            active = true;
        }

        void Update()
        {
            if (active && Time.unscaledTime >= until) Restore();
        }

        void Restore()
        {
            active = false;
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null) continue;
                renderers[i].sharedMaterial = originals[i];
                renderers[i].SetPropertyBlock(null);
            }
        }

        void OnDisable() { if (active) Restore(); }
    }
}
