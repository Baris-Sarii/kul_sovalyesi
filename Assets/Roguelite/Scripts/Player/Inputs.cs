using System.Collections.Generic;
using UnityEngine;

namespace Rogue
{
    /// <summary>Oyuncunun yapabildiği eylemler (yeniden atanabilir).</summary>
    public enum Act { Left, Right, Down, Interact, Jump, Roll, Attack1, Attack2, Shield, Skill1, Skill2, Flask, Map, Pause }

    /// <summary>
    /// Yeniden atanabilir tuşlar. Her eylemin bir birincil ve bir yedek tuşu vardır; PlayerPrefs'te saklanır.
    /// Varsayılan düzen sol el WASD + çevresi, sağ el fare:
    ///   A/D hareket · S aşağı · W etkileşim · Space zıpla · Shift yuvarlan
    ///   Sol tık birincil silah · Sağ tık ikincil silah · F kalkan (parry)
    ///   Q / E yetenekler · R iksir · Tab harita · Esc menü
    /// </summary>
    public static class Binds
    {
        public class Bind { public Act act; public string name; public KeyCode primary, alt; public KeyCode defPrimary, defAlt; }

        public static readonly List<Bind> All = new List<Bind>();
        static readonly Dictionary<Act, Bind> map = new Dictionary<Act, Bind>();
        const string P = "rogue_key_";

        static Binds()
        {
            Add(Act.Left, "Sola git", KeyCode.A, KeyCode.LeftArrow);
            Add(Act.Right, "Sağa git", KeyCode.D, KeyCode.RightArrow);
            Add(Act.Down, "Aşağı / platformdan in", KeyCode.S, KeyCode.DownArrow);
            Add(Act.Interact, "Etkileşim (al, aç, kapı)", KeyCode.W, KeyCode.UpArrow);
            Add(Act.Jump, "Zıpla", KeyCode.Space, KeyCode.None);
            Add(Act.Roll, "Yuvarlan", KeyCode.LeftShift, KeyCode.None);
            Add(Act.Attack1, "Birincil silah", KeyCode.Mouse0, KeyCode.J);
            Add(Act.Attack2, "İkincil silah", KeyCode.Mouse1, KeyCode.K);
            Add(Act.Shield, "Kalkan / Parry", KeyCode.F, KeyCode.Mouse2);
            Add(Act.Skill1, "1. yetenek", KeyCode.Q, KeyCode.None);
            Add(Act.Skill2, "2. yetenek", KeyCode.E, KeyCode.None);
            Add(Act.Flask, "Şifa iksiri", KeyCode.R, KeyCode.None);
            Add(Act.Map, "Harita (basılı tut)", KeyCode.Tab, KeyCode.M);
            Add(Act.Pause, "Menü / Duraklat", KeyCode.Escape, KeyCode.P);
            Load();
        }

        static void Add(Act a, string name, KeyCode p, KeyCode alt)
        {
            var b = new Bind { act = a, name = name, primary = p, alt = alt, defPrimary = p, defAlt = alt };
            All.Add(b);
            map[a] = b;
        }

        public static Bind Get(Act a) => map[a];

        static void Load()
        {
            foreach (var b in All)
            {
                b.primary = (KeyCode)PlayerPrefs.GetInt(P + b.act + "_0", (int)b.defPrimary);
                b.alt = (KeyCode)PlayerPrefs.GetInt(P + b.act + "_1", (int)b.defAlt);
            }
        }

        public static void Set(Act a, int index, KeyCode key)
        {
            var b = map[a];
            // Aynı tuş başka bir eylemdeyse oradan kaldır (çakışma olmasın)
            if (key != KeyCode.None)
                foreach (var o in All)
                {
                    if (o.primary == key && !(o == b && index == 0)) o.primary = KeyCode.None;
                    if (o.alt == key && !(o == b && index == 1)) o.alt = KeyCode.None;
                }
            if (index == 0) b.primary = key; else b.alt = key;
            if (a == Act.Pause && b.primary == KeyCode.None) b.primary = KeyCode.Escape;
            Save();
        }

        public static void ResetDefaults()
        {
            foreach (var b in All) { b.primary = b.defPrimary; b.alt = b.defAlt; }
            Save();
        }

        static void Save()
        {
            foreach (var b in All)
            {
                PlayerPrefs.SetInt(P + b.act + "_0", (int)b.primary);
                PlayerPrefs.SetInt(P + b.act + "_1", (int)b.alt);
            }
            PlayerPrefs.Save();
        }

        public static bool Held(Act a) { var b = map[a]; return K(b.primary) || K(b.alt); }
        public static bool Pressed(Act a) { var b = map[a]; return KD(b.primary) || KD(b.alt); }
        static bool K(KeyCode k) => k != KeyCode.None && Input.GetKey(k);
        static bool KD(KeyCode k) => k != KeyCode.None && Input.GetKeyDown(k);

