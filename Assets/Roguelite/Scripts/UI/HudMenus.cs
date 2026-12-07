using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Rogue
{
    /// <summary>
    /// Menü sistemi: ana menü, duraklatma, ayarlar, kontroller (tuş atama), onay pencereleri, ölüm/zafer ekranları ve Ruh Sunağı.
    /// Fare (üzerine gel/tıkla/sürükle) ve klavye/gamepad (yön tuşları, Enter, Esc) ile kullanılır.
    /// </summary>
    public partial class Hud
    {
        class UiItem
        {
            public RectTransform rt;
            public Image bg;
            public TextMeshProUGUI label;
            public Func<string> text;
            public Action click;
            public Action<int> adjust;          // sol/sağ (kaydırıcı, seçenek)
            public Func<bool> enabled;
            public Color normal = new Color(0.2f, 0.17f, 0.23f, 0.95f), hover = new Color(0.55f, 0.36f, 0.14f, 1f);
            public float hoverT;
        }

        static readonly Color Gold = new Color(1f, 0.82f, 0.45f);
        static readonly Color Muted = new Color(0.78f, 0.74f, 0.7f);

        RectTransform menuRoot, screen;
        Image menuDim;
        readonly List<UiItem> items = new List<UiItem>();
        int sel;
        Action onBack;
        float screenOpenTime;
        bool menuPausesGame;
        // Tuş atama
        bool capturing; Act captureAct; int captureIndex; int captureFrame;
        static KeyCode[] allKeys;

        public int LastMenuCloseFrame = -10;
        public bool MenuOpen => menuRoot != null && menuRoot.gameObject.activeSelf;

        void BuildMenuRoot()
        {
            menuRoot = Rect("MenuRoot", root, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            Stretch(menuRoot);
            menuDim = menuRoot.gameObject.AddComponent<Image>();
            menuDim.sprite = RuntimeSprites.Square;
            menuDim.color = new Color(0.02f, 0.015f, 0.03f, 0.78f);
            menuDim.raycastTarget = true;
            menuRoot.gameObject.SetActive(false);
        }

        // ================================================================== Ekran oluşturma

        /// <summary>Yeni bir menü ekranı açar (öncekinin yerine).</summary>
        RectTransform OpenScreen(string title, string subtitle, float width, float height, Action back, bool pauseGame = true)
        {
            if (!MenuOpen && Game.I != null && pauseGame) Game.I.SetPaused(true);
            menuPausesGame = pauseGame;
            menuRoot.gameObject.SetActive(true);
            menuRoot.SetAsLastSibling();
            fade.transform.SetAsLastSibling();
            if (screen != null) Destroy(screen.gameObject);
            items.Clear();
            sel = 0;
            capturing = false;
            onBack = back;
            Inputs.Enabled = false;
            screenOpenTime = Time.unscaledTime;

            screen = Rect("Screen", menuRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(width, height));
            var bg = screen.gameObject.AddComponent<Image>();
            bg.sprite = UiSprites.Panel; bg.type = Image.Type.Sliced; bg.raycastTarget = true;
            bg.pixelsPerUnitMultiplier = 0.5f;

            // Başlık şeridi
            var hdr = Img("Header", screen, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(Mathf.Min(width * 0.7f, 760), 84), Color.white, UiSprites.Header);
            hdr.type = Image.Type.Sliced; hdr.pixelsPerUnitMultiplier = 0.5f;
            var t = Txt("Title", hdr.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 2), new Vector2(Mathf.Min(width * 0.7f, 760) - 40, 80), 46, TextAlignmentOptions.Center, Gold);
            t.fontStyle = FontStyles.Bold | FontStyles.SmallCaps;
            t.text = title;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            if (!string.IsNullOrEmpty(subtitle))
            {
                var st = Txt("Sub", screen, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -56), new Vector2(width - 80, 80), 25, TextAlignmentOptions.Top, Muted);
                st.text = subtitle;
            }
            return screen;
        }

        void CloseMenu()
        {
            if (!MenuOpen) return;
            if (screen != null) Destroy(screen.gameObject);
            screen = null;
            items.Clear();
            menuRoot.gameObject.SetActive(false);
            LastMenuCloseFrame = Time.frameCount;
            if (Game.I != null) Game.I.SetPaused(false);
            Inputs.Enabled = true;
            Inputs.BlockThisFrame();
            Settings.Save();
        }

        // Eski API (SmokeTest SendMessage ile çağırıyor)
        void Close() => CloseMenu();

        public void CloseMenus()
        {
            if (!MenuOpen) return;
            if (capturing) { capturing = false; return; }
            onBack?.Invoke();
        }

        UiItem AddItem(RectTransform rt, Image bg, TextMeshProUGUI label, Func<string> text, Action click)
        {
            var it = new UiItem { rt = rt, bg = bg, label = label, text = text, click = click };
            if (bg != null) bg.color = it.normal;
            int index = items.Count;
            items.Add(it);
            var ptr = rt.gameObject.AddComponent<UiPointer>();
            ptr.onEnter = () => { if (!capturing && sel != index) { sel = index; Sfx.Play("pickup", 0.15f, 0, 1.6f); } };
            ptr.onClick = () => { if (capturing) return; sel = index; Activate(it); };
            if (label != null && text != null) label.text = text();
            return it;
        }

        UiItem Button(RectTransform parent, Vector2 pos, Vector2 size, Func<string> text, Action click, float fontSize = 30)
        {
            var bg = Img("Btn", parent, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), pos, size, Color.white, UiSprites.Button);
            bg.type = Image.Type.Sliced; bg.raycastTarget = true; bg.pixelsPerUnitMultiplier = 0.6f;
            var l = Txt("L", bg.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size - new Vector2(24, 4), fontSize, TextAlignmentOptions.Center);
            l.textWrappingMode = TextWrappingModes.NoWrap;
            l.overflowMode = TextOverflowModes.Ellipsis;
            return AddItem(bg.rectTransform, bg, l, text, click);
        }

        UiItem Button(RectTransform parent, Vector2 pos, Vector2 size, string text, Action click, float fontSize = 30) => Button(parent, pos, size, () => text, click, fontSize);

        /// <summary>Etiket + kaydırıcı satırı. Değer 0..1.</summary>
        UiItem Slider(RectTransform parent, float y, float width, string label, Func<float> get, Action<float> set)
        {
            var row = Img("Row", parent, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, y), new Vector2(width, 62), Color.white, UiSprites.Button);
            row.type = Image.Type.Sliced; row.raycastTarget = true; row.pixelsPerUnitMultiplier = 0.6f;
            var l = Txt("L", row.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(24, 0), new Vector2(width * 0.42f, 50), 28, TextAlignmentOptions.Left);
            l.text = label;
            float trackW = width * 0.4f;
            var track = Img("Track", row.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-120, 0), new Vector2(trackW, 14), new Color(0.05f, 0.04f, 0.06f, 1f), UiSprites.Round);
            track.type = Image.Type.Sliced;
            var fill = Img("Fill", track.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(trackW, 14), Gold, UiSprites.Round);
            fill.type = Image.Type.Sliced;
            var knob = Img("Knob", track.rectTransform, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(26, 26), Color.white, RuntimeSprites.Circle);
            var val = Txt("V", row.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-22, 0), new Vector2(90, 50), 28, TextAlignmentOptions.Right, Gold);
            void Refresh()
            {
                float v = Mathf.Clamp01(get());
                fill.rectTransform.sizeDelta = new Vector2(Mathf.Max(14, trackW * v), 14);
                knob.rectTransform.anchoredPosition = new Vector2(trackW * v, 0);
                val.text = Mathf.RoundToInt(v * 100) + "%";
            }
            var it = AddItem(row.rectTransform, row, null, null, null);
            it.adjust = d => { set(Mathf.Clamp01(Mathf.Round((get() + d * 0.05f) * 20f) / 20f)); Refresh(); Sfx.Play("pickup", 0.3f, 0, 1.5f); };
            var ptr = row.GetComponent<UiPointer>();
            ptr.onDrag = screenPos =>
            {
                RectTransformUtility.ScreenPointToLocalPointInRectangle(track.rectTransform, screenPos, null, out var local);
                // pivot (1, 0.5): yerel x aralığı -trackW..0
                float v = Mathf.Clamp01((local.x + trackW) / trackW);
                set(v); Refresh();
            };
            Refresh();
            return it;
        }

        UiItem Toggle(RectTransform parent, float y, float width, string label, Func<bool> get, Action<bool> set)
        {
            UiItem it = null;
            it = Button(parent, new Vector2(0, y), new Vector2(width, 62), () => $"{label}:  <color=#ffd34d>{(get() ? "Açık" : "Kapalı")}</color>", () => { set(!get()); }, 28);
            it.adjust = d => { set(!get()); it.label.text = it.text(); };
            return it;
        }

        TextMeshProUGUI Label(RectTransform parent, Vector2 pos, Vector2 size, string text, float fontSize, Color? color = null, TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var l = Txt("Label", parent, new Vector2(0.5f, 1), new Vector2(0.5f, 1), pos, size, fontSize, align, color ?? Muted);
            l.text = text;
            return l;
        }

        void Activate(UiItem it)
        {
            if (it.enabled != null && !it.enabled()) { Sfx.Play("denied", 0.5f); return; }
            if (it.click == null) { it.adjust?.Invoke(1); return; }
            Sfx.Play("pickup", 0.5f, 0, 1.2f);
            it.click();
            if (MenuOpen && items.Contains(it) && it.label != null && it.text != null) it.label.text = it.text();
        }

        // ================================================================== Girdi ve animasyon

        void UpdateMenu()
        {
            if (!MenuOpen) return;
            float dt = Time.unscaledDeltaTime;
            // Açılış animasyonu
            if (screen != null)
            {
                float k = Mathf.Clamp01((Time.unscaledTime - screenOpenTime) / 0.16f);
                float s = Mathf.Lerp(0.94f, 1f, 1f - (1f - k) * (1f - k));
                screen.localScale = new Vector3(s, s, 1);
            }
            for (int i = 0; i < items.Count; i++)
            {
                var it = items[i];
                if (it.rt == null) continue;
                bool on = i == sel && !capturing || capturing && i == sel;
                it.hoverT = Mathf.MoveTowards(it.hoverT, on ? 1 : 0, dt * 9f);
                bool en = it.enabled == null || it.enabled();
                Color n = en ? it.normal : new Color(0.13f, 0.12f, 0.14f, 0.9f);
                if (it.bg != null) it.bg.color = Color.Lerp(n, it.hover, it.hoverT);
                if (it.label != null) it.label.color = Color.Lerp(en ? Color.white : new Color(0.5f, 0.5f, 0.5f), Gold * 1.1f, it.hoverT);
                it.rt.localScale = Vector3.one * (1f + 0.03f * it.hoverT);
            }

            if (capturing) { CaptureKey(); return; }
            if (Time.unscaledTime - screenOpenTime < 0.08f) return;

            Vector2 dir = Vector2.zero;
            if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) dir = Vector2.up;
            else if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) dir = Vector2.down;
            else if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) dir = Vector2.left;
            else if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) dir = Vector2.right;
            float ax = 0, ay = 0;
            try { ax = Input.GetAxisRaw("Horizontal"); ay = Input.GetAxisRaw("Vertical"); } catch { }
            if (dir == Vector2.zero && Time.unscaledTime > padRepeat && (Mathf.Abs(ax) > 0.6f || Mathf.Abs(ay) > 0.6f))
            {
                dir = Mathf.Abs(ax) > Mathf.Abs(ay) ? new Vector2(Mathf.Sign(ax), 0) : new Vector2(0, Mathf.Sign(ay));
                padRepeat = Time.unscaledTime + 0.22f;
            }

            if (dir != Vector2.zero && items.Count > 0)
            {
                var cur = items[Mathf.Clamp(sel, 0, items.Count - 1)];
                if (dir.y == 0 && cur.adjust != null && cur.click == null) cur.adjust((int)dir.x);
                else Navigate(dir);
            }
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.JoystickButton0))
                if (sel >= 0 && sel < items.Count) Activate(items[sel]);
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.JoystickButton1) || Input.GetKeyDown(KeyCode.Backspace) || Input.GetKeyDown(KeyCode.JoystickButton7) || Binds.Pressed(Act.Pause))
                onBack?.Invoke();
        }
        float padRepeat;

        /// <summary>Ekrandaki konumlara göre en yakın öğeye geçer (liste ve ızgaralarda çalışır).</summary>
        void Navigate(Vector2 dir)
        {
            if (items.Count == 0) return;
            var cur = items[Mathf.Clamp(sel, 0, items.Count - 1)];
            Vector2 c = cur.rt.position;
            int best = -1; float bestScore = float.MaxValue;
            for (int i = 0; i < items.Count; i++)
            {
                if (i == sel || items[i].rt == null) continue;
                Vector2 d = (Vector2)items[i].rt.position - c;
                float along = Vector2.Dot(d, dir);
                if (along <= 1f) continue;
                float across = Mathf.Abs(dir.x != 0 ? d.y : d.x);
                if (dir.x != 0 && across > Mathf.Abs(along) * 1.2f) continue;
                float score = along + across * 2.5f;
                if (score < bestScore) { bestScore = score; best = i; }
            }
            if (best < 0)
            {
                // Kenardan sar: dikeyde listenin başı/sonu
                if (dir.y != 0) best = dir.y < 0 ? 0 : items.Count - 1;
                else return;
                if (best == sel) return;
            }
            sel = best;
            Sfx.Play("pickup", 0.2f, 0, 1.5f);
        }

        // ================================================================== Ana menü

        public void ShowTitle()
        {
            if (Game.I != null) Game.I.SetPaused(false);
            var s = OpenScreen("Kül Şövalyesi", "<i>Lanetli krallıkta her ölüm yeni bir başlangıçtır.</i>", 760, 720, null, false);
            float y = -170;
            Button(s, new Vector2(0, y), new Vector2(440, 72), "Yeni Koşu", () => { CloseMenu(); Game.I.NewRun(); }, 34); y -= 86;
            Button(s, new Vector2(0, y), new Vector2(440, 64), "Ayarlar", () => ShowSettings(ShowTitle)); y -= 76;
            Button(s, new Vector2(0, y), new Vector2(440, 64), "Kontroller", () => ShowControls(ShowTitle)); y -= 76;
            Button(s, new Vector2(0, y), new Vector2(440, 64), "İlerlemeyi Sıfırla", () => Confirm("İlerlemeyi sıfırla?", "Tüm kalıcı geliştirmeler, açılan silahlar ve istatistikler silinecek.", () => { Meta.ResetAll(); ShowTitle(); }, ShowTitle)); y -= 76;
            Button(s, new Vector2(0, y), new Vector2(440, 64), "Oyundan Çık", () => Confirm("Oyundan çık?", "", QuitGame, ShowTitle)); y -= 90;
            string stats = Meta.Runs > 0 ? $"Koşular: {Meta.Runs}   ·   Zaferler: {Meta.Wins}   ·   En yüksek lanet: {Meta.MaxDifficulty}" : "İlk koşun seni bekliyor.";
            Label(s, new Vector2(0, y), new Vector2(700, 40), stats, 22, new Color(0.6f, 0.58f, 0.55f));
            Label(s, new Vector2(0, y - 36), new Vector2(700, 40), $"Menüde gezin: Fare veya W/S + Enter   ·   Geri: Esc", 20, new Color(0.5f, 0.48f, 0.45f));
        }

        static void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ================================================================== Duraklatma

        public void OpenPause()
        {
            var g = Game.I;
            var run = g.run;
            float t = Time.time - run.startTime;
            var s = OpenScreen("Duraklatıldı", $"{g.biome.name}   ·   {(int)(t / 60):00}:{(int)(t % 60):00}   ·   {run.kills} leş   ·   <color=#ffd34d>{run.gold} altın</color>   ·   <color=#66c8ff>{run.ruh} ruh</color>", 820, 690, CloseMenu);
            float y = -170;
            Button(s, new Vector2(0, y), new Vector2(460, 70), "Devam Et", CloseMenu, 34); y -= 84;
            Button(s, new Vector2(0, y), new Vector2(460, 62), "Ayarlar", () => ShowSettings(OpenPause)); y -= 74;
            Button(s, new Vector2(0, y), new Vector2(460, 62), "Kontroller", () => ShowControls(OpenPause)); y -= 74;
            Button(s, new Vector2(0, y), new Vector2(460, 62), "Ana Menüye Dön", () => Confirm("Ana menüye dön?", "Bu koşu sona erecek. Harcanmamış ruhlar kaybolur.", ToMainMenu, OpenPause)); y -= 74;
            Button(s, new Vector2(0, y), new Vector2(460, 62), "Oyundan Çık", () => Confirm("Oyundan çık?", "Bu koşu kaydedilmez.", QuitGame, OpenPause)); y -= 84;
            Label(s, new Vector2(0, y), new Vector2(760, 40), $"{Binds.Name(Act.Pause)}: oyuna dön", 20, new Color(0.55f, 0.52f, 0.5f));
        }

        void ToMainMenu()
        {
            CloseMenu();
            Game.I.StopAllCoroutines();
            Game.I.AbandonRun();
            ShowTitle();
        }

        void Confirm(string title, string body, Action yes, Action no)
        {
            var s = OpenScreen(title, body, 700, 340, no, menuPausesGame);
            Button(s, new Vector2(-150, -230), new Vector2(240, 66), "Evet", yes);
            Button(s, new Vector2(150, -230), new Vector2(240, 66), "Hayır", no);
            sel = 1;
        }

        // ================================================================== Ayarlar

        public void ShowSettings(Action back)
        {
            var s = OpenScreen("Ayarlar", null, 860, 760, back, menuPausesGame);
            float y = -110, w = 720;
            Slider(s, y, w, "Ana ses", () => Settings.Master, v => Settings.Master = v); y -= 74;
            Slider(s, y, w, "Müzik", () => Settings.Music, v => Settings.Music = v); y -= 74;
            Slider(s, y, w, "Efektler", () => Settings.Effects, v => { Settings.Effects = v; }); y -= 74;
            Slider(s, y, w, "Ekran sarsıntısı", () => Settings.Shake, v => Settings.Shake = v); y -= 74;
            Toggle(s, y, w, "Hasar sayıları", () => Settings.DamageNumbers, v => Settings.DamageNumbers = v); y -= 74;
            Toggle(s, y, w, "Tam ekran", () => Settings.Fullscreen, v => Settings.Fullscreen = v); y -= 96;
            Button(s, new Vector2(0, y), new Vector2(320, 64), "Geri", () => back());
            Label(s, new Vector2(0, y - 46), new Vector2(760, 36), "Kaydırıcılar: fareyle sürükle veya ←/→", 20, new Color(0.55f, 0.52f, 0.5f));
        }

        // ================================================================== Kontroller

        public void ShowControls(Action back)
        {
            var s = OpenScreen("Kontroller", "Değiştirmek için bir tuşa tıkla, sonra yeni tuşa bas.  (Esc: vazgeç · Delete: boşalt)", 1180, 980, back, menuPausesGame);
            float y = -136;
            Label(s, new Vector2(-150, y + 6), new Vector2(400, 34), "Eylem", 22, new Color(0.6f, 0.56f, 0.5f), TextAlignmentOptions.Left).rectTransform.anchoredPosition = new Vector2(-250, y + 30);
            Label(s, new Vector2(150, y + 30), new Vector2(240, 34), "Tuş", 22, new Color(0.6f, 0.56f, 0.5f));
            Label(s, new Vector2(420, y + 30), new Vector2(240, 34), "Yedek", 22, new Color(0.6f, 0.56f, 0.5f));
            y -= 30;
            foreach (var b in Binds.All)
            {
                var bind = b;
                var name = Txt("Act", s, new Vector2(0.5f, 1), new Vector2(0, 0.5f), new Vector2(-520, y), new Vector2(520, 46), 26, TextAlignmentOptions.Left);
                name.text = bind.name;
                for (int i = 0; i < 2; i++)
                {
                    int idx = i;
                    Button(s, new Vector2(i == 0 ? 150 : 420, y), new Vector2(240, 46),
                        () => capturing && captureAct == bind.act && captureIndex == idx ? "<color=#ffd34d>Bir tuşa bas...</color>" : Binds.KeyName(idx == 0 ? bind.primary : bind.alt),
                        () => { capturing = true; captureAct = bind.act; captureIndex = idx; captureFrame = Time.frameCount; RefreshLabels(); }, 24);
                }
                y -= 52;
            }
            y -= 22;
            Button(s, new Vector2(-180, y), new Vector2(320, 60), "Varsayılanlar", () => { Binds.ResetDefaults(); RefreshLabels(); });
            Button(s, new Vector2(180, y), new Vector2(320, 60), "Geri", () => back());
        }

        void RefreshLabels()
        {
            foreach (var it in items) if (it.label != null && it.text != null) it.label.text = it.text();
        }

        void CaptureKey()
        {
            if (Time.frameCount <= captureFrame + 1) return;
            if (allKeys == null)
            {
                var list = new List<KeyCode>();
                foreach (KeyCode k in Enum.GetValues(typeof(KeyCode)))
                    if (k != KeyCode.None && (int)k < (int)KeyCode.JoystickButton0) list.Add(k);
                allKeys = list.ToArray();
            }
            if (Input.GetKeyDown(KeyCode.Escape)) { capturing = false; RefreshLabels(); return; }
            if (Input.GetKeyDown(KeyCode.Delete) || Input.GetKeyDown(KeyCode.Backspace))
            {
                Binds.Set(captureAct, captureIndex, KeyCode.None);
                capturing = false; RefreshLabels(); return;
            }
            foreach (var k in allKeys)
                if (Input.GetKeyDown(k))
                {
                    Binds.Set(captureAct, captureIndex, k);
                    capturing = false;
                    Sfx.Play("levelup", 0.4f, 0, 1.4f);
                    RefreshLabels();
                    RefreshAll();
                    return;
                }
        }

        // ================================================================== Ölüm / Zafer

        public void ShowDeath()
        {
            var run = Game.I.run;
            float t = Time.time - run.startTime;
            Sfx.Music("Darkness");
            var s = OpenScreen("<color=#ff5a4a>Öldün</color>", null, 860, 640, null);
            StatBlock(s, -120, new[]
            {
                ("Ulaşılan bölge", Game.I.biome.name),
                ("Süre", $"{(int)(t / 60):00}:{(int)(t % 60):00}"),
                ("Leş", run.kills.ToString()),
                ("Altın", run.gold.ToString()),
                ("Parşömenler", run.StatTotal.ToString()),
                ("Kaybedilen ruh", $"<color=#66c8ff>{run.ruh}</color>"),
            });
            Label(s, new Vector2(0, -420), new Vector2(760, 60), "İpucu: Ruhlarını Geçit'lerdeki Ruh Sunağı'nda harca; kalıcı güçler ve yeni silahlar aç.", 21, new Color(0.62f, 0.6f, 0.56f));
            Button(s, new Vector2(-170, -530), new Vector2(300, 68), "Yeniden Dene", () => { CloseMenu(); Game.I.NewRun(); }, 30);
            Button(s, new Vector2(170, -530), new Vector2(300, 68), "Ana Menü", ToMainMenu, 30);
        }

        public void ShowVictory()
        {
            var run = Game.I.run;
            float t = Time.time - run.startTime;
            Sfx.Music("Happy");
            var s = OpenScreen("<color=#ffd34d>Zafer</color>", "Kara Şövalye yenildi! Taht Salonu artık sessiz.", 860, 640, null);
            StatBlock(s, -150, new[]
            {
                ("Süre", $"{(int)(t / 60):00}:{(int)(t % 60):00}"),
                ("Leş", run.kills.ToString()),
                ("Lanet seviyesi", run.difficulty.ToString()),
                ("Yeni açılan", $"<color=#ff6a5a>Lanet {Meta.MaxDifficulty}</color>"),
            });
            Label(s, new Vector2(0, -400), new Vector2(760, 60), "Lanet seviyesini Başlangıç Hücresi'ndeki Lanet Taşı ile seçebilirsin.", 21, new Color(0.62f, 0.6f, 0.56f));
            Button(s, new Vector2(-170, -530), new Vector2(300, 68), "Yeni Koşu", () => { CloseMenu(); Game.I.NewRun(); }, 30);
            Button(s, new Vector2(170, -530), new Vector2(300, 68), "Ana Menü", ToMainMenu, 30);
        }

        void StatBlock(RectTransform s, float y, (string, string)[] rows)
        {
            foreach (var (k, v) in rows)
            {
                var a = Txt("K", s, new Vector2(0.5f, 1), new Vector2(1, 0.5f), new Vector2(-14, y), new Vector2(360, 40), 28, TextAlignmentOptions.Right, Muted);
                a.text = k;
                var b = Txt("V", s, new Vector2(0.5f, 1), new Vector2(0, 0.5f), new Vector2(14, y), new Vector2(360, 40), 28, TextAlignmentOptions.Left, Color.white);
                b.text = "<b>" + v + "</b>";
                y -= 44;
            }
        }

        // ================================================================== Ruh Sunağı (kalıcı güç ağacı)

        public void OpenAltar()
        {
            var run = Game.I.run;
            int keepSel = MenuOpen ? sel : 0;
            var s = OpenScreen("Ruh Sunağı", $"<size=130%><color=#66c8ff>{run.ruh} Ruh</color></size>     Geliştirmeler kalıcıdır. Harcanmayan ruhlar ölünce kaybolur!", 1500, 930, CloseMenu);

            Label(s, new Vector2(0, -122), new Vector2(1400, 40), "<b>KALICI GÜÇLER</b>", 26, Gold);
            float cw = 330, ch = 220, gap = 18;
            int n = Meta.Upgrades.Count;
            float x0 = -(n * cw + (n - 1) * gap) / 2f + cw / 2f;
            for (int i = 0; i < n; i++)
            {
                var up = Meta.Upgrades[i];
                Card(s, new Vector2(x0 + i * (cw + gap), -280), new Vector2(cw, ch), UpgradeIcon(up.id), new Color(0.45f, 0.75f, 1f),
                    () => up.name, () => up.desc, () => Pips(up.Level, up.costs.Length),
                    () => up.Maxed ? "<color=#7f7>TAMAMLANDI</color>" : $"<color=#66c8ff>{up.NextCost} Ruh</color>",
                    () => !up.Maxed && Game.I.run.ruh >= up.NextCost,
                    () =>
                    {
                        if (up.Maxed || Game.I.run.ruh < up.NextCost) { Sfx.Play("denied", 0.6f); return; }
                        Game.I.run.ruh -= up.NextCost;
                        Meta.BuyUpgrade(up);
                        Sfx.Play("levelup", 0.8f);
                        ApplyMetaNow(up.id);
                        OpenAltar();
                    });
            }

            Label(s, new Vector2(0, -420), new Vector2(1400, 40), "<b>SİLAH PLANLARI</b>   <size=80%><color=#9a948c>Açılan planlar sandıklarda ve dükkânlarda çıkmaya başlar</color></size>", 26, Gold);
            var locked = WeaponLibrary.All.FindAll(w => !w.unlockedByDefault);
            int m = locked.Count;
            float bw = 270, bh = 250;
            float bx0 = -(m * bw + (m - 1) * gap) / 2f + bw / 2f;
            for (int i = 0; i < m; i++)
            {
                var wd = locked[i];
                Card(s, new Vector2(bx0 + i * (bw + gap), -592), new Vector2(bw, bh), WeaponLibrary.Icon(wd), wd.iconTint,
                    () => wd.name, () => wd.desc, () => $"<color=#{ColorUtility.ToHtmlStringRGB(StatColors.Of(wd.color))}>{StatColors.Name(wd.color)}</color>",
                    () => Meta.IsUnlocked(wd.id) ? "<color=#7f7>AÇIK</color>" : $"<color=#66c8ff>{wd.unlockCost} Ruh</color>",
                    () => !Meta.IsUnlocked(wd.id) && Game.I.run.ruh >= wd.unlockCost,
                    () =>
                    {
                        if (Meta.IsUnlocked(wd.id) || Game.I.run.ruh < wd.unlockCost) { Sfx.Play("denied", 0.6f); return; }
                        Game.I.run.ruh -= wd.unlockCost;
                        Meta.Unlock(wd.id);
                        Sfx.Play("levelup", 0.8f);
                        OpenAltar();
                    }, true);
            }
            Button(s, new Vector2(0, -860), new Vector2(300, 60), "Kapat", CloseMenu);
            sel = Mathf.Clamp(keepSel, 0, items.Count - 1);
        }

        static string Pips(int level, int max)
        {
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < max; i++) sb.Append(i < level ? "<color=#ffd34d>■</color> " : "<color=#4a4550>■</color> ");
            return sb.ToString();
        }

        Sprite UpgradeIcon(string id)
        {
            var a = GameAssets.I;
            string key = id == "flask" ? "Wine Bottle" : id == "vitality" ? null : id == "gold" ? "Gunny Bag 02" : "Heavy Sword";
            if (key == null) return a != null ? a.heartSprite : null;
            return a != null ? a.Sprite(key) : null;
        }

        void Card(RectTransform parent, Vector2 pos, Vector2 size, Sprite icon, Color iconTint,
                  Func<string> title, Func<string> desc, Func<string> extra, Func<string> cost, Func<bool> affordable, Action buy, bool compact = false)
        {
            var bg = Img("Card", parent, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), pos, size, Color.white, UiSprites.Button);
            bg.type = Image.Type.Sliced; bg.raycastTarget = true; bg.pixelsPerUnitMultiplier = 0.6f;
            var rt = bg.rectTransform;
            var ic = Img("Icon", rt, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -12), new Vector2(64, 64), iconTint, icon != null ? icon : RuntimeSprites.Glow);
            ic.preserveAspect = true;
            var t = Txt("T", rt, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -80), new Vector2(size.x - 20, 34), 25, TextAlignmentOptions.Center);
            t.fontStyle = FontStyles.Bold; t.text = title();
            var d = Txt("D", rt, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -110), new Vector2(size.x - 24, size.y - 190), 18, TextAlignmentOptions.Top, Muted);
            d.enableAutoSizing = true; d.fontSizeMin = 13; d.fontSizeMax = 18;
            d.text = desc();
            d.outlineWidth = 0.1f;
            var e = Txt("E", rt, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(size.x - 20, 30), 22, TextAlignmentOptions.Center);
            e.text = extra();
            var c = Txt("C", rt, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 8), new Vector2(size.x - 20, 32), 24, TextAlignmentOptions.Center);
            c.text = cost();
            var it = AddItem(rt, bg, null, null, buy);
            it.normal = affordable() ? new Color(0.2f, 0.18f, 0.26f, 0.97f) : new Color(0.13f, 0.12f, 0.15f, 0.95f);
            it.hover = affordable() ? new Color(0.5f, 0.34f, 0.14f, 1f) : new Color(0.3f, 0.2f, 0.2f, 1f);
            bg.color = it.normal;
        }

        void ApplyMetaNow(string id)
        {
            var run = Game.I.run;
            if (id == "flask") { run.flaskMax++; run.flask++; }
            if (id == "vitality") Game.I.OnStatsChanged(true);
            if (id == "gold") run.gold += 75;
        }
    }
}
