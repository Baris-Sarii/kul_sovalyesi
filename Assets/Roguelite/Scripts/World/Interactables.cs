using System.Collections.Generic;
using UnityEngine;

namespace Rogue
{
    // ====================================================================== Toplanabilirler

    /// <summary>Altın, ruh, yiyecek: fiziksel düşer, oyuncuya mıknatısla çekilir.</summary>
    public class Pickup : MonoBehaviour
    {
        public enum Kind { Gold, Ruh, Food }
        public Kind kind;
        public int value;
        float magnetDelay;
        float magnetRange;
        Rigidbody2D rb;
        bool collected;

        static Pickup Make(Vector3 pos, Sprite sprite, Color color, float scale, Kind kind, int value, float magnetRange, bool physics)
        {
            var sr = Util.MakeSprite(kind.ToString(), sprite, Game.I != null ? Game.I.LevelRoot : null, pos, color, 70, scale);
            var p = sr.gameObject.AddComponent<Pickup>();
            p.kind = kind;
            p.value = value;
            p.magnetRange = magnetRange;
            p.magnetDelay = Time.time + 0.45f;
            sr.gameObject.layer = Layers.Pickup;
            if (physics)
            {
                var c = sr.gameObject.AddComponent<CircleCollider2D>();
                c.radius = 0.15f / scale;
                c.sharedMaterial = new PhysicsMaterial2D("Bouncy") { bounciness = 0.45f, friction = 0.6f };
                p.rb = sr.gameObject.AddComponent<Rigidbody2D>();
                p.rb.gravityScale = 3f;
                p.rb.linearVelocity = new Vector2(Random.Range(-4f, 4f), Random.Range(6f, 10f));
                p.rb.freezeRotation = true;
            }
            return p;
        }

        public static void SpawnGold(Vector3 pos, int value)
        {
            var sprite = GameAssets.I != null && GameAssets.I.coinSprite != null ? GameAssets.I.coinSprite : RuntimeSprites.Circle;
            Make(pos, sprite, GameAssets.I != null && GameAssets.I.coinSprite != null ? Color.white : new Color(1f, 0.85f, 0.2f), 0.55f, Kind.Gold, value, 3.5f, true);
        }

        public static void SpawnRuh(Vector3 pos)
        {
            var p = Make(pos, RuntimeSprites.Glow, new Color(0.35f, 0.75f, 1f, 0.95f), 0.55f, Kind.Ruh, 1, 7f, true);
            Util.MakeSprite("Core", RuntimeSprites.Circle, p.transform, p.transform.position, new Color(0.85f, 0.95f, 1f), 71, 0.35f);
        }

        public static void SpawnFood(Vector3 pos)
        {
            string[] foods = { "Apple", "Bread" };
            var sprite = GameAssets.I != null ? GameAssets.I.Sprite(Util.Pick(foods)) : null;
            if (sprite == null && GameAssets.I != null) sprite = GameAssets.I.heartSprite;
            Make(pos, sprite != null ? sprite : RuntimeSprites.Circle, Color.white, 1.5f, Kind.Food, 25, 0f, true);
        }

        public static void SpawnScroll(Vector3 pos, StatColor color)
        {
            ScrollPickup.Spawn(pos, color);
        }

        void Update()
        {
            if (collected || PlayerController.I == null || PlayerController.I.dead) return;
            var player = PlayerController.I;
            Vector2 target = (Vector2)player.transform.position + Vector2.up * 0.9f;
            Vector2 to = target - (Vector2)transform.position;
            float d = to.magnitude;

            if (kind == Kind.Ruh) transform.localScale = Vector3.one * (0.55f + Mathf.Sin(Time.time * 6f) * 0.06f);

            if (Time.time > magnetDelay && magnetRange > 0 && d < magnetRange)
            {
                if (rb != null) { Destroy(rb); rb = null; var c = GetComponent<Collider2D>(); if (c) Destroy(c); }
                float speed = Mathf.Lerp(22f, 6f, d / magnetRange);
                transform.position += (Vector3)(to.normalized * speed * Time.deltaTime);
            }
            if (d < 0.75f && Time.time > magnetDelay - 0.25f) Collect(player);
        }