        /// <summary>Ekranda gösterilecek kısa tuş adı (ör. "Sol Tık", "Shift").</summary>
        public static string KeyName(KeyCode k)
        {
            switch (k)
            {
                case KeyCode.None: return "—";
                case KeyCode.Mouse0: return "Sol Tık";
                case KeyCode.Mouse1: return "Sağ Tık";
                case KeyCode.Mouse2: return "Orta Tık";
                case KeyCode.Mouse3: return "Fare 4";
                case KeyCode.Mouse4: return "Fare 5";
                case KeyCode.LeftShift: return "Sol Shift";
                case KeyCode.RightShift: return "Sağ Shift";
                case KeyCode.LeftControl: return "Sol Ctrl";
                case KeyCode.RightControl: return "Sağ Ctrl";
                case KeyCode.LeftAlt: return "Sol Alt";
                case KeyCode.Space: return "Space";
                case KeyCode.Escape: return "Esc";
                case KeyCode.Return: return "Enter";
                case KeyCode.UpArrow: return "↑";
                case KeyCode.DownArrow: return "↓";
                case KeyCode.LeftArrow: return "←";
                case KeyCode.RightArrow: return "→";
                case KeyCode.Tab: return "Tab";
                case KeyCode.CapsLock: return "Caps";
                case KeyCode.BackQuote: return "`";
            }
            string s = k.ToString();
            if (s.StartsWith("Alpha")) return s.Substring(5);
            if (s.StartsWith("Keypad")) return "Num " + s.Substring(6);
            return s;
        }

        /// <summary>Eylemin birincil tuş adı (yoksa yedek).</summary>
        public static string Name(Act a)
        {
            var b = map[a];
            return KeyName(b.primary != KeyCode.None ? b.primary : b.alt);
        }

        /// <summary>Komut istemi için kısa etiket: [W]</summary>
        public static string Tag(Act a) => $"<color=#ffd34d>[{Name(a)}]</color>";
    }

    /// <summary>Oyun mantığının kullandığı giriş sorguları (klavye/fare atamaları + gamepad).</summary>
    public static class Inputs
    {
        static bool enabled = true;
        static int blockFrame = -1;
        public static bool Enabled { get => enabled && Time.frameCount > blockFrame; set => enabled = value; }
        /// <summary>Menü kapanırken aynı tuş basışının oyuna da geçmesini engeller.</summary>
        public static void BlockThisFrame() => blockFrame = Time.frameCount + 1;

        /// <summary>Silah alırken yuva seçimi gibi durumlarda saldırı girişleri tüketilir.</summary>
        public static bool AttacksSuppressed;

        public static float Horizontal
        {
            get
            {
                if (!Enabled) return 0;
                float h = 0;
                if (Binds.Held(Act.Left)) h -= 1;
                if (Binds.Held(Act.Right)) h += 1;
                if (h == 0)
                {
                    float axis = SafeAxis("Horizontal");
                    if (Mathf.Abs(axis) > 0.3f) h = Mathf.Sign(axis);
                }
                return h;
            }
        }

        public static bool Down => Enabled && (Binds.Held(Act.Down) || SafeAxis("Vertical") < -0.5f);
        public static bool Up => Enabled && (Binds.Held(Act.Interact) || SafeAxis("Vertical") > 0.5f);

        public static bool JumpPressed => Enabled && (Binds.Pressed(Act.Jump) || Input.GetKeyDown(KeyCode.JoystickButton0));
        public static bool JumpHeld => Enabled && (Binds.Held(Act.Jump) || Input.GetKey(KeyCode.JoystickButton0));
        public static bool RollPressed => Enabled && (Binds.Pressed(Act.Roll) || Input.GetKeyDown(KeyCode.JoystickButton1));

        public static bool Attack1Pressed => Enabled && !AttacksSuppressed && (Binds.Pressed(Act.Attack1) || Input.GetKeyDown(KeyCode.JoystickButton2));
        public static bool Attack1Held => Enabled && !AttacksSuppressed && (Binds.Held(Act.Attack1) || Input.GetKey(KeyCode.JoystickButton2));
        public static bool Attack2Pressed => Enabled && !AttacksSuppressed && (Binds.Pressed(Act.Attack2) || Input.GetKeyDown(KeyCode.JoystickButton3));
        public static bool Attack2Held => Enabled && !AttacksSuppressed && (Binds.Held(Act.Attack2) || Input.GetKey(KeyCode.JoystickButton3));
        public static bool ShieldPressed => Enabled && Binds.Pressed(Act.Shield);
        public static bool ShieldHeld => Enabled && Binds.Held(Act.Shield);
        public static bool Skill1Pressed => Enabled && !AttacksSuppressed && (Binds.Pressed(Act.Skill1) || Input.GetKeyDown(KeyCode.JoystickButton4));
        public static bool Skill2Pressed => Enabled && !AttacksSuppressed && (Binds.Pressed(Act.Skill2) || Input.GetKeyDown(KeyCode.JoystickButton5));
        public static bool FlaskPressed => Enabled && (Binds.Pressed(Act.Flask) || Input.GetKeyDown(KeyCode.JoystickButton6));
        public static bool InteractPressed => Enabled && (Binds.Pressed(Act.Interact) || Input.GetKeyDown(KeyCode.JoystickButton8));
        public static bool PausePressed => Binds.Pressed(Act.Pause) || Input.GetKeyDown(KeyCode.JoystickButton7);
        public static bool MapHeld => Enabled && Binds.Held(Act.Map);

        // Yuva seçimi için ham (bastırılmamış) girişler
        public static bool RawAttack1 => Binds.Pressed(Act.Attack1) || Input.GetKeyDown(KeyCode.JoystickButton2);
        public static bool RawAttack2 => Binds.Pressed(Act.Attack2) || Input.GetKeyDown(KeyCode.JoystickButton3);
        public static bool RawSkill1 => Binds.Pressed(Act.Skill1) || Input.GetKeyDown(KeyCode.JoystickButton4);
        public static bool RawSkill2 => Binds.Pressed(Act.Skill2) || Input.GetKeyDown(KeyCode.JoystickButton5);

        static float SafeAxis(string name)
        {
            try { return Input.GetAxisRaw(name); }
            catch { return 0; }
        }
    }
}
