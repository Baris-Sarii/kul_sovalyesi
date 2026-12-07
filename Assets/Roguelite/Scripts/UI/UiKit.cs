using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Rogue
{
    /// <summary>Kodla üretilen arayüz sprite'ları (yuvarlak köşeli, 9-dilimli paneller ve butonlar).</summary>
    public static class UiSprites
    {
        static Sprite panel, button, round, frame, header, tab;

        /// <summary>Koyu, altın kenarlı ana panel.</summary>
        public static Sprite Panel => panel ??= Make(64, 14, 3, new Color(0.12f, 0.1f, 0.14f, 0.97f), new Color(0.06f, 0.05f, 0.075f, 0.97f), new Color(0.66f, 0.5f, 0.28f, 1f), true);
        /// <summary>Beyaz tabanlı buton (Image.color ile renklendirilir).</summary>
        public static Sprite Button => button ??= Make(48, 10, 2, new Color(1f, 1f, 1f, 1f), new Color(0.78f, 0.78f, 0.8f, 1f), new Color(1f, 1f, 1f, 1f), false, 0.55f);
        /// <summary>Düz beyaz yuvarlak dikdörtgen (barlar için).</summary>
        public static Sprite Round => round ??= Make(32, 8, 0, Color.white, Color.white, Color.white, false);
        /// <summary>Sadece kenar çizgisi (içi saydam).</summary>
        public static Sprite Frame => frame ??= Make(48, 10, 3, new Color(1, 1, 1, 0), new Color(1, 1, 1, 0), Color.white, false);
        /// <summary>Başlık şeridi.</summary>
        public static Sprite Header => header ??= Make(48, 12, 2, new Color(0.32f, 0.2f, 0.12f, 1f), new Color(0.18f, 0.1f, 0.07f, 1f), new Color(0.85f, 0.66f, 0.35f, 1f), true);
        public static Sprite Tab => tab ??= Make(40, 8, 2, new Color(0.2f, 0.17f, 0.22f, 1f), new Color(0.13f, 0.11f, 0.15f, 1f), new Color(0.5f, 0.4f, 0.3f, 1f), false);

        static Sprite Make(int size, int radius, int border, Color top, Color bottom, Color borderCol, bool highlight, float borderShade = 1f)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color[size * size];
            float half = size / 2f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - half, y + 0.5f - half);
                    Vector2 q = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - new Vector2(half - radius, half - radius);
                    float d = new Vector2(Mathf.Max(q.x, 0), Mathf.Max(q.y, 0)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0) - radius;
                    float a = Mathf.Clamp01(0.5f - d);
                    Color c = Color.Lerp(bottom, top, (float)y / size);
                    if (border > 0 && d > -border) c = borderCol * new Color(borderShade, borderShade, borderShade, 1f);
                    if (highlight && d <= -border && d > -border - 1.2f && y > size * 0.5f) c = Color.Lerp(c, Color.white, 0.12f);
                    c.a *= a;
                    px[y * size + x] = c;
                }
            t.SetPixels(px);
            t.Apply();
            float b = radius + border + 1;
            return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
        }
    }

    /// <summary>Fare olaylarını menü sistemine iletir.</summary>
    public class UiPointer : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler, IPointerDownHandler, IDragHandler
    {
        public Action onEnter, onClick;
        public Action<Vector2> onDrag;
        public void OnPointerEnter(PointerEventData e) => onEnter?.Invoke();
        public void OnPointerClick(PointerEventData e) { if (e.button == PointerEventData.InputButton.Left) onClick?.Invoke(); }
        public void OnPointerDown(PointerEventData e) { if (e.button == PointerEventData.InputButton.Left) onDrag?.Invoke(e.position); }
        public void OnDrag(PointerEventData e) => onDrag?.Invoke(e.position);
    }

    /// <summary>Oyuncu ayarları (PlayerPrefs).</summary>
    public static class Settings
    {
        const string P = "rogue_set_";
        public static float Master { get => PlayerPrefs.GetFloat(P + "master", 0.9f); set { PlayerPrefs.SetFloat(P + "master", value); Apply(); } }
        public static float Music { get => PlayerPrefs.GetFloat(P + "music", 0.45f); set { PlayerPrefs.SetFloat(P + "music", value); Apply(); } }
        public static float Effects { get => PlayerPrefs.GetFloat(P + "sfx", 0.7f); set { PlayerPrefs.SetFloat(P + "sfx", value); Apply(); } }
        public static float Shake { get => PlayerPrefs.GetFloat(P + "shake", 1f); set => PlayerPrefs.SetFloat(P + "shake", value); }
        public static bool DamageNumbers { get => PlayerPrefs.GetInt(P + "dmgnum", 1) == 1; set => PlayerPrefs.SetInt(P + "dmgnum", value ? 1 : 0); }
        public static bool Fullscreen { get => Screen.fullScreen; set { Screen.fullScreen = value; PlayerPrefs.SetInt(P + "fs", value ? 1 : 0); } }

        public static void Apply()
        {
            AudioListener.volume = Master;
            Sfx.sfxVolume = Effects;
            Sfx.SetMusicVolume(Music);
        }

        public static void Save() => PlayerPrefs.Save();
    }
}