        void Collect(PlayerController player)
        {
            var run = Game.I.run;
            switch (kind)
            {
                case Kind.Gold:
                    run.gold += value;
                    Sfx.Play("gold", 0.35f, 0.15f);
                    break;
                case Kind.Ruh:
                    run.ruh += value;
                    Sfx.Play("pickup", 0.45f, 0.1f, 1.5f);
                    Fx.Glow(transform.position, 1f, new Color(0.4f, 0.8f, 1f, 0.6f), 0.25f);
                    break;
                case Kind.Food:
                    if (player.hp >= player.maxHp) return;
                    player.Heal(player.maxHp * value / 100f);
                    Sfx.Play("heal", 0.8f);
                    break;
            }
            collected = true;
            Destroy(gameObject);
        }
    }

    // ====================================================================== Etkileşim

    public abstract class Interactable : MonoBehaviour
    {
        public static readonly List<Interactable> All = new List<Interactable>();
        public float range = 1.6f;
        public virtual bool Available => true;
        public abstract string Prompt { get; }
        /// <summary>key: 0 = etkileşim tuşu; 1/2 = yuva seçimi (silahlar için)</summary>
        public abstract void Interact(int key);
        public virtual bool HasSecondary => false;
        protected virtual void OnEnable() { All.Add(this); }
        protected virtual void OnDisable() { All.Remove(this); }

        public static Interactable Nearest(Vector2 from)
        {
            Interactable best = null;
            float bd = float.MaxValue;
            foreach (var i in All)
            {
                if (i == null || !i.Available) continue;
                Vector2 d = (Vector2)i.transform.position - from;
                if (Mathf.Abs(d.x) > i.range || d.y < -1.2f || d.y > 2.4f) continue;
                if (Mathf.Abs(d.x) < bd) { bd = Mathf.Abs(d.x); best = i; }
            }
            return best;
        }
    }

    /// <summary>Yerde duran silah/yetenek. F = 1. yuva, G = 2. yuva. Değiştirilen eşya yere bırakılır. Fiyatı varsa dükkân malıdır.</summary>
    public class WeaponPickup : Interactable
    {
        public ItemInstance item;
        public int price;
        SpriteRenderer icon, glow;
        TMPro.TextMeshPro priceText;
        Vector3 basePos;

        public static WeaponPickup Spawn(Vector3 feet, ItemInstance item, int price = 0)
        {
            var go = new GameObject("WeaponPickup");
            go.transform.SetParent(Game.I.LevelRoot, false);
            go.transform.position = feet;
            var wp = go.AddComponent<WeaponPickup>();
            wp.item = item;
            wp.price = price;
            wp.glow = Util.MakeSprite("Glow", RuntimeSprites.Glow, go.transform, feet + Vector3.up * 1.4f, StatColors.Of(item.def.color) * new Color(1, 1, 1, 0.55f), 21, 1.8f);
            wp.icon = Util.MakeSprite("Icon", WeaponLibrary.Icon(item.def), go.transform, feet + Vector3.up * 1.4f, item.def.iconTint, 22, 1.4f);
            if (price > 0)
            {
                var t = new GameObject("Price");
                t.transform.SetParent(go.transform, false);
                t.transform.position = feet + Vector3.up * 2.4f;
                wp.priceText = t.AddComponent<TMPro.TextMeshPro>();
                wp.priceText.fontSize = 3.5f;
                wp.priceText.alignment = TMPro.TextAlignmentOptions.Center;
                wp.priceText.sortingOrder = 80;
                wp.priceText.outlineWidth = 0.2f;
                wp.priceText.outlineColor = new Color32(0, 0, 0, 255);
            }
            wp.Refresh();
            return wp;
        }

