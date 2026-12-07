using System.Collections.Generic;
using UnityEngine;

namespace Rogue
{
    public enum WeaponKind
    {
        // Silahlar
        Sword, Daggers, Spear, Hammer, Bow, FireStaff, Shield,
        // Yetenekler
        Bomb, FreezeBomb, Turret, Knives, Heal
    }

    public class WeaponDef
    {
        public string id;
        public string name;
        public string desc;
        public string critText;
        public WeaponKind kind;
        public bool isSkill;
        public StatColor color;
        public float damage;
        public float cooldown;
        public string icon;       // Cainos sprite adı (boşsa runtime sprite)
        public Color iconTint = Color.white;
        public bool unlockedByDefault = true;
        public int unlockCost;    // kalıcı kilit açma bedeli (Ruh)
        public int basePrice;     // dükkân fiyatı (altın)

        public string Title(int tier) => tier > 0 ? name + " " + new string('+', tier) : name;
    }

    /// <summary>Bir silahın düşen/alınan örneği (kademe = güç seviyesi).</summary>
    public class ItemInstance
    {
        public WeaponDef def;
        public int tier;
        public ItemInstance(WeaponDef def, int tier) { this.def = def; this.tier = Mathf.Max(0, tier); }
        public float TierMult => 1f + 0.3f * tier;
        public string Title => def.Title(tier);
    }

    public static class WeaponLibrary
    {
        public static readonly List<WeaponDef> All = new List<WeaponDef>
        {
            new WeaponDef { id = "sword", name = "Paslı Kılıç", kind = WeaponKind.Sword, color = StatColor.Kuvvet, damage = 14,
                desc = "Dengeli 3 vuruşluk kombo.", critText = "Kombonun son vuruşu kritik.", icon = "Knight/sword", basePrice = 60 },
            new WeaponDef { id = "daggers", name = "İkiz Hançer", kind = WeaponKind.Daggers, color = StatColor.Ustalik, damage = 8,
                desc = "Çok hızlı 4'lü kombo, kanama uygular.", critText = "Arkadan vuruşlar kritik.", icon = "Thief/dagger", iconTint = new Color(0.8f,0.8f,1f), basePrice = 70 },
            new WeaponDef { id = "spear", name = "Uzun Mızrak", kind = WeaponKind.Spear, color = StatColor.Kuvvet, damage = 17,
                desc = "Uzun menzilli dürtme. İleri hamle yapar.", critText = "3. vuruş kritik ve deler.", icon = "army/spear", basePrice = 80 },
            new WeaponDef { id = "hammer", name = "Savaş Çekici", kind = WeaponKind.Hammer, color = StatColor.Dayaniklilik, damage = 34,
                desc = "Yavaş ama yıkıcı. Yere vurunca şok dalgası, sersemletir.", critText = "Sersemlemiş/donmuş hedeflere kritik.", icon = "Hammer",
                unlockedByDefault = false, unlockCost = 30, basePrice = 110 },
            new WeaponDef { id = "bow", name = "Avcı Yayı", kind = WeaponKind.Bow, color = StatColor.Ustalik, damage = 13,
                desc = "Hızlı ok atışı.", critText = "Uzaktaki (7m+) hedeflere kritik.", icon = "Peasant/bow", basePrice = 70 },
            new WeaponDef { id = "firestaff", name = "Kor Asası", kind = WeaponKind.FireStaff, color = StatColor.Ustalik, damage = 11,
                desc = "Hedef arayan ateş topu, yakar.", critText = "Yanan hedeflere kritik.", icon = "Priest/weapon", iconTint = new Color(1f,0.75f,0.5f),
                unlockedByDefault = false, unlockCost = 35, basePrice = 110 },
            new WeaponDef { id = "shield", name = "Meşe Kalkan", kind = WeaponKind.Shield, color = StatColor.Dayaniklilik, damage = 16,
                desc = "Basılı tut: blok. Tam zamanında: parry (mermileri yansıtır, sersemletir).", critText = "Parry sonrası karşı saldırı kritik.",
                icon = "Knight/shield", iconTint = Color.white, basePrice = 70 },

            new WeaponDef { id = "bomb", name = "Barut Bombası", kind = WeaponKind.Bomb, isSkill = true, color = StatColor.Kuvvet, damage = 38, cooldown = 9,
                desc = "Seken bomba, alan hasarı.", icon = "Pot 01", basePrice = 60 },
            new WeaponDef { id = "freeze", name = "Buz Kesesi", kind = WeaponKind.FreezeBomb, isSkill = true, color = StatColor.Ustalik, damage = 8, cooldown = 14,
                desc = "Alandaki düşmanları 3 sn dondurur.", icon = "Gunny Bag 01", iconTint = new Color(0.6f,0.85f,1f),
                unlockedByDefault = false, unlockCost = 25, basePrice = 80 },
            new WeaponDef { id = "turret", name = "Okçu Kulesi", kind = WeaponKind.Turret, isSkill = true, color = StatColor.Ustalik, damage = 7, cooldown = 16,
                desc = "Yere kule kurar, 10 sn boyunca ok atar.", icon = "Archert Target", basePrice = 90,
                unlockedByDefault = false, unlockCost = 40 },
            new WeaponDef { id = "knives", name = "Bıçak Yelpazesi", kind = WeaponKind.Knives, isSkill = true, color = StatColor.Kuvvet, damage = 9, cooldown = 6,
                desc = "5 bıçağı yelpaze şeklinde fırlatır, kanatır.", icon = "Axe", basePrice = 60 },
            new WeaponDef { id = "heal", name = "Şifa Muskası", kind = WeaponKind.Heal, isSkill = true, color = StatColor.Dayaniklilik, damage = 0, cooldown = 30,
                desc = "Canın %25'ini yeniler.", icon = "Stone of Recall", basePrice = 90,
                unlockedByDefault = false, unlockCost = 30 },
        };

        public static WeaponDef Get(string id) => All.Find(w => w.id == id);

        public static bool IsUnlocked(WeaponDef w) => w.unlockedByDefault || Meta.IsUnlocked(w.id);

        public static WeaponDef RandomDrop(bool? skill = null, string excludeId = null)
        {
            var pool = All.FindAll(w => IsUnlocked(w) && (skill == null || w.isSkill == skill.Value) && w.id != excludeId && w.id != "sword");
            if (pool.Count == 0) pool = All.FindAll(w => IsUnlocked(w));
            return Util.Pick(pool);
        }

        public static Sprite Icon(WeaponDef def)
        {
            var a = GameAssets.I;
            Sprite s = a != null && !string.IsNullOrEmpty(def.icon) ? a.Sprite(def.icon) : null;
            return s != null ? s : RuntimeSprites.Circle;
        }
    }
}
