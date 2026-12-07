using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Rogue
{
    /// <summary>Miniature Army karakterleri için ortak animasyon sürücüsü. Durumları doğrudan isimle oynatır.</summary>
    public class CharacterAnim : MonoBehaviour
    {
        public Animator anim;
        public Transform model;
        public float scale = 1f;
        public int facing = 1;
        string current;
        bool holdLastFrame;
        float speedMul = 1f;
        bool frozen;
        readonly Dictionary<string, float> lengths = new Dictionary<string, float>();
        SpriteRenderer[] renderers;
        Color[] baseColors;
        Color tint = Color.white;
        float feetY;
        Transform root;
        SpriteRenderer[] groundR;

        public static CharacterAnim Create(Transform root, string characterId, float scale, int sortingOrder, float feetY)
        {
            var art = GameAssets.I.Character(characterId);
            var ca = root.gameObject.AddComponent<CharacterAnim>();
            var holder = new GameObject("Model").transform;
            holder.SetParent(root, false);
            ca.model = holder;
            ca.scale = scale;
            if (art == null || art.prefab == null)
            {
                Util.MakeSprite("Fallback", RuntimeSprites.Square, holder, root.position, Color.magenta, sortingOrder, 1f);
                return ca;
            }
            var inst = Instantiate(art.prefab, holder);
            inst.transform.localPosition = Vector3.zero;
            inst.name = characterId;
            ca.anim = inst.GetComponent<Animator>();
            if (ca.anim != null && art.controller != null) ca.anim.runtimeAnimatorController = art.controller;
            if (ca.anim != null) ca.anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            inst.AddComponent<AnimEventSink>();

            var sg = holder.gameObject.AddComponent<SortingGroup>();
            sg.sortingOrder = sortingOrder;

            // Modelin ayaklarını collider'ın tabanına hizala.
            holder.localScale = new Vector3(scale, scale, 1);
            ca.renderers = inst.GetComponentsInChildren<SpriteRenderer>(true);
            ca.root = root; ca.feetY = feetY;
            // Zemin referansı: yalnızca gövde ve bacaklar (silah/kalkan/pelerin hariç)
            var gl = new List<SpriteRenderer>();
            foreach (var r in ca.renderers)
                if (r.name == "Body" || r.name == "Front leg" || r.name == "Back leg") gl.Add(r);
            ca.groundR = gl.ToArray();
            if (ca.renderers.Length > 0)
            {
                Bounds b = ca.renderers[0].bounds;
                foreach (var r in ca.renderers) b.Encapsulate(r.bounds);
                float bottom = b.min.y - root.position.y;
                holder.localPosition = new Vector3(0, feetY - bottom, 0);
            }
            ca.baseColors = new Color[ca.renderers.Length];
            for (int i = 0; i < ca.renderers.Length; i++) ca.baseColors[i] = ca.renderers[i].color;

            if (art.controller != null)
                foreach (var clip in art.controller.animationClips)
                    if (clip != null) ca.lengths[clip.name] = clip.length;
            ca.SetFacing(1);
            ca.Play("idle");
            return ca;
        }

        public float Length(string state) => lengths.TryGetValue(state, out var l) ? l : 0.5f;

        public void SetFacing(int dir)
        {
            if (dir == 0) return;
            facing = dir > 0 ? 1 : -1;
            if (model != null) model.localScale = new Vector3(-facing * scale, scale, 1);
        }

        /// <summary>Durumu oynatır. duration verilirse klip o süreye sığacak şekilde hızlandırılır.</summary>
        public void Play(string state, float duration = 0f, bool restart = false, bool holdLast = false)
        {
            if (anim == null || anim.runtimeAnimatorController == null) return;
            if (!restart && current == state) return;
            current = state;
            holdLastFrame = holdLast;
            speedMul = duration > 0 ? Mathf.Clamp(Length(state) / duration, 0.2f, 5f) : 1f;
            anim.speed = frozen ? 0 : speedMul;
            anim.CrossFadeInFixedTime(state, restart ? 0.02f : 0.06f, 0, 0f);
        }

        public string Current => current;

        public void SetFrozen(bool value)
        {
            if (frozen == value) return;
            frozen = value;
            if (anim != null) anim.speed = frozen ? 0 : speedMul;
        }

        public void Tint(Color c)
        {
            tint = c;
            if (renderers == null) return;
            for (int i = 0; i < renderers.Length; i++)
                if (renderers[i] != null) renderers[i].color = baseColors[i] * c;
        }

        public void SetAlpha(float a)
        {
            if (renderers == null) return;
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null) continue;
                var c = baseColors[i] * tint;
                c.a *= a;
                renderers[i].color = c;
            }
        }

        public Transform FindPart(string partName)
        {
            if (model == null) return null;
            foreach (var t in model.GetComponentsInChildren<Transform>(true))
                if (t.name == partName) return t;
            return null;
        }

        /// <summary>Bir parçanın sprite'ını değiştirir (ör. boss'a özel zırh).</summary>
        public SpriteRenderer SetPartSprite(string partName, Sprite sprite)
        {
            var t = FindPart(partName);
            var sr = t != null ? t.GetComponent<SpriteRenderer>() : null;
            if (sr != null && sprite != null) sr.sprite = sprite;
            return sr;
        }

        /// <summary>Parçanın temel rengini değiştirir (tint/flash bununla çarpılır).</summary>
        public void RecolorPart(string partName, Color c)
        {
            var t = FindPart(partName);
            if (t == null || renderers == null) return;
            var sr = t.GetComponent<SpriteRenderer>();
            for (int i = 0; i < renderers.Length; i++)
                if (renderers[i] == sr) { baseColors[i] = c; renderers[i].color = c * tint; }
        }

        /// <summary>Sonradan eklenen sprite çocuklarını da tint/alpha listesine katar.</summary>
        public void RefreshRenderers()
        {
            if (model == null) return;
            var old = new Dictionary<SpriteRenderer, Color>();
            if (renderers != null) for (int i = 0; i < renderers.Length; i++) if (renderers[i] != null) old[renderers[i]] = baseColors[i];
            renderers = model.GetComponentsInChildren<SpriteRenderer>(true);
            baseColors = new Color[renderers.Length];
            for (int i = 0; i < renderers.Length; i++) baseColors[i] = old.TryGetValue(renderers[i], out var c) ? c : renderers[i].color;
        }

        public void ShowPart(string partName, bool show)
        {
            if (model == null) return;
            foreach (var t in model.GetComponentsInChildren<Transform>(true))
                if (t.name == partName) t.gameObject.SetActive(show);
        }

        /// <summary>
        /// Animasyon klipleri (hurt, casting, victory, die) gövdeyi yukarı kaydırıyor; bu yüzden karakter
        /// havada kalıyordu. Her karede animasyondan SONRA en alçak ayak/gövde noktasını zemine oturtur.
        /// </summary>
        void LateUpdate()
        {
            if (model == null || root == null || groundR == null || groundR.Length == 0) return;
            float low = float.MaxValue;
            foreach (var r in groundR)
                if (r != null && r.enabled && r.sprite != null) low = Mathf.Min(low, r.bounds.min.y);
            if (low == float.MaxValue) return;
            float delta = (root.position.y + feetY) - low;
            if (Mathf.Abs(delta) > 0.0005f) model.position += new Vector3(0, delta, 0);
        }

        void Update()
        {
            if (anim == null || !holdLastFrame || frozen) return;
            var st = anim.GetCurrentAnimatorStateInfo(0);
            if (st.IsName(current) && st.normalizedTime >= 0.95f) anim.speed = 0;
        }
    }

    /// <summary>Orijinal animasyon klipleri event çağırıyor; alıcısız hata vermesin diye boş alıcı.</summary>
    public class AnimEventSink : MonoBehaviour
    {
        public void ColliderOpen() { }
        public void ColliderClsoe() { }
        public void ColliderClose() { }
    }
}