        void Refresh()
        {
            if (item == null) { Destroy(gameObject); return; }
            icon.sprite = WeaponLibrary.Icon(item.def);
            icon.color = item.def.iconTint;
            glow.color = StatColors.Of(item.def.color) * new Color(1, 1, 1, 0.55f);
            if (priceText != null)
            {
                bool afford = Game.I.run.gold >= price;
                priceText.text = price + " altın";
                priceText.color = afford ? new Color(1f, 0.85f, 0.3f) : new Color(0.7f, 0.4f, 0.4f);
            }
            basePos = icon.transform.localPosition;
        }

        void Update()
        {
            if (icon != null) icon.transform.localPosition = basePos + Vector3.up * Mathf.Sin(Time.time * 2.5f) * 0.12f;
            if (priceText != null && Time.frameCount % 15 == 0) priceText.color = Game.I.run.gold >= price ? new Color(1f, 0.85f, 0.3f) : new Color(0.7f, 0.4f, 0.4f);
        }

        /// <summary>Şu an yuva seçimi bekleyen silah (iki yuva da doluyken).</summary>
        public static WeaponPickup Choosing;

        string SlotName(int i)
        {
            var run = Game.I.run;
            var cur = item.def.isSkill ? run.skills[i] : run.weapons[i];
            return cur != null ? cur.Title : "boş";
        }

        public override string Prompt
        {
            get
            {
                var d = item.def;
                if (Choosing == this)
                {
                    var k0 = d.isSkill ? Act.Skill1 : Act.Attack1;
                    var k1 = d.isSkill ? Act.Skill2 : Act.Attack2;
                    return $"<b>{item.Title}</b> hangi yuvaya?\n{Binds.Tag(k0)} {SlotName(0)} yerine     {Binds.Tag(k1)} {SlotName(1)} yerine\n<size=80%>{Binds.Tag(Act.Interact)} vazgeç</size>";
                }
                string head = $"<b>{item.Title}</b>  <color=#{ColorUtility.ToHtmlStringRGB(StatColors.Of(d.color))}>[{StatColors.Name(d.color)}]</color>";
                float dmg = d.damage * item.TierMult * Game.I.run.StatMult(d.color);
                string stats = d.kind == WeaponKind.Heal ? "" : $"  Hasar: {Mathf.RoundToInt(dmg)}";
                if (d.isSkill) stats += $"  Bekleme: {d.cooldown:0}sn";
                string crit = string.IsNullOrEmpty(d.critText) ? "" : $"\n<color=#ffd34d>Kritik:</color> {d.critText}";
                string cost = price > 0 ? $"   <color=#ffd34d>{price} altın</color>" : "";
                string verb = price > 0 ? "Satın al" : "Al";
                return $"{head}{stats}{cost}\n{d.desc}{crit}\n<size=80%>{Binds.Tag(Act.Interact)} {verb}</size>";
            }
        }

        public override void Interact(int key)
        {
            var run = Game.I.run;
            if (price > 0 && run.gold < price) { Sfx.Play("denied", 0.6f); Fx.Text(transform.position + Vector3.up * 2.8f, "Yetersiz altın", new Color(1f, 0.4f, 0.4f), 3.5f, 0.8f); return; }
            var slots = item.def.isSkill ? run.skills : run.weapons;
            int slot;
            if (key == 1 || key == 2) slot = key - 1;
            else if (slots[0] == null) slot = 0;
            else if (slots[1] == null) slot = 1;
            else { Choosing = this; Sfx.Play("pickup", 0.4f, 0, 1.3f); return; }
            Choosing = null;
            if (price > 0)
            {
                run.gold -= price;
                price = 0;
                if (priceText != null) Destroy(priceText.gameObject);
                Sfx.Play("buy", 0.8f);
            }
            var old = slots[slot];
            slots[slot] = item;
            Sfx.Play("pickup", 0.8f);
            Fx.Glow(transform.position + Vector3.up * 1.4f, 2f, StatColors.Of(item.def.color), 0.35f);
            Game.I.OnEquipmentChanged();
            if (old == null) { Destroy(gameObject); return; }
            item = old;
            Refresh();
        }

