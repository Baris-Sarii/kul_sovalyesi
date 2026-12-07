using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Rogue
{
    /// <summary>
    /// İki silah + iki yetenek yuvası, giriş tamponu, kombolar, silaha özel kritik koşulları,
    /// blok/parry, iksir ve vuruş hissi (hit-stop, sarsıntı, savrulma).
    /// </summary>
    public class PlayerCombat : MonoBehaviour
    {
        public PlayerController pc;

        struct Move
        {
            public float windup, active, recovery, dmg, knock, lunge, hitstop, shake, slash, slashAngle;
            public Vector2 offset, size;
            public bool heavy, crit;
            public Status status; public float statusDur;
            public string sfx;
        }

        public float[] skillCooldown = new float[2];
        public float[] skillCooldownMax = new float[2] { 1, 1 };
        public static int ComboCount;
        static float comboResetAt;

        Coroutine action;
        int actionSlot = -1;
        bool inRecovery;
        float bufferTime = -10f;
        int bufferSlot = -1;
        readonly int[] comboIndex = new int[2];
        readonly float[] comboExpire = new float[2];
        readonly List<IDamageable> targets = new List<IDamageable>();
        readonly HashSet<IDamageable> hitThisSwing = new HashSet<IDamageable>();

        float moveMul = 1f;
        bool facingLocked;
        float lungeVel; bool lungeActive;
        bool airHang;
        bool overrideAnim;

        // Kalkan
        public bool Blocking { get; private set; }
        int blockSlot = -1;
        bool blockFromKey;
        float blockStart;
        float counterCritUntil;
        bool blockHitThisHold;

        public float MoveMultiplier => Blocking ? 0.35f : moveMul;
        public bool FacingLocked => facingLocked || Blocking;
        public bool LungeActive => lungeActive;
        public float LungeVelocity => lungeVel;
        public bool AirHang => airHang;
        public bool OverridesAnimation => overrideAnim || Blocking;
        public bool Busy => action != null;

        RunState Run => Game.I.run;

        public static void NotifyHit(float dealt, bool crit)
        {
            if (PlayerController.I == null) return;
            PlayerController.I.RallyOnHit(dealt);
            if (Time.time > comboResetAt) ComboCount = 0;
            ComboCount++;
            comboResetAt = Time.time + 2.2f;
        }

        void Update()
        {
            if (Game.I == null || Game.I.Paused || pc == null || pc.dead) return;
            if (pc.state == PlayerController.State.Locked) { if (Blocking) StopBlock(); return; }

            for (int i = 0; i < 2; i++)
                if (skillCooldown[i] > 0) skillCooldown[i] = Mathf.Max(0, skillCooldown[i] - Time.deltaTime);

            bool canAct = pc.state == PlayerController.State.Normal && !pc.IsDisabled;

            if (Inputs.Attack1Pressed) { bufferSlot = 0; bufferTime = Time.time; }
            if (Inputs.Attack2Pressed) { bufferSlot = 1; bufferTime = Time.time; }

            // Kalkan bloğu (basılı tut). Kalkan tuşu her zaman çalışır; kalkan silahı takılıysa onun gücü kullanılır.
            if (Blocking)
            {
                bool held = blockFromKey ? Inputs.ShieldHeld : (blockSlot == 0 ? Inputs.Attack1Held : Inputs.Attack2Held);
                if (!held || !canAct) StopBlock();
            }
            else if (canAct && Inputs.ShieldPressed && (action == null || inRecovery))
            {
                if (action != null) { StopCoroutine(action); action = null; ResetFlags(); inRecovery = false; }
                int shieldSlot = -1;
                for (int i = 0; i < 2; i++) if (Run.weapons[i] != null && Run.weapons[i].def.kind == WeaponKind.Shield) shieldSlot = i;
                StartBlock(shieldSlot);
                blockFromKey = true;
            }

            if (canAct && bufferSlot >= 0 && Time.time - bufferTime < 0.25f && (action == null || inRecovery))
            {
                int slot = bufferSlot;
                var item = Run.weapons[slot];
                if (item != null)
                {
                    bufferSlot = -1;
                    StartWeapon(slot, item);
                }
            }

            if (canAct && Inputs.Skill1Pressed) UseSkill(0);
            if (canAct && Inputs.Skill2Pressed) UseSkill(1);
            if (canAct && Inputs.FlaskPressed) UseFlask();
        }

        /// <summary>Test/otomasyon için: verilen yuvadan saldırı girişini tamponlar.</summary>
        public void ForceAttack(int slot) { bufferSlot = slot; bufferTime = Time.time; }
        public void ForceSkill(int slot) { UseSkill(slot); }

        public void CancelForMovement()
        {
            if (action != null) StopCoroutine(action);
            action = null;
            actionSlot = -1;
            inRecovery = false;
            ResetFlags();
            if (Blocking) StopBlock();
        }

        void ResetFlags()
        {
            moveMul = 1f; facingLocked = false; lungeActive = false; airHang = false; overrideAnim = false;
        }

        // ------------------------------------------------------------------ Silahlar

        void StartWeapon(int slot, ItemInstance item)
        {
            if (action != null) StopCoroutine(action);
            ResetFlags();
            inRecovery = false;
            actionSlot = slot;
            if (pc.held != null) pc.held.Show(item.def);

            int dir = Inputs.Horizontal != 0 ? (int)Mathf.Sign(Inputs.Horizontal) : pc.Facing;
            pc.SetFacing(dir);

            if (Time.time > comboExpire[slot]) comboIndex[slot] = 0;

            switch (item.def.kind)
            {
                case WeaponKind.Shield: StartBlock(slot); action = null; return;
                case WeaponKind.Bow: action = StartCoroutine(BowShot(item)); return;
                case WeaponKind.FireStaff: action = StartCoroutine(StaffCast(item)); return;
            }

            Move[] combo = Combo(item.def.kind);
            int idx = comboIndex[slot] % combo.Length;
            comboIndex[slot] = idx + 1;
            action = StartCoroutine(MeleeMove(item, combo[idx], idx == combo.Length - 1));
        }

        Move[] Combo(WeaponKind kind)
        {
            switch (kind)
            {
                case WeaponKind.Daggers:
                    return new[]
                    {
                        M(0.04f, 0.06f, 0.1f, 1f, new Vector2(1.0f, 1f), new Vector2(1.8f, 1.4f), lunge: 3f, slash: 0.9f, angle: 10, status: Status.Bleed, sdur: 3f),
                        M(0.04f, 0.06f, 0.1f, 1f, new Vector2(1.0f, 1f), new Vector2(1.8f, 1.4f), lunge: 3f, slash: 0.9f, angle: -20, status: Status.Bleed, sdur: 3f),
                        M(0.04f, 0.06f, 0.1f, 1f, new Vector2(1.0f, 1f), new Vector2(1.8f, 1.4f), lunge: 3f, slash: 0.9f, angle: 25, status: Status.Bleed, sdur: 3f),
                        M(0.08f, 0.08f, 0.2f, 1.5f, new Vector2(1.2f, 1f), new Vector2(2.2f, 1.6f), lunge: 6f, slash: 1.2f, angle: 0, status: Status.Bleed, sdur: 4f, knock: 6f),
                    };
                case WeaponKind.Spear:
                    return new[]
                    {
                        M(0.1f, 0.1f, 0.2f, 1f, new Vector2(2.0f, 1.05f), new Vector2(3.6f, 0.8f), lunge: 5f, slash: 1.6f, angle: 0, knock: 5f),
                        M(0.1f, 0.1f, 0.2f, 1.1f, new Vector2(2.0f, 1.05f), new Vector2(3.6f, 0.8f), lunge: 5f, slash: 1.6f, angle: 0, knock: 5f),
                        M(0.16f, 0.12f, 0.3f, 1.8f, new Vector2(2.3f, 1.05f), new Vector2(4.2f, 1f), lunge: 9f, slash: 2.1f, angle: 0, knock: 10f, heavy: true, crit: true),
                    };
                case WeaponKind.Hammer:
                    return new[]
                    {
                        M(0.28f, 0.12f, 0.35f, 1f, new Vector2(1.4f, 1f), new Vector2(3.0f, 2.2f), lunge: 2f, slash: 1.9f, angle: -60, knock: 9f, heavy: true, status: Status.Stun, sdur: 0.8f, shake: 0.35f, hitstop: 0.1f),
                        M(0.34f, 0.14f, 0.45f, 1.5f, new Vector2(1.6f, 0.6f), new Vector2(4.2f, 1.6f), lunge: 3f, slash: 2.3f, angle: -80, knock: 12f, heavy: true, status: Status.Stun, sdur: 1.4f, shake: 0.5f, hitstop: 0.12f),
                    };
                default: // Kılıç
                    return new[]
                    {
                        M(0.07f, 0.08f, 0.16f, 1f, new Vector2(1.3f, 1f), new Vector2(2.3f, 1.7f), lunge: 3.5f, slash: 1.3f, angle: 15, knock: 4f),
                        M(0.07f, 0.08f, 0.18f, 1.1f, new Vector2(1.3f, 1f), new Vector2(2.3f, 1.7f), lunge: 3.5f, slash: 1.3f, angle: -25, knock: 4f),
                        M(0.12f, 0.1f, 0.28f, 1.6f, new Vector2(1.5f, 1f), new Vector2(2.8f, 2.0f), lunge: 7f, slash: 1.8f, angle: 0, knock: 9f, heavy: true, crit: true, shake: 0.25f, hitstop: 0.08f),
                    };
            }
        }

        static Move M(float w, float a, float r, float dmg, Vector2 off, Vector2 size, float lunge = 0, float slash = 1.2f, float angle = 0,
                      float knock = 4f, bool heavy = false, bool crit = false, Status status = Status.None, float sdur = 0, float shake = 0.12f, float hitstop = 0.05f)
        {
            return new Move { windup = w, active = a, recovery = r, dmg = dmg, offset = off, size = size, lunge = lunge, slash = slash, slashAngle = angle,
                knock = knock, heavy = heavy, crit = crit, status = status, statusDur = sdur, shake = shake, hitstop = hitstop };
        }

        float CritMult(WeaponKind k)
        {
            switch (k)
            {
                case WeaponKind.Daggers: return 2.3f;
                case WeaponKind.Hammer: return 2.0f;
                case WeaponKind.Bow: return 2.0f;
                default: return 1.8f;
            }
        }

        float BaseDamage(ItemInstance item) => item.def.damage * item.TierMult * Run.StatMult(item.def.color);

        bool IsCrit(ItemInstance item, Move move, IDamageable target, float distance)
        {
            if (Time.time < counterCritUntil) return true;
            var e = target as Combatant;
            switch (item.def.kind)
            {
                case WeaponKind.Sword: return move.crit;
                case WeaponKind.Spear: return move.crit;
                case WeaponKind.Daggers:
                    var en = target as Enemy;
                    return en != null && en.Facing == pc.Facing; // arkadan vuruş
                case WeaponKind.Hammer: return e != null && e.IsDisabled;
                case WeaponKind.Bow: return distance > 7f;
                case WeaponKind.FireStaff: return e != null && e.IsBurning;
            }
            return false;
        }

        IEnumerator MeleeMove(ItemInstance item, Move m, bool finisher)
        {
            overrideAnim = true;
            facingLocked = true;
            moveMul = pc.Grounded ? 0.15f : 0.6f;
            airHang = !pc.Grounded && pc.Velocity.y < 2f;
            float total = m.windup + m.active + m.recovery;
            pc.anim.Play("attack", total * 1.1f, true);

            yield return new WaitForSeconds(m.windup);

            // Aktif
            Sfx.Play(item.def.kind == WeaponKind.Hammer ? "swingHeavy" : "swing", 0.6f, 0.1f, item.def.kind == WeaponKind.Daggers ? 1.3f : 1f);
            if (pc.Grounded && m.lunge > 0) { lungeActive = true; lungeVel = pc.Facing * m.lunge; }
            Vector3 slashPos = transform.position + new Vector3(pc.Facing * (m.offset.x * 0.5f), m.offset.y, 0);
            Color slashColor = Color.Lerp(Color.white, StatColors.Of(item.def.color), 0.2f) * new Color(1, 1, 1, 0.85f);
            if (finisher) slashColor = Color.Lerp(slashColor, new Color(1f, 0.9f, 0.6f), 0.3f);
            Fx.Slash(slashPos, pc.Facing, m.slash * 0.75f, slashColor, m.slashAngle, m.active + 0.08f);

            hitThisSwing.Clear();
            float t = 0;
            while (t < m.active)
            {
                DoHits(item, m);
                t += Time.deltaTime;
                yield return null;
            }
            DoHits(item, m);
            lungeActive = false;

            if (item.def.kind == WeaponKind.Hammer)
            {
                Fx.Debris(transform.position + new Vector3(pc.Facing * 1.6f, 0.1f), new Color(0.7f, 0.6f, 0.5f), 10, 7f, 0.12f, 0.5f);
                Fx.Shake(0.2f);
            }

            // Kurtarma (bu aşamada sonraki vuruşa zincirlenebilir)
            inRecovery = true;
            moveMul = 0.45f;
            comboExpire[actionSlot] = Time.time + m.recovery + 0.35f;
            yield return new WaitForSeconds(m.recovery);
            if (finisher) comboIndex[actionSlot] = 0;
            ResetFlags();
            inRecovery = false;
            action = null;
            actionSlot = -1;
        }

        void DoHits(ItemInstance item, Move m)
        {
            Vector2 center = (Vector2)transform.position + new Vector2(pc.Facing * m.offset.x, m.offset.y);
            Util.FindTargets(center, m.size, Team.Player, targets);
            bool any = false, anyCrit = false;
            foreach (var target in targets)
            {
                if (hitThisSwing.Contains(target)) continue;
                hitThisSwing.Add(target);
                float dist = Mathf.Abs(target.transform.position.x - transform.position.x);
                bool crit = IsCrit(item, m, target, dist);
                var info = DamageInfo.Make(BaseDamage(item) * m.dmg * (crit ? CritMult(item.def.kind) : 1f), transform.position, Team.Player);
                info.crit = crit;
                info.heavy = m.heavy || crit;
                info.knockback = new Vector2(pc.Facing * m.knock, m.heavy ? 4f : 1.5f);
                info.status = m.status;
                info.statusDuration = m.statusDur;
                info.source = item;
                float dealt = target.TakeDamage(info);
                if (dealt > 0)
                {
                    any = true; anyCrit |= crit;
                    NotifyHit(dealt, crit);
                    if (crit) Sfx.Play("crit", 0.7f); else Sfx.Play("hit", 0.55f);
                }
            }
            if (any)
            {
                Fx.HitStop(anyCrit ? Mathf.Max(0.09f, m.hitstop) : m.hitstop);
                Fx.Shake(anyCrit ? m.shake + 0.15f : m.shake);
                if (anyCrit && CameraRig.I != null) CameraRig.I.Punch(0.25f);
                if (Time.time < counterCritUntil) counterCritUntil = 0;
            }
        }

        IEnumerator BowShot(ItemInstance item)
        {
            overrideAnim = true;
            facingLocked = true;
            moveMul = 0.35f;
            airHang = !pc.Grounded;
            pc.anim.Play("attack", 0.3f, true);
            yield return new WaitForSeconds(0.12f);
            var arrow = GameAssets.I.Sprite("Arrow");
            var dmg = DamageInfo.Make(BaseDamage(item), transform.position, Team.Player);
            dmg.knockback = new Vector2(pc.Facing * 3f, 1f);
            dmg.source = item;
            var p = Projectile.Spawn(arrow != null ? arrow : RuntimeSprites.Square, transform.position + new Vector3(pc.Facing * 0.6f, 1.1f), new Vector2(pc.Facing * 24f, 0), dmg, Color.white, 1f);
            p.radius = 0.35f;
            p.gameObject.AddComponent<BowArrowCrit>().Init(transform.position, CritMult(WeaponKind.Bow), Time.time < counterCritUntil);
            Sfx.Play("shoot", 0.55f);
            inRecovery = true;
            yield return new WaitForSeconds(0.16f);
            ResetFlags();
            inRecovery = false;
            action = null;
            actionSlot = -1;
        }

        IEnumerator StaffCast(ItemInstance item)
        {
            overrideAnim = true;
            facingLocked = true;
            moveMul = 0.25f;
            airHang = !pc.Grounded;
            pc.anim.Play("casting", 0.45f, true);
            Fx.Glow(transform.position + new Vector3(pc.Facing * 0.7f, 1.2f), 0.9f, new Color(1f, 0.5f, 0.1f, 0.8f), 0.2f);
            yield return new WaitForSeconds(0.18f);
            var dmg = DamageInfo.Make(BaseDamage(item), transform.position, Team.Player);
            dmg.status = Status.Burn;
            dmg.statusDuration = 4f;
            dmg.knockback = new Vector2(pc.Facing * 2f, 1f);
            var p = Projectile.Spawn(RuntimeSprites.Glow, transform.position + new Vector3(pc.Facing * 0.8f, 1.2f), new Vector2(pc.Facing * 12f, 0), dmg, new Color(1f, 0.55f, 0.15f), 0.9f);
            p.homing = 3f;
            p.radius = 0.4f;
            p.rotateToVelocity = false;
            p.explodeColor = new Color(1f, 0.5f, 0.1f);
            p.gameObject.AddComponent<FireballCrit>().Init(CritMult(WeaponKind.FireStaff));
            p.gameObject.AddComponent<Trail>().Init(new Color(1f, 0.45f, 0.1f, 0.6f));
            Sfx.Play("shoot", 0.5f, 0.05f, 0.7f);
            inRecovery = true;
            yield return new WaitForSeconds(0.28f);
            ResetFlags();
            inRecovery = false;
            action = null;
            actionSlot = -1;
        }

        // ------------------------------------------------------------------ Kalkan

        void StartBlock(int slot)
        {
            Blocking = true;
            blockFromKey = false;
            blockSlot = slot;
            blockStart = Time.time;
            blockHitThisHold = false;
            pc.anim.Play("casting", 0.25f, true, true);
            pc.anim.ShowPart("shield", true);
        }

        void StopBlock()
        {
            // Kısa basıp bırakma: kalkan darbesi
            bool tap = Time.time - blockStart < 0.18f && !blockHitThisHold && pc.state == PlayerController.State.Normal;
            Blocking = false;
            int slot = blockSlot;
            blockSlot = -1;
            if (tap && slot >= 0 && Run.weapons[slot] != null) action = StartCoroutine(ShieldBash(Run.weapons[slot], slot));
        }

        IEnumerator ShieldBash(ItemInstance item, int slot)
        {
            actionSlot = slot;
            var m = M(0.05f, 0.08f, 0.2f, 0.8f, new Vector2(1.0f, 1f), new Vector2(1.8f, 1.8f), lunge: 6f, slash: 1.1f, knock: 9f, heavy: true, status: Status.Stun, sdur: 0.6f);
            yield return MeleeMove(item, m, false);
        }

        /// <summary>Oyuncu hasar almadan önce çağrılır: blok/parry burada çözülür.</summary>
        public float FilterIncoming(ref DamageInfo info, float amount)
        {
            if (!Blocking || info.unblockable) return amount;
            float side = Mathf.Sign(info.sourcePos.x - transform.position.x);
            if (side != pc.Facing && Mathf.Abs(info.sourcePos.x - transform.position.x) > 0.3f) return amount; // arkadan
            blockHitThisHold = true;
            var item = blockSlot >= 0 ? Run.weapons[blockSlot] : null;

            bool parry = Time.time - blockStart < (item != null ? 0.25f : 0.2f);
            // Kalkan silahı yoksa karşı saldırı birincil silahla yapılır
            if (item == null) item = Run.weapons[0] ?? Run.weapons[1];
            if (parry)
            {
                Sfx.Play("parry", 0.9f);
                Fx.Ring(transform.position + new Vector3(pc.Facing * 0.7f, 1f), 1.6f, new Color(1f, 0.95f, 0.5f), 0.3f);
                Fx.HitStop(0.12f);
                Fx.Shake(0.3f);
                Fx.Text(transform.position + Vector3.up * 2.3f, "PARRY!", new Color(1f, 0.9f, 0.3f), 5f, 0.8f);
                counterCritUntil = Time.time + 1.6f;
                if (info.source is Projectile proj) proj.Reflect(Team.Player);
                else if (info.source is Combatant attacker && attacker.IsAlive)
                {
                    attacker.ApplyStatus(Status.Stun, 1.6f);
                    if (item != null)
                    {
                        var counter = DamageInfo.Make(BaseDamage(item) * 1.5f, transform.position, Team.Player);
                        counter.knockback = new Vector2(pc.Facing * 8f, 3f);
                        counter.heavy = true;
                        float dealt = attacker.TakeDamage(counter);
                        if (dealt > 0) NotifyHit(dealt, false);
                    }
                }
                return 0;
            }
            Sfx.Play("block", 0.7f);
            Fx.Debris(transform.position + new Vector3(pc.Facing * 0.6f, 1f), new Color(1f, 0.9f, 0.6f), 5, 4f, 0.08f, 0.3f);
            if (info.source is Projectile p2) p2.Finish();
            bool realShield = blockSlot >= 0 && Run.weapons[blockSlot] != null && Run.weapons[blockSlot].def.kind == WeaponKind.Shield;
            return amount * (realShield ? 0.15f : 0.35f);
        }

        // ------------------------------------------------------------------ Yetenekler

        void UseSkill(int i)
        {
            var item = Run.skills[i];
            if (item == null) return;
            if (skillCooldown[i] > 0) { Sfx.Play("denied", 0.4f); return; }
            if (action != null && !inRecovery) return;
            if (action != null) { StopCoroutine(action); action = null; ResetFlags(); }

            float dmg = BaseDamage(item);
            Vector3 hand = transform.position + new Vector3(pc.Facing * 0.6f, 1.2f);
            switch (item.def.kind)
            {
                case WeaponKind.Bomb:
                case WeaponKind.FreezeBomb:
                {
                    bool freeze = item.def.kind == WeaponKind.FreezeBomb;
                    var info = DamageInfo.Make(dmg, hand, Team.Player);
                    info.heavy = true;
                    info.knockback = new Vector2(0, 7f);
                    if (freeze) { info.status = Status.Freeze; info.statusDuration = 3f; }
                    var sprite = GameAssets.I.Sprite(freeze ? "Gunny Bag 01" : "Pot 01");
                    var p = Projectile.Spawn(sprite != null ? sprite : RuntimeSprites.Circle, hand, new Vector2(pc.Facing * 9f + pc.Velocity.x * 0.4f, 9f), info,
                        freeze ? new Color(0.6f, 0.85f, 1f) : Color.white, 1f);
                    p.gravity = 26f;
                    p.fuse = 0.9f;
                    p.explodeRadius = freeze ? 3f : 2.6f;
                    p.rotateToVelocity = false;
                    p.explodeColor = freeze ? new Color(0.55f, 0.85f, 1f) : new Color(1f, 0.55f, 0.2f);
                    p.gameObject.AddComponent<Spin>().speed = -540f * pc.Facing;
                    break;
                }
                case WeaponKind.Knives:
                {
                    var sprite = GameAssets.I.Sprite("Sword");
                    for (int k = -2; k <= 2; k++)
                    {
                        float ang = k * 9f * Mathf.Deg2Rad;
                        Vector2 dir = new Vector2(Mathf.Cos(ang) * pc.Facing, Mathf.Sin(ang));
                        var info = DamageInfo.Make(dmg, hand, Team.Player);
                        info.status = Status.Bleed; info.statusDuration = 4f;
                        info.knockback = new Vector2(pc.Facing * 2f, 0.5f);
                        var p = Projectile.Spawn(sprite != null ? sprite : RuntimeSprites.Square, hand, dir * 20f, info, new Color(0.85f, 0.9f, 1f), 0.7f);
                        p.radius = 0.3f;
                        p.life = 0.8f;
                    }
                    Sfx.Play("shoot", 0.6f, 0.05f, 1.4f);
                    break;
                }
                case WeaponKind.Turret:
                    Turret.Spawn(transform.position + new Vector3(pc.Facing * 0.8f, 0), dmg, 10f);
                    Sfx.Play("pickup", 0.6f, 0.05f, 0.8f);
                    break;
                case WeaponKind.Heal:
                    pc.Heal(pc.maxHp * 0.25f);
                    Fx.Glow(transform.position + Vector3.up, 2.5f, new Color(0.4f, 1f, 0.5f, 0.7f), 0.5f);
                    Sfx.Play("heal", 0.8f);
                    break;
            }
            pc.anim.Play("casting", 0.3f, true);
            StartCoroutine(BriefAnimOverride(0.25f));
            skillCooldownMax[i] = item.def.cooldown;
            skillCooldown[i] = item.def.cooldown;
        }

        IEnumerator BriefAnimOverride(float t)
        {
            overrideAnim = true;
            yield return new WaitForSeconds(t);
            if (action == null) overrideAnim = false;
        }

        // ------------------------------------------------------------------ İksir

        void UseFlask()
        {
            if (Run.flask <= 0) { Sfx.Play("denied", 0.5f); Fx.Text(transform.position + Vector3.up * 2.2f, "İksir yok", Color.gray, 3.5f, 0.8f); return; }
            if (pc.hp >= pc.maxHp) return;
            if (action != null) return;
            action = StartCoroutine(DrinkFlask());
        }

        IEnumerator DrinkFlask()
        {
            overrideAnim = true;
            moveMul = 0.25f;
            pc.anim.Play("casting", 0.5f, true);
            yield return new WaitForSeconds(0.45f);
            Run.flask--;
            pc.Heal(pc.maxHp * 0.6f);
            pc.rally = 0;
            Fx.Glow(transform.position + Vector3.up, 3f, new Color(0.9f, 0.2f, 0.3f, 0.6f), 0.5f);
            Sfx.Play("heal", 0.9f);
            ResetFlags();
            action = null;
        }
    }

    // ------------------------------------------------------------------ Yardımcı bileşenler

    public class Spin : MonoBehaviour
    {
        public float speed = 360f;
        void Update() { transform.Rotate(0, 0, speed * Time.deltaTime); }
    }

    public class Trail : MonoBehaviour
    {
        Color c; float t;
        public void Init(Color color) { c = color; }
        void Update()
        {
            t += Time.deltaTime;
            if (t > 0.03f)
            {
                t = 0;
                Fx.Glow(transform.position, 0.6f, c, 0.25f);
            }
        }
    }

    /// <summary>Ok, atıldığı noktadan 7m'den uzaktaki hedefe çarparsa kritik olur.</summary>
    public class BowArrowCrit : MonoBehaviour
    {
        Vector3 origin; float mult; bool forced; Projectile p; float baseAmount;
        public void Init(Vector3 from, float critMult, bool forceCrit) { origin = from; mult = critMult; forced = forceCrit; p = GetComponent<Projectile>(); baseAmount = p.damage.amount; }
        void Update()
        {
            if (p == null) return;
            bool crit = forced || Vector2.Distance(origin, transform.position) > 7f;
            p.damage.crit = crit;
            p.damage.amount = crit ? baseAmount * mult : baseAmount;
        }
    }

    /// <summary>Ateş topu, yakınındaki yanan hedeflere kritik vurur.</summary>
    public class FireballCrit : MonoBehaviour
    {
        float mult; Projectile p; float baseAmount;
        readonly List<IDamageable> buf = new List<IDamageable>();
        public void Init(float critMult) { mult = critMult; p = GetComponent<Projectile>(); baseAmount = p.damage.amount; }
        void Update()
        {
            if (p == null) return;
            Util.FindTargetsCircle(transform.position, p.radius + 0.3f, Team.Player, buf);
            bool crit = false;
            foreach (var d in buf) if (d is Combatant c && c.IsBurning) crit = true;
            p.damage.crit = crit;
            p.damage.amount = crit ? baseAmount * mult : baseAmount;
        }
    }

    public class Turret : MonoBehaviour
    {
        float damage, life, fireTimer;
        readonly List<IDamageable> buf = new List<IDamageable>();

        public static void Spawn(Vector3 pos, float dmg, float life)
        {
            var hit = Physics2D.Raycast(pos + Vector3.up, Vector2.down, 4f, Layers.GroundMask);
            if (hit.collider != null) pos = hit.point;
            var sprite = GameAssets.I.Sprite("Archert Target");
            var sr = Util.MakeSprite("Turret", sprite != null ? sprite : RuntimeSprites.Square, null, pos + Vector3.up * 0.7f, Color.white, 40, 1f);
            var t = sr.gameObject.AddComponent<Turret>();
            t.damage = dmg;
            t.life = life;
            Fx.Debris(pos, new Color(0.7f, 0.55f, 0.35f), 6, 4f, 0.1f, 0.4f);
        }

        void Update()
        {
            life -= Time.deltaTime;
            if (life <= 0)
            {
                Fx.Debris(transform.position, new Color(0.7f, 0.55f, 0.35f), 8, 5f, 0.1f, 0.5f);
                Destroy(gameObject);
                return;
            }
            fireTimer -= Time.deltaTime;
            if (fireTimer > 0) return;
            Enemy best = null; float bd = 12f;
            foreach (var e in Enemy.All)
            {
                if (e == null || e.dead) continue;
                float d = Vector2.Distance(e.transform.position, transform.position);
                if (d < bd && Mathf.Abs(e.transform.position.y - transform.position.y) < 4f) { bd = d; best = e; }
            }
            if (best == null) { fireTimer = 0.2f; return; }
            fireTimer = 0.55f;
            Vector2 dir = ((Vector2)best.transform.position + Vector2.up * 0.9f - (Vector2)transform.position).normalized;
            var info = DamageInfo.Make(damage, transform.position, Team.Player);
            info.knockback = dir * 2f;
            var arrow = GameAssets.I.Sprite("Arrow");
            var p = Projectile.Spawn(arrow != null ? arrow : RuntimeSprites.Square, transform.position + Vector3.up * 0.3f, dir * 20f, info, Color.white, 0.8f);
            p.radius = 0.3f;
            Sfx.Play("shoot", 0.3f, 0.1f, 1.2f);
        }
    }
}
