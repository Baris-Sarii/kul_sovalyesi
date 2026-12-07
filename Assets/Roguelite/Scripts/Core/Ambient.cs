using System.Collections.Generic;
using UnityEngine;

namespace Rogue
{
    /// <summary>
    /// Biyoma özel ortam partikülleri (yaprak, ateş böceği, toz, kıvılcım, spor, yağmur).
    /// Kamera görüş alanında sabit sayıda parçacık tutar; görüşten çıkanı karşı kenardan yeniden doğurur.
    /// </summary>
    public class Ambient : MonoBehaviour
    {
        public static Ambient I;

        class P { public SpriteRenderer sr; public Vector2 vel; public float phase, size, life; }

        readonly List<P> parts = new List<P>();
        AmbientKind kind = AmbientKind.None;
        Camera cam;
        Transform root;

        void Awake()
        {
            I = this;
            cam = GetComponent<Camera>();
            root = new GameObject("[Ambient]").transform;
        }

        public void Set(AmbientKind k)
        {
            kind = k;
            foreach (var p in parts) if (p.sr != null) Destroy(p.sr.gameObject);
            parts.Clear();
            int count;
            switch (k)
            {
                case AmbientKind.None: return;
                case AmbientKind.Rain: count = 110; break;
                case AmbientKind.Fireflies: count = 34; break;
                case AmbientKind.Leaves: count = 26; break;
                case AmbientKind.Embers: count = 40; break;
                case AmbientKind.Spores: count = 40; break;
                default: count = 46; break;
            }
            var view = View();
            for (int i = 0; i < count; i++)
            {
                var p = new P();
                bool glow = k == AmbientKind.Fireflies || k == AmbientKind.Spores || k == AmbientKind.Embers;
                p.sr = Util.MakeSprite("A", glow ? RuntimeSprites.Glow : RuntimeSprites.Square, root, Vector3.zero, Color.white, k == AmbientKind.Rain ? 60 : -5, 1f);
                Respawn(p, view, true);
                parts.Add(p);
            }
        }

        Rect View()
        {
            if (cam == null) cam = Camera.main;
            float h = cam.orthographicSize * 2f, w = h * cam.aspect;
            Vector2 c = cam.transform.position;
            return new Rect(c.x - w / 2 - 1, c.y - h / 2 - 1, w + 2, h + 2);
        }

        void Respawn(P p, Rect v, bool anywhere)
        {
            Vector2 pos = new Vector2(Random.Range(v.xMin, v.xMax), Random.Range(v.yMin, v.yMax));
            p.phase = Random.value * 10f;
            p.life = 0;
            switch (kind)
            {
                case AmbientKind.Leaves:
                    if (!anywhere) pos.y = v.yMax;
                    p.vel = new Vector2(Random.Range(-0.6f, 0.9f), Random.Range(-1.1f, -0.6f));
                    p.size = Random.Range(0.09f, 0.15f);
                    p.sr.color = Random.value < 0.5f ? new Color(0.85f, 0.5f, 0.2f, 0.9f) : new Color(0.65f, 0.7f, 0.25f, 0.9f);
                    break;
                case AmbientKind.Rain:
                    if (!anywhere) pos.y = v.yMax;
                    p.vel = new Vector2(-2.2f, Random.Range(-19f, -15f));
                    p.size = 0.04f;
                    p.sr.color = new Color(0.65f, 0.72f, 1f, 0.38f);
                    break;
                case AmbientKind.Fireflies:
                    p.vel = Random.insideUnitCircle * 0.4f;
                    p.size = Random.Range(0.25f, 0.4f);
                    p.sr.color = new Color(0.85f, 1f, 0.45f, 0.8f);
                    break;
                case AmbientKind.Embers:
                    if (!anywhere) pos.y = v.yMin;
                    p.vel = new Vector2(Random.Range(-0.4f, 0.6f), Random.Range(0.8f, 1.8f));
                    p.size = Random.Range(0.12f, 0.22f);
                    p.sr.color = new Color(1f, Random.Range(0.4f, 0.65f), 0.15f, 0.85f);
                    break;
                case AmbientKind.Spores:
                    p.vel = new Vector2(Random.Range(-0.2f, 0.2f), Random.Range(0.15f, 0.45f));
                    p.size = Random.Range(0.15f, 0.3f);
                    p.sr.color = Random.value < 0.6f ? new Color(0.5f, 0.9f, 1f, 0.6f) : new Color(0.85f, 0.5f, 1f, 0.6f);
                    break;
                default: // toz
                    p.vel = new Vector2(Random.Range(-0.15f, 0.15f), Random.Range(-0.1f, 0.1f));
                    p.size = Random.Range(0.04f, 0.08f);
                    p.sr.color = new Color(0.9f, 0.85f, 0.75f, Random.Range(0.25f, 0.5f));
                    break;
            }
            p.sr.transform.position = pos;
            p.sr.transform.localScale = kind == AmbientKind.Rain ? new Vector3(0.035f, 0.55f, 1) : Vector3.one * p.size;
            p.sr.transform.rotation = kind == AmbientKind.Rain ? Quaternion.Euler(0, 0, -7f) : Quaternion.identity;
        }

        void LateUpdate()
        {
            if (kind == AmbientKind.None || parts.Count == 0) return;
            var v = View();
            float dt = Time.deltaTime, t = Time.time;
            foreach (var p in parts)
            {
                var tr = p.sr.transform;
                Vector2 pos = tr.position;
                Vector2 vel = p.vel;
                switch (kind)
                {
                    case AmbientKind.Leaves:
                        vel.x += Mathf.Sin(t * 1.7f + p.phase) * 0.8f;
                        tr.rotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 2.3f + p.phase) * 70f);
                        break;
                    case AmbientKind.Fireflies:
                        vel = new Vector2(Mathf.Sin(t * 0.7f + p.phase) * 0.6f, Mathf.Cos(t * 0.9f + p.phase * 1.3f) * 0.45f);
                        var c = p.sr.color; c.a = 0.35f + 0.55f * Mathf.Max(0, Mathf.Sin(t * 2.2f + p.phase)); p.sr.color = c;
                        break;
                    case AmbientKind.Embers:
                        vel.x += Mathf.Sin(t * 3f + p.phase) * 0.5f;
                        break;
                    case AmbientKind.Spores:
                        vel.x += Mathf.Sin(t * 0.8f + p.phase) * 0.3f;
                        var c2 = p.sr.color; c2.a = 0.3f + 0.35f * Mathf.Sin(t * 1.5f + p.phase); p.sr.color = c2;
                        break;
                    case AmbientKind.Dust:
                        vel += new Vector2(Mathf.Sin(t * 0.5f + p.phase), Mathf.Cos(t * 0.4f + p.phase)) * 0.12f;
                        break;
                }
                pos += vel * dt;
                tr.position = pos;
                if (!v.Contains(pos))
                {
                    // Kamera hızla kayınca da görüş alanında kalsın
                    Respawn(p, v, false);
                    if (kind == AmbientKind.Fireflies || kind == AmbientKind.Spores || kind == AmbientKind.Dust)
                    {
                        // Karşı kenardan girsin
                        Vector2 np = tr.position;
                        if (pos.x < v.xMin) np.x = v.xMax - 0.1f; else if (pos.x > v.xMax) np.x = v.xMin + 0.1f;
                        if (pos.y < v.yMin) np.y = v.yMax - 0.1f; else if (pos.y > v.yMax) np.y = v.yMin + 0.1f;
                        tr.position = np;
                    }
                }
            }
        }
    }
}