        protected override void OnDisable() { base.OnDisable(); if (Choosing == this) Choosing = null; }
    }

    /// <summary>Güç parşömeni: bir istatistik rengini +1 artırır ve canı yükseltir.</summary>
    public class ScrollPickup : Interactable
    {
        public StatColor color;
        SpriteRenderer sr;

        public static ScrollPickup Spawn(Vector3 pos, StatColor color)
        {
            var hit = Physics2D.Raycast(pos + Vector3.up * 0.5f, Vector2.down, 10f, Layers.GroundMask);
            Vector3 feet = hit.collider != null ? (Vector3)hit.point : pos;
            var go = new GameObject("Scroll");
            go.transform.SetParent(Game.I.LevelRoot, false);
            go.transform.position = feet;
            var s = go.AddComponent<ScrollPickup>();
            s.color = color;
            Util.MakeSprite("Glow", RuntimeSprites.Glow, go.transform, feet + Vector3.up * 1.1f, StatColors.Of(color) * new Color(1, 1, 1, 0.7f), 21, 2.2f);
            var paper = GameAssets.I.Sprite("Billboard Noti 01");
            s.sr = Util.MakeSprite("Paper", paper != null ? paper : RuntimeSprites.Square, go.transform, feet + Vector3.up * 1.1f, Color.Lerp(Color.white, StatColors.Of(color), 0.45f), 22, paper != null ? 1.8f : 0.4f);
            return s;
        }

        void Update()
        {
            if (sr != null) sr.transform.localPosition = new Vector3(0, 1.1f + Mathf.Sin(Time.time * 3f) * 0.12f, 0);
        }

        public override string Prompt =>
            $"<b><color=#{ColorUtility.ToHtmlStringRGB(StatColors.Of(color))}>{StatColors.Name(color)} Parşömeni</color></b>\n" +
            $"{StatColors.Name(color)} silahlarına +%15 hasar, +maks can.\n<size=80%>{Binds.Tag(Act.Interact)} Oku</size>";

        public override void Interact(int key)
        {
            var run = Game.I.run;
            run.stats[(int)color]++;
            Game.I.OnStatsChanged(true);
            Sfx.Play("levelup", 0.9f);
            Fx.Text(transform.position + Vector3.up * 2.6f, StatColors.Name(color) + " +1", StatColors.Of(color), 5f, 1.3f);
            Fx.Ring(transform.position + Vector3.up, 2.5f, StatColors.Of(color), 0.5f);
            Fx.Glow(PlayerController.I.transform.position + Vector3.up, 3f, StatColors.Of(color) * new Color(1, 1, 1, 0.7f), 0.6f);
            Destroy(gameObject);
        }
    }

    public class Chest : Interactable
    {
        bool opened;
        public bool rich;
        SpriteRenderer sr;

        public static Chest Spawn(Vector3 feet, bool rich)
        {
            var sprite = GameAssets.I.Sprite(rich ? "Chest Golden" : "Chest Wooden");
            var sr = Util.MakeSprite("Chest", sprite != null ? sprite : RuntimeSprites.Square, Game.I.LevelRoot, Util.OnGround(feet, sprite, 1.5f), Color.white, 25, 1.5f);
            var c = sr.gameObject.AddComponent<Chest>();
            c.rich = rich;
            c.sr = sr;
            Util.MakeSprite("Glow", RuntimeSprites.Glow, sr.transform, feet + Vector3.up * 0.6f, new Color(1f, 0.85f, 0.4f, 0.25f), 24, 1.8f);
            return c;
        }

