using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Rogue
{
    /// <summary>Tamamen kodla kurulan arayüz. Hiçbir prefab gerektirmez.</summary>
    public partial class Hud : MonoBehaviour
    {
        public static Hud I;

        Canvas canvas;
        RectTransform root;

        // HUD
        Image hpFill, hpRally;
        TextMeshProUGUI hpText, goldText, ruhText, statText, comboText, diffText, timeText;
        readonly List<Image> flasks = new List<Image>();
        readonly SlotUI[] slots = new SlotUI[4];
        CanvasGroup bannerGroup;
        TextMeshProUGUI bannerTitle, bannerSub;
        Coroutine bannerCo;
        RectTransform promptBox;
        TextMeshProUGUI promptText;
        RectTransform bossBar;
        Image bossFill;
        TextMeshProUGUI bossName;
        Boss trackedBoss;
        Image vignette, fade;
        RawImage minimap;
        RectTransform minimapFrame;
        Texture2D mapTex;
        LevelData mapLevel;
        bool[,] explored;
        Color32[] mapPixels;
        CanvasGroup hudGroup;

        class SlotUI { public Image frame, icon, cooldown; public TextMeshProUGUI key, tier; }

        static readonly Color Panel = new Color(0.06f, 0.05f, 0.08f, 0.82f);

        void Awake()
        {
            I = this;
            canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>();
            root = (RectTransform)transform;
            if (FindFirstObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            Build();
        }

        // ================================================================== Yapı yardımcıları

        RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        Image Img(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, Color color, Sprite sprite = null)
        {
            var rt = Rect(name, parent, anchor, pivot, pos, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite != null ? sprite : RuntimeSprites.Square;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        TextMeshProUGUI Txt(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, float fontSize, TextAlignmentOptions align, Color? color = null)
        {
            var rt = Rect(name, parent, anchor, pivot, pos, size);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.fontSize = fontSize;
            t.alignment = align;
            t.color = color ?? Color.white;
            t.raycastTarget = false;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.outlineWidth = 0.18f;
            t.outlineColor = new Color32(0, 0, 0, 220);
            return t;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        void Build()
        {
            var hudRoot = Rect("HudRoot", root, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            Stretch(hudRoot);
            hudGroup = hudRoot.gameObject.AddComponent<CanvasGroup>();

            // --- Can barı (sol üst)
            var tl = new Vector2(0, 1);
            var hpBg = Img("HpBg", hudRoot, tl, tl, new Vector2(24, -24), new Vector2(472, 50), Color.white, UiSprites.Panel);
            hpBg.type = Image.Type.Sliced; hpBg.pixelsPerUnitMultiplier = 0.8f;
            Img("HpTrack", hudRoot, tl, tl, new Vector2(36, -36), new Vector2(448, 26), new Color(0.08f, 0.02f, 0.03f, 1f));
            hpRally = Img("HpRally", hudRoot, tl, tl, new Vector2(36, -36), new Vector2(448, 26), new Color(1f, 0.55f, 0.15f, 0.9f));
            hpRally.type = Image.Type.Filled; hpRally.fillMethod = Image.FillMethod.Horizontal;
            hpFill = Img("HpFill", hudRoot, tl, tl, new Vector2(36, -36), new Vector2(448, 26), new Color(0.85f, 0.15f, 0.2f));
            hpFill.type = Image.Type.Filled; hpFill.fillMethod = Image.FillMethod.Horizontal;
            Img("HpShine", hudRoot, tl, tl, new Vector2(36, -36), new Vector2(448, 9), new Color(1f, 1f, 1f, 0.12f));
            hpText = Txt("HpText", hudRoot, tl, tl, new Vector2(36, -34), new Vector2(448, 30), 24, TextAlignmentOptions.Center);

            for (int i = 0; i < 5; i++)
            {
                var bottle = GameAssets.I != null ? GameAssets.I.Sprite("Wine Bottle") : null;
                var f = Img("Flask" + i, hudRoot, tl, tl, new Vector2(34 + i * 30, -76), new Vector2(22, 44), Color.white, bottle);
                f.preserveAspect = true;
                flasks.Add(f);
            }
            var coin = GameAssets.I != null && GameAssets.I.coinSprite != null ? GameAssets.I.coinSprite : RuntimeSprites.Circle;
            var ci = Img("CoinIcon", hudRoot, tl, tl, new Vector2(34, -130), new Vector2(30, 30), Color.white, coin); ci.preserveAspect = true;
            goldText = Txt("Gold", hudRoot, tl, tl, new Vector2(72, -128), new Vector2(160, 34), 28, TextAlignmentOptions.Left, new Color(1f, 0.85f, 0.35f));
            Img("RuhIcon", hudRoot, tl, tl, new Vector2(190, -128), new Vector2(34, 34), new Color(0.4f, 0.8f, 1f), RuntimeSprites.Glow);
            ruhText = Txt("Ruh", hudRoot, tl, tl, new Vector2(228, -128), new Vector2(160, 34), 28, TextAlignmentOptions.Left, new Color(0.55f, 0.85f, 1f));
            statText = Txt("Stats", hudRoot, tl, tl, new Vector2(34, -170), new Vector2(420, 34), 26, TextAlignmentOptions.Left);
            diffText = Txt("Diff", hudRoot, tl, tl, new Vector2(34, -205), new Vector2(420, 30), 22, TextAlignmentOptions.Left, new Color(1f, 0.45f, 0.4f));
            timeText = Txt("Time", hudRoot, tl, tl, new Vector2(34, -235), new Vector2(420, 30), 20, TextAlignmentOptions.Left, new Color(1, 1, 1, 0.6f));

            // --- Yuvalar (alt orta)
            for (int i = 0; i < 4; i++)
            {
                var bc = new Vector2(0.5f, 0);
                float x = -255 + i * 170 + (i >= 2 ? 30 : 0);
                var s = new SlotUI();
                var back = Img("SlotBack" + i, hudRoot, bc, new Vector2(0.5f, 0), new Vector2(x, 28), new Vector2(120, 120), Color.white, UiSprites.Panel);
                back.type = Image.Type.Sliced; back.pixelsPerUnitMultiplier = 0.8f;
                s.frame = Img("Slot" + i, back.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(120, 120), Panel, UiSprites.Frame);
                s.frame.type = Image.Type.Sliced; s.frame.pixelsPerUnitMultiplier = 0.8f;
                s.icon = Img("Icon", s.frame.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(86, 86), Color.white);
                s.icon.preserveAspect = true;
                s.icon.rectTransform.SetParent(back.transform, false);
                s.cooldown = Img("Cd", back.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(104, 104), new Color(0, 0, 0, 0.65f));
                s.cooldown.type = Image.Type.Filled; s.cooldown.fillMethod = Image.FillMethod.Radial360; s.cooldown.fillClockwise = false;
                s.key = Txt("Key", back.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 0), new Vector2(0, 2), new Vector2(170, 30), 22, TextAlignmentOptions.Center);
                s.tier = Txt("Tier", back.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-6, 2), new Vector2(80, 30), 22, TextAlignmentOptions.Right, new Color(1f, 0.85f, 0.4f));
                slots[i] = s;
            }

            // --- Banner
            var banner = Rect("Banner", hudRoot, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -90), new Vector2(1200, 160));
            bannerGroup = banner.gameObject.AddComponent<CanvasGroup>();
            bannerGroup.alpha = 0;
            bannerTitle = Txt("Title", banner, new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(1200, 90), 72, TextAlignmentOptions.Center, new Color(1f, 0.93f, 0.78f));
            bannerTitle.fontStyle = FontStyles.Bold | FontStyles.SmallCaps;
            bannerSub = Txt("Sub", banner, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -90), new Vector2(1200, 50), 30, TextAlignmentOptions.Center, new Color(1, 1, 1, 0.75f));

            // --- Boss barı
            bossBar = Rect("BossBar", hudRoot, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -40), new Vector2(900, 60));
            var bbg = Img("Bg", bossBar, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, -6), new Vector2(920, 38), Color.white, UiSprites.Panel);
            bbg.type = Image.Type.Sliced; bbg.pixelsPerUnitMultiplier = 0.8f;
            bossFill = Img("Fill", bossBar, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 4), new Vector2(890, 18), new Color(0.75f, 0.1f, 0.15f));
            bossFill.type = Image.Type.Filled; bossFill.fillMethod = Image.FillMethod.Horizontal;
            bossName = Txt("Name", bossBar, new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(900, 34), 30, TextAlignmentOptions.Center, new Color(1f, 0.8f, 0.75f));
            bossBar.gameObject.SetActive(false);

            // --- Kombo
            comboText = Txt("Combo", hudRoot, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-40, 60), new Vector2(300, 80), 54, TextAlignmentOptions.Right, new Color(1f, 0.85f, 0.35f));
            comboText.fontStyle = FontStyles.Bold | FontStyles.Italic;

            // --- Etkileşim kutusu
            var pimg = Img("Prompt", hudRoot, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 200), new Vector2(760, 150), Color.white, UiSprites.Panel);
            pimg.type = Image.Type.Sliced; pimg.pixelsPerUnitMultiplier = 0.8f;
            promptBox = pimg.rectTransform;
            promptText = Txt("Text", promptBox, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(730, 140), 24, TextAlignmentOptions.Center);
            promptBox.gameObject.SetActive(false);

            // --- Mini harita (sağ üst)
            var mf = Img("MapFrame", hudRoot, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-24, -24), new Vector2(340, 200), Color.white, UiSprites.Panel);
            mf.type = Image.Type.Sliced; mf.pixelsPerUnitMultiplier = 0.8f;
            minimapFrame = mf.rectTransform;
            var mapRt = Rect("Map", minimapFrame, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(328, 188));
            minimap = mapRt.gameObject.AddComponent<RawImage>();
            minimap.raycastTarget = false;

            // --- Efekt katmanları
            vignette = Img("Vignette", root, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, new Color(0.8f, 0f, 0f, 0f), RuntimeSprites.Glow);
            Stretch(vignette.rectTransform);
            vignette.rectTransform.offsetMin = new Vector2(-300, -300); vignette.rectTransform.offsetMax = new Vector2(300, 300);

            BuildMenuRoot();

            fade = Img("Fade", root, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, Color.black);
            Stretch(fade.rectTransform);
            fade.color = new Color(0, 0, 0, 0);
            fade.gameObject.SetActive(false);
        }

        // ================================================================== Güncelleme

        void Update()
        {
            var g = Game.I;
            if (g == null) return;
            bool showHud = g.run != null && PlayerController.I != null && !MenuOpen;
            hudGroup.alpha = Mathf.MoveTowards(hudGroup.alpha, showHud ? 1 : 0, Time.unscaledDeltaTime * 4f);
            UpdateMenu();
            if (!showHud) return;

            var p = PlayerController.I;
            var run = g.run;
            hpFill.fillAmount = Mathf.Lerp(hpFill.fillAmount, p.maxHp > 0 ? p.hp / p.maxHp : 0, Time.unscaledDeltaTime * 14f);
            hpRally.fillAmount = p.maxHp > 0 ? Mathf.Clamp01((p.hp + p.rally) / p.maxHp) : 0;
            hpText.text = $"{Mathf.CeilToInt(p.hp)} / {Mathf.RoundToInt(p.maxHp)}";
            for (int i = 0; i < flasks.Count; i++)
            {
                flasks[i].gameObject.SetActive(i < run.flaskMax);
                flasks[i].color = i < run.flask ? Color.white : new Color(0.25f, 0.25f, 0.3f, 0.7f);
            }
            goldText.text = run.gold.ToString();
            ruhText.text = run.ruh.ToString();
            statText.text = $"<color=#{Hex(StatColor.Kuvvet)}>■ {run.stats[0]}</color>   <color=#{Hex(StatColor.Ustalik)}>■ {run.stats[1]}</color>   <color=#{Hex(StatColor.Dayaniklilik)}>■ {run.stats[2]}</color>";
            diffText.text = run.difficulty > 0 ? "Lanet " + run.difficulty : "";
            float elapsed = Time.time - run.startTime;
            timeText.text = $"{(int)(elapsed / 60):00}:{(int)(elapsed % 60):00}   ·   {run.kills} leş";

            var pcb = p.combat;
            for (int i = 2; i < 4; i++)
            {
                int k = i - 2;
                slots[i].cooldown.fillAmount = pcb != null && pcb.skillCooldownMax[k] > 0 ? pcb.skillCooldown[k] / pcb.skillCooldownMax[k] : 0;
            }

            int combo = PlayerCombat.ComboCount;
            comboText.text = combo >= 3 ? combo + " VURUŞ" : "";

            if (trackedBoss != null)
            {
                bossFill.fillAmount = Mathf.Lerp(bossFill.fillAmount, trackedBoss.HpRatio, Time.unscaledDeltaTime * 8f);
                if (trackedBoss.dead) bossFill.fillAmount = 0;
            }

            // Harita büyütme
            bool big = Inputs.MapHeld;
            Vector2 target = big ? new Vector2(1300, 760) : new Vector2(340, 200);
            minimapFrame.sizeDelta = Vector2.Lerp(minimapFrame.sizeDelta, target, Time.unscaledDeltaTime * 12f);
            minimapFrame.anchorMin = minimapFrame.anchorMax = minimapFrame.pivot = big ? new Vector2(0.5f, 0.5f) : new Vector2(1, 1);
            minimapFrame.anchoredPosition = big ? Vector2.zero : new Vector2(-24, -24);
            FitMap();

            var vc = vignette.color;
            vc.a = Mathf.MoveTowards(vc.a, p.hp / p.maxHp < 0.25f ? 0.25f + Mathf.Sin(Time.time * 5f) * 0.08f : 0f, Time.unscaledDeltaTime * 1.5f);
            vignette.color = vc;
        }

        static string Hex(StatColor c) => ColorUtility.ToHtmlStringRGB(StatColors.Of(c));

        public void RefreshAll()
        {
            var g = Game.I;
            if (g == null || g.run == null) return;
            var equip = new[] { g.run.weapons[0], g.run.weapons[1], g.run.skills[0], g.run.skills[1] };
            for (int i = 0; i < 4; i++)
            {
                var s = slots[i];
                var it = equip[i];
                s.key.text = Binds.Name(i == 0 ? Act.Attack1 : i == 1 ? Act.Attack2 : i == 2 ? Act.Skill1 : Act.Skill2);
                if (it == null)
                {
                    s.icon.enabled = false;
                    s.frame.color = new Color(0.4f, 0.35f, 0.3f, 0.8f);
                    s.tier.text = "";
                    continue;
                }
                s.icon.enabled = true;
                s.icon.sprite = WeaponLibrary.Icon(it.def);
                s.icon.color = it.def.iconTint;
                s.frame.color = StatColors.Of(it.def.color) * new Color(1, 1, 1, 0.9f);
                s.tier.text = it.tier > 0 ? "+" + it.tier : "";
            }
        }

        public void DamageVignette()
        {
            var c = vignette.color; c.a = 0.55f; vignette.color = c;
        }

        public void SetPrompt(string text)
        {
            bool show = !string.IsNullOrEmpty(text) && !MenuOpen;
            promptBox.gameObject.SetActive(show);
            if (show && promptText.text != text)
            {
                promptText.text = text;
                promptBox.sizeDelta = new Vector2(760, Mathf.Max(70, promptText.preferredHeight + 24));
            }
        }

        public void Banner(string title, string sub)
        {
            if (bannerCo != null) StopCoroutine(bannerCo);
            bannerCo = StartCoroutine(BannerRoutine(title, sub));
        }

        IEnumerator BannerRoutine(string title, string sub)
        {
            bannerTitle.text = title;
            bannerSub.text = sub;
            float t = 0;
            while (t < 0.5f) { t += Time.unscaledDeltaTime; bannerGroup.alpha = t / 0.5f; yield return null; }
            yield return new WaitForSecondsRealtime(2.2f);
            t = 0;
            while (t < 0.8f) { t += Time.unscaledDeltaTime; bannerGroup.alpha = 1f - t / 0.8f; yield return null; }
            bannerGroup.alpha = 0;
        }

        public IEnumerator Fade(float to, float duration)
        {
            fade.gameObject.SetActive(true);
            float from = fade.color.a;
            float t = 0;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                fade.color = new Color(0, 0, 0, Mathf.Lerp(from, to, t / duration));
                yield return null;
            }
            fade.color = new Color(0, 0, 0, to);
            if (to <= 0) fade.gameObject.SetActive(false);
        }

        public void ShowBoss(Boss b)
        {
            trackedBoss = b;
            bossName.text = b.displayName;
            bossFill.fillAmount = 1;
            bossBar.gameObject.SetActive(true);
        }

        public void HideBoss()
        {
            trackedBoss = null;
            bossBar.gameObject.SetActive(false);
        }

        public void WorldSign(Vector2 pos, string text)
        {
            var go = new GameObject("Sign");
            go.transform.SetParent(Game.I.LevelRoot, false);
            go.transform.position = pos;
            var t = go.AddComponent<TextMeshPro>();
            t.text = text;
            t.fontSize = 4f;
            t.alignment = TextAlignmentOptions.Center;
            t.color = new Color(1f, 0.92f, 0.8f, 0.9f);
            t.sortingOrder = 90;
            t.rectTransform.sizeDelta = new Vector2(16, 5);
            t.outlineWidth = 0.2f;
            t.outlineColor = new Color32(0, 0, 0, 255);
        }

        // ================================================================== Mini harita

        public void BuildMinimap(LevelData level)
        {
            mapLevel = level;
            HideBoss();
            explored = new bool[level.w, level.h];
            if (mapTex != null) Destroy(mapTex);
            mapTex = new Texture2D(level.w, level.h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            mapPixels = new Color32[level.w * level.h];
            for (int i = 0; i < mapPixels.Length; i++) mapPixels[i] = new Color32(0, 0, 0, 0);
            mapTex.SetPixels32(mapPixels);
            mapTex.Apply();
            minimap.texture = mapTex;
            FitMap();
        }

        void FitMap()
        {
            if (mapLevel == null) return;
            var frame = minimapFrame.sizeDelta - new Vector2(12, 12);
            float aspect = (float)mapLevel.w / mapLevel.h;
            Vector2 size = frame.x / frame.y > aspect ? new Vector2(frame.y * aspect, frame.y) : new Vector2(frame.x, frame.x / aspect);
            minimap.rectTransform.sizeDelta = size;
        }

        public void UpdateMinimap(Vector3 playerPos)
        {
            if (mapLevel == null || mapTex == null) return;
            int px = Mathf.FloorToInt(playerPos.x), py = Mathf.FloorToInt(playerPos.y + 1);
            const int R = 11;
            for (int x = px - R; x <= px + R; x++)
                for (int y = py - R + 3; y <= py + R - 3; y++)
                {
                    if (x < 0 || y < 0 || x >= mapLevel.w || y >= mapLevel.h) continue;
                    if (explored[x, y]) continue;
                    explored[x, y] = true;
                    Color32 c;
                    if (mapLevel.solid[x, y])
                    {
                        bool edge = !mapLevel.Solid(x, y + 1) || !mapLevel.Solid(x, y - 1) || !mapLevel.Solid(x + 1, y) || !mapLevel.Solid(x - 1, y);
                        c = edge ? new Color32(200, 190, 170, 255) : new Color32(70, 64, 60, 200);
                    }
                    else if (mapLevel.oneWay[x, y]) c = new Color32(160, 200, 120, 255);
                    else c = new Color32(25, 25, 35, 170);
                    mapPixels[y * mapLevel.w + x] = c;
                }
            var temp = (Color32[])mapPixels.Clone();
            void Dot(Vector2 pos, Color32 col, int r)
            {
                int cx = Mathf.FloorToInt(pos.x), cy = Mathf.FloorToInt(pos.y);
                for (int x = cx - r; x <= cx + r; x++)
                    for (int y = cy - r; y <= cy + r + 1; y++)
                        if (x >= 0 && y >= 0 && x < mapLevel.w && y < mapLevel.h) temp[y * mapLevel.w + x] = col;
            }
            if (explored[Mathf.Clamp((int)mapLevel.exitPos.x, 0, mapLevel.w - 1), Mathf.Clamp((int)mapLevel.exitPos.y, 0, mapLevel.h - 1)] || Inputs.MapHeld)
                Dot(mapLevel.exitPos, new Color32(90, 200, 255, 255), 1);
            foreach (var i in Interactable.All)
            {
                if (i == null || !i.Available) continue;
                int ix = Mathf.FloorToInt(i.transform.position.x), iy = Mathf.FloorToInt(i.transform.position.y);
                if (ix < 0 || iy < 0 || ix >= mapLevel.w || iy >= mapLevel.h || !explored[ix, iy]) continue;
                Dot(i.transform.position, new Color32(255, 210, 80, 255), 0);
            }
            foreach (var e in Enemy.All)
            {
                if (e == null || e.dead) continue;
                if (Vector2.Distance(e.transform.position, playerPos) > 14f) continue;
                Dot(e.transform.position, new Color32(230, 60, 60, 255), 0);
            }
            Dot(playerPos, new Color32(255, 255, 255, 255), 1);
            mapTex.SetPixels32(temp);
            mapTex.Apply();
        }

    }
}