        public override bool Available => !opened;
        public override string Prompt => (rich ? "<b>Altın Sandık</b>" : "<b>Sandık</b>") + "\n<size=80%>" + Binds.Tag(Act.Interact) + " Aç</size>";

        public override void Interact(int key)
        {
            if (opened) return;
            opened = true;
            Sfx.Play("chest", 0.8f);
            Fx.Shake(0.15f);
            Fx.Glow(transform.position, 3f, new Color(1f, 0.85f, 0.4f, 0.8f), 0.5f);
            var run = Game.I.run;
            int coins = rich ? 12 : 6;
            for (int i = 0; i < coins; i++) Pickup.SpawnGold(transform.position + Vector3.up * 0.5f, 3 + run.biome * 2);
            float r = Random.value;
            if (rich || r < 0.45f)
            {
                var def = WeaponLibrary.RandomDrop(Random.value < 0.35f);
                int tier = run.LootTier + (rich ? 1 : 0);
                WeaponPickup.Spawn(transform.position + new Vector3(1.6f, 0f), new ItemInstance(def, tier));
            }
            else if (r < 0.7f) Pickup.SpawnFood(transform.position + Vector3.up * 0.5f);
            if (rich) Pickup.SpawnRuh(transform.position + Vector3.up);
            sr.color = new Color(0.55f, 0.5f, 0.45f);
        }
    }

    /// <summary>Kırılabilir varil/sandık: saldırıyla kırılır, altın düşürür.</summary>
    public class Breakable : MonoBehaviour, IDamageable
    {
        bool broken;
        public Team Team => Team.Enemy;
        public bool IsAlive => !broken;

        public static void Spawn(Vector3 feet, string spriteName)
        {
            var sprite = GameAssets.I.Sprite(spriteName);
            if (sprite == null) return;
            var sr = Util.MakeSprite("Breakable", sprite, Game.I.LevelRoot, feet, Color.white, 15, 1f);
            sr.transform.position = Util.OnGround(feet, sprite);
            sr.gameObject.layer = Layers.Enemy;
            var c = sr.gameObject.AddComponent<BoxCollider2D>();
            c.isTrigger = true;
            sr.gameObject.AddComponent<Breakable>();
        }

        public float TakeDamage(DamageInfo info)
        {
            if (broken || info.team != Team.Player) return 0;
            broken = true;
            Sfx.Play("hit", 0.5f, 0.1f, 0.7f);
            Fx.Debris(transform.position, new Color(0.6f, 0.45f, 0.3f), 10, 6f, 0.12f, 0.5f);
            int n = Random.Range(1, 4);
            for (int i = 0; i < n; i++) Pickup.SpawnGold(transform.position, 2 + Game.I.run.biome);
            if (Random.value < 0.06f) Pickup.SpawnFood(transform.position);
            Destroy(gameObject);
            return 0;
        }
    }

    /// <summary>Çıkış kapısı: sonraki aşamaya geçirir.</summary>
    public class ExitDoor : Interactable
    {
        public string label = "Sonraki bölge";
        public string desc;
        public bool locked;
        public System.Action onUse;

        public static ExitDoor Spawn(Vector3 feet, string label, string desc = null, System.Action onUse = null, Color? glowColor = null)
        {
            var go = new GameObject("Exit");
            go.transform.SetParent(Game.I.LevelRoot, false);
            go.transform.position = feet;
            var d = go.AddComponent<ExitDoor>();
            d.label = label;
            d.desc = desc;
            d.onUse = onUse;
            var frame = Util.MakeSprite("Frame", RuntimeSprites.Square, go.transform, feet + Vector3.up * 1.6f, new Color(0.05f, 0.04f, 0.06f), 5, 1f);
            frame.transform.localScale = new Vector3(2.2f, 3.2f, 1);
            Util.MakeSprite("Glow", RuntimeSprites.Glow, go.transform, feet + Vector3.up * 1.6f, glowColor ?? new Color(0.45f, 0.8f, 1f, 0.55f), 6, 3.6f);
            var pillar = GameAssets.I.Sprite("Banner Pillar");
            if (pillar != null)
            {
                Util.MakeSprite("PillarL", pillar, go.transform, Util.OnGround(feet + new Vector3(-1.7f, 0), pillar), Color.white, 7, 1f);
                var r = Util.MakeSprite("PillarR", pillar, go.transform, Util.OnGround(feet + new Vector3(1.7f, 0), pillar), Color.white, 7, 1f);
                r.flipX = true;
            }
            d.range = 1.8f;
            return d;
        }

        public override bool Available => !locked;
        public override string Prompt => $"<b>{label}</b>" + (string.IsNullOrEmpty(desc) ? "" : $"\n<color=#cfc6b8>{desc}</color>") + $"\n<size=80%>{Binds.Tag(Act.Interact)} Geç</size>";
        public override void Interact(int key)
        {
            Sfx.Play("door", 0.8f);
            onUse?.Invoke();
            Game.I.NextStage();
        }
    }

    /// <summary>Çeşme: iksirleri doldurur (Geçit'lerde).</summary>
    public class Fountain : Interactable
    {
        bool used;
        public static Fountain Spawn(Vector3 feet)
        {
            var sprite = GameAssets.I.Sprite("Well");
            var sr = Util.MakeSprite("Fountain", sprite != null ? sprite : RuntimeSprites.Square, Game.I.LevelRoot, feet, Color.white, 15, 1f);
            if (sprite != null) sr.transform.position = Util.OnGround(feet, sprite);
            return sr.gameObject.AddComponent<Fountain>();
        }
        public override bool Available => !used;
        public override string Prompt => "<b>Şifa Kuyusu</b>\nİksirlerini doldurur ve canını yeniler.\n<size=80%>" + Binds.Tag(Act.Interact) + " İç</size>";
        public override void Interact(int key)
        {
            used = true;
            var run = Game.I.run;
            run.flask = run.flaskMax;
            PlayerController.I.Heal(PlayerController.I.maxHp);
            Sfx.Play("heal", 0.9f);
            Fx.Glow(PlayerController.I.transform.position + Vector3.up, 3.5f, new Color(0.4f, 0.8f, 1f, 0.7f), 0.7f);
        }
    }

    /// <summary>Ruh Sunağı: kalıcı geliştirmeler ve silah kilitleri (Geçit'te).</summary>
    public class RuhAltar : Interactable
    {
        public static RuhAltar Spawn(Vector3 feet)
        {
            var sprite = GameAssets.I.Sprite("Statue");
            var sr = Util.MakeSprite("Altar", sprite != null ? sprite : RuntimeSprites.Square, Game.I.LevelRoot, feet, new Color(0.75f, 0.9f, 1f), 15, 1f);
            if (sprite != null) sr.transform.position = Util.OnGround(feet, sprite);
            Util.MakeSprite("Glow", RuntimeSprites.Glow, sr.transform, sr.transform.position + Vector3.up * 0.8f, new Color(0.35f, 0.7f, 1f, 0.45f), 14, 3f);
            return sr.gameObject.AddComponent<RuhAltar>();
        }
        public override string Prompt => $"<b>Ruh Sunağı</b>  <color=#66c8ff>{Game.I.run.ruh} Ruh</color>\nKalıcı geliştirmeler ve silah planları. Harcanmayan ruhlar ölünce kaybolur!\n<size=80%>{Binds.Tag(Act.Interact)} Aç</size>";
        public override void Interact(int key) { Hud.I.OpenAltar(); }
    }

    /// <summary>Zorluk Taşı: başlangıçta lanet seviyesini seçer.</summary>
    public class DifficultyStone : Interactable
    {
        public static DifficultyStone Spawn(Vector3 feet)
        {
            var sprite = GameAssets.I.Sprite("Stone of Recall");
            var sr = Util.MakeSprite("DifficultyStone", sprite != null ? sprite : RuntimeSprites.Square, Game.I.LevelRoot, feet, new Color(1f, 0.6f, 0.6f), 15, 1.4f);
            if (sprite != null) sr.transform.position = Util.OnGround(feet, sprite, 1.4f);
            return sr.gameObject.AddComponent<DifficultyStone>();
        }
        public override bool Available => Meta.MaxDifficulty > 0;
        public override string Prompt => $"<b>Lanet Taşı</b>  Seviye: <color=#ff6a5a>{Game.I.run.difficulty}</color> / {Meta.MaxDifficulty}\nDaha güçlü düşmanlar, daha iyi ganimet.\n<size=80%>{Binds.Tag(Act.Interact)} Değiştir</size>";
        public override void Interact(int key)
        {
            var run = Game.I.run;
            run.difficulty = (run.difficulty + 1) % (Meta.MaxDifficulty + 1);
            Sfx.Play("telegraph", 0.6f);
            Fx.Text(transform.position + Vector3.up * 2.5f, "Lanet " + run.difficulty, new Color(1f, 0.4f, 0.35f), 5f, 1f);
        }
    }

    /// <summary>Tüccar NPC (görsel). Dükkân malları ayrı WeaponPickup'lardır.</summary>
    public class Merchant : MonoBehaviour
    {
        CharacterAnim anim;
        public static void Spawn(Vector3 feet)
        {
            var go = new GameObject("Merchant");
            go.transform.SetParent(Game.I.LevelRoot, false);
            go.transform.position = feet;
            var m = go.AddComponent<Merchant>();
            m.anim = CharacterAnim.Create(go.transform, "Merchant", 1f, 30, 0f);
            m.anim.SetFacing(1);
        }
        void Update()
        {
            if (anim == null || PlayerController.I == null) return;
            bool near = Vector2.Distance(PlayerController.I.transform.position, transform.position) < 6f;
            anim.Play(near ? "talking" : "idle");
            anim.SetFacing(PlayerController.I.transform.position.x > transform.position.x ? 1 : -1);
        }
    }

    // ====================================================================== Tuzaklar

    public class Spikes : MonoBehaviour
    {
        public float width = 2;
        float cooldown;

        public static void Spawn(Vector3 leftFeet, int tiles)
        {
            var go = new GameObject("Spikes");
            go.transform.SetParent(Game.I.LevelRoot, false);
            go.transform.position = leftFeet;
            var s = go.AddComponent<Spikes>();
            s.width = tiles;
            var sprite = GameAssets.I.Sprite("Spike Plate");
            for (int i = 0; i < tiles; i++)
            {
                if (sprite != null) Util.MakeSprite("Spike", sprite, go.transform, Util.OnGround(leftFeet + new Vector3(i + 0.5f, 0), sprite), new Color(0.85f, 0.85f, 0.9f), 12, 1f);
                else Util.MakeSprite("Spike", RuntimeSprites.Triangle, go.transform, leftFeet + new Vector3(i + 0.5f, 0), new Color(0.7f, 0.7f, 0.75f), 12, 0.5f);
            }
        }

        void Update()
        {
            var p = PlayerController.I;
            if (p == null || p.dead) return;
            cooldown -= Time.deltaTime;
            if (cooldown > 0) return;
            Vector2 pp = p.transform.position;
            Vector2 o = transform.position;
            if (pp.x > o.x - 0.25f && pp.x < o.x + width + 0.25f && pp.y > o.y - 0.3f && pp.y < o.y + 0.55f && p.Velocity.y <= 0.1f)
            {
                var info = DamageInfo.Make(10f * Game.I.run.EnemyDmgMult, new Vector2(pp.x, o.y - 1f), Team.Enemy);
                info.knockback = new Vector2(p.Facing * -2f, 13f);
                info.status = Status.Bleed;
                info.statusDuration = 2f;
                if (p.TakeDamage(info) > 0) cooldown = 0.6f;
            }
        }
    }
}
