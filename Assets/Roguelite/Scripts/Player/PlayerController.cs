using System.Collections;
using UnityEngine;

namespace Rogue
{
    /// <summary>
    /// Akıcı platform hareketi: ivmeli koşu, coyote time, zıplama tamponu, değişken zıplama yüksekliği,
    /// çift zıplama, yuvarlanma (dokunulmazlık + düşmanların içinden geçme), havada atılma,
    /// otomatik kenar tırmanma, tek yönlü platformdan aşağı inme ve yere çakılma (ground slam).
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerController : Combatant
    {
        public static PlayerController I;

        [Header("Koşu")]
        public float runSpeed = 7.6f;
        public float groundAccel = 95f;
        public float groundDecel = 120f;
        public float airAccel = 60f;

        [Header("Zıplama")]
        public float jumpHeight = 4.1f;
        public float doubleJumpHeight = 3.0f;
        public float gravityUp = 3.3f;
        public float gravityFall = 5.4f;
        public float gravityCut = 8.0f;
        public float maxFall = 24f;
        public float coyoteTime = 0.11f;
        public float jumpBuffer = 0.13f;

        [Header("Yuvarlanma")]
        public float rollSpeed = 12.5f;
        public float rollDuration = 0.32f;
        public float rollCooldown = 0.12f;

        public Rigidbody2D rb;
        public BoxCollider2D col;
        public HeldWeapon held;
        public CharacterAnim anim;
        public PlayerCombat combat;

        public enum State { Normal, Roll, Slam, Mantle, Hurt, Dead, Locked }
        public State state = State.Normal;

        public int Facing { get; private set; } = 1;
        public Vector2 Velocity => rb != null ? rb.linearVelocity : Vector2.zero;
        public bool Grounded { get; private set; }
        public bool OnOneWay { get; private set; }
        public float rally;              // geri kazanılabilir can
        float rallyDecayDelay;

        float lastGroundedTime = -10f;
        float lastJumpPressed = -10f;
        float lastRollTime = -10f;
        bool jumpCut;
        bool usedDoubleJump;
        bool usedAirRoll;
        float stateTimer;
        int rollDir;
        Collider2D ignoredOneWay;
        float ignoreOneWayUntil;
        float landSquash;
        float airTime;
        float hurtUntil;

        public override Team Team => Team.Player;
        protected override Vector3 NumberAnchor => transform.position + Vector3.up * 1.2f;
        protected override GameObject FlashRoot => anim != null && anim.model != null ? anim.model.gameObject : gameObject;

        float Gravity => Physics2D.gravity.magnitude;

        public static PlayerController Spawn(Vector3 pos)
        {
            var go = new GameObject("Player");
            go.transform.position = pos;
            go.layer = Layers.Player;
            go.tag = "Player";
            var rb = go.AddComponent<Rigidbody2D>();
            rb.freezeRotation = true;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.gravityScale = 3.3f;
            var col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(0.7f, 1.8f);
            col.offset = new Vector2(0, 0.9f);
            col.sharedMaterial = new PhysicsMaterial2D("NoFriction") { friction = 0f, bounciness = 0f };
            col.edgeRadius = 0.02f;

            var pc = go.AddComponent<PlayerController>();
            pc.rb = rb;
            pc.col = col;
            pc.anim = CharacterAnim.Create(go.transform, "Knight", 1f, 60, 0f);
            pc.held = HeldWeapon.Attach(pc.anim);
            pc.combat = go.AddComponent<PlayerCombat>();
            pc.combat.pc = pc;
            return pc;
        }

        void Awake()
        {
            I = this;
        }

        void OnDestroy()
        {
            if (I == this) I = null;
        }

        public void ResetForBiome(Vector3 pos)
        {
            transform.position = pos;
            rb.linearVelocity = Vector2.zero;
            state = State.Normal;
            rb.bodyType = RigidbodyType2D.Dynamic;
            dead = false;
            ClearStatuses();
            anim.Play("idle", 0, true);
            anim.SetAlpha(1f);
        }

        public void Lock(bool locked)
        {
            if (dead) return;
            state = locked ? State.Locked : State.Normal;
            if (locked)
            {
                rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
                anim.Play("idle");
            }
        }

        protected override void Update()
        {
            base.Update();
            if (Game.I != null && Game.I.Paused) return;
            if (state == State.Dead) return;

            if (Inputs.JumpPressed) lastJumpPressed = Time.time;
            if (!Inputs.JumpHeld) jumpCut = true;

            if (Inputs.RollPressed && state != State.Locked) TryRoll();

            if (rallyDecayDelay > 0) rallyDecayDelay -= Time.deltaTime;
            else rally = Mathf.Max(0, rally - 6f * Time.deltaTime);

            // Ayak basma/iniş "squash" efekti
            if (landSquash > 0 && anim.model != null)
            {
                landSquash = Mathf.Max(0, landSquash - Time.deltaTime * 6f);
                float s = 1f - landSquash * 0.18f;
                anim.model.localScale = new Vector3(-anim.facing * (2f - s), s, 1);
            }

            // Yuvarlanma: öne eğilip alçalma (dash görünümü), yanıp sönen saydamlık = dokunulmazlık
            if (anim.model != null)
            {
                if (state == State.Roll)
                {
                    anim.model.localRotation = Quaternion.Euler(0, 0, -Facing * 22f);
                    anim.model.localScale = new Vector3(-anim.facing * 1.1f, 0.78f, 1);
                }
                else if (anim.model.localRotation != Quaternion.identity)
                {
                    anim.model.localRotation = Quaternion.identity;
                    anim.model.localScale = new Vector3(-anim.facing, 1, 1);
                }
                anim.SetAlpha(Invulnerable && state != State.Roll && !dead ? (Mathf.Repeat(Time.time * 14f, 1f) > 0.5f ? 0.45f : 1f) : 1f);
            }

            UpdateAnimation();
        }

        void FixedUpdate()
        {
            if (rb == null) return;
            if (state == State.Dead || state == State.Mantle) return;

            if (ignoredOneWay != null && Time.time > ignoreOneWayUntil)
            {
                Physics2D.IgnoreCollision(col, ignoredOneWay, false);
                ignoredOneWay = null;
            }

            bool wasGrounded = Grounded;
            CheckGround();
            if (Grounded)
            {
                lastGroundedTime = Time.time;
                usedDoubleJump = false;
                usedAirRoll = false;
                if (!wasGrounded) OnLand();
                airTime = 0;
            }
            else airTime += Time.fixedDeltaTime;

            float input = state == State.Locked ? 0 : Inputs.Horizontal;
            bool disabled = IsDisabled;
            if (disabled) input = 0;
            Vector2 v = rb.linearVelocity;

            switch (state)
            {
                case State.Normal:
                case State.Locked:
                case State.Hurt:
                {
                    if (state == State.Hurt && Time.time > hurtUntil) state = State.Normal;
                    float moveMul = combat != null ? combat.MoveMultiplier : 1f;
                    if (state == State.Hurt) moveMul = 0.2f;
                    float target = input * runSpeed * moveMul;
                    float accel = Grounded ? (Mathf.Abs(target) > 0.01f ? groundAccel : groundDecel) : airAccel;
                    if (combat != null && combat.LungeActive) { v.x = combat.LungeVelocity; }
                    else v.x = Mathf.MoveTowards(v.x, target, accel * Time.fixedDeltaTime);

                    if (input != 0 && (combat == null || !combat.FacingLocked) && state != State.Hurt) SetFacing((int)input);

                    if (state != State.Locked && !disabled) HandleJump(ref v);

                    // Yerçekimi
                    float g;
                    if (v.y > 0.1f) g = (jumpCut ? gravityCut : gravityUp);
                    else g = gravityFall;
                    if (Mathf.Abs(v.y) < 1.5f && !Grounded && !jumpCut) g *= 0.7f; // tepe noktasında hafif asılı kalma
                    if (combat != null && combat.AirHang) { g = 0.4f; v.y = Mathf.Max(v.y, -1.5f); }
                    rb.gravityScale = g;
                    v.y = Mathf.Max(v.y, -maxFall);

                    if (!Grounded && state == State.Normal && input != 0 && v.y < 3f) TryMantle((int)input);
                    break;
                }
                case State.Roll:
                {
                    stateTimer -= Time.fixedDeltaTime;
                    float k = Mathf.Clamp01(stateTimer / rollDuration);
                    v.x = rollDir * rollSpeed * Mathf.Lerp(0.55f, 1f, k);
                    rb.gravityScale = Grounded ? gravityFall : 2.2f;
                    if (!Grounded) v.y = Mathf.Max(v.y, -6f);
                    if (stateTimer <= 0)
                    {
                        state = State.Normal;
                        lastRollTime = Time.time;
                    }
                    // Yuvarlanırken zıplama ile iptal (akıcılık)
                    if (Time.time - lastJumpPressed < jumpBuffer && stateTimer < rollDuration * 0.6f)
                    {
                        state = State.Normal;
                        HandleJump(ref v);
                    }
                    break;
                }
                case State.Slam:
                {
                    v.x = 0;
                    v.y = -30f;
                    rb.gravityScale = 0;
                    if (Grounded) DoSlamImpact();
                    break;
                }
            }

            rb.linearVelocity = v;
        }

        void HandleJump(ref Vector2 v)
        {
            bool buffered = Time.time - lastJumpPressed < jumpBuffer;
            if (!buffered) return;

            // Aşağı + zıpla
            if (Inputs.Down)
            {
                if (Grounded && OnOneWay) { DropThrough(); lastJumpPressed = -10; return; }
                if (!Grounded && airTime > 0.05f) { StartSlam(); lastJumpPressed = -10; return; }
            }

            bool canGroundJump = Grounded || Time.time - lastGroundedTime < coyoteTime;
            if (canGroundJump)
            {
                v.y = Mathf.Sqrt(2f * Gravity * gravityUp * jumpHeight);
                lastGroundedTime = -10;
                lastJumpPressed = -10;
                jumpCut = false;
                Sfx.Play("jump", 0.5f);
                Fx.Debris(transform.position, new Color(0.75f, 0.7f, 0.6f), 4, 3f, 0.08f, 0.35f);
                if (combat != null) combat.CancelForMovement();
            }
            else if (!usedDoubleJump)
            {
                usedDoubleJump = true;
                v.y = Mathf.Sqrt(2f * Gravity * gravityUp * doubleJumpHeight);
                lastJumpPressed = -10;
                jumpCut = false;
                Sfx.Play("jump", 0.45f, 0.05f, 1.25f);
                Fx.Ring(transform.position + Vector3.up * 0.1f, 0.9f, new Color(1, 1, 1, 0.6f), 0.25f);
                if (combat != null) combat.CancelForMovement();
            }
        }

        void CheckGround()
        {
            Bounds b = col.bounds;
            Vector2 origin = new Vector2(b.center.x, b.min.y + 0.1f);
            Vector2 size = new Vector2(b.size.x * 0.92f, 0.1f);
            var hits = Physics2D.BoxCastAll(origin, size, 0f, Vector2.down, 0.12f, Layers.GroundMask);
            Grounded = false;
            OnOneWay = false;
            foreach (var h in hits)
            {
                if (h.collider == null || h.collider == ignoredOneWay) continue;
                bool oneWay = h.collider.gameObject.layer == Layers.OneWay;
                if (oneWay && (rb.linearVelocity.y > 0.2f || h.point.y > b.min.y + 0.05f)) continue;
                Grounded = true;
                if (oneWay) { OnOneWay = true; groundOneWay = h.collider; }
            }
            if (rb.linearVelocity.y > 0.5f && !OnOneWay) Grounded = Grounded && rb.linearVelocity.y < 0.5f;
        }
        Collider2D groundOneWay;

        void DropThrough()
        {
            if (groundOneWay == null) return;
            ignoredOneWay = groundOneWay;
            ignoreOneWayUntil = Time.time + 0.35f;
            Physics2D.IgnoreCollision(col, ignoredOneWay, true);
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, -4f);
            Grounded = false;
        }

        void OnLand()
        {
            if (airTime > 0.25f)
            {
                landSquash = Mathf.Clamp01(airTime * 1.2f);
                Sfx.Play("land", 0.35f);
                Fx.Debris(transform.position, new Color(0.7f, 0.65f, 0.55f), 5, 3.5f, 0.08f, 0.35f);
            }
        }

        public void SetFacing(int dir)
        {
            if (dir == 0) return;
            Facing = dir > 0 ? 1 : -1;
            anim.SetFacing(Facing);
        }

        void TryRoll()
        {
            if (dead || IsDisabled) return;
            if (state == State.Roll || state == State.Mantle || state == State.Slam) return;
            if (Time.time - lastRollTime < rollCooldown) return;
            if (!Grounded)
            {
                if (usedAirRoll) return;
                usedAirRoll = true;
            }
            if (combat != null) combat.CancelForMovement();
            float input = Inputs.Horizontal;
            rollDir = input != 0 ? (int)Mathf.Sign(input) : Facing;
            SetFacing(rollDir);
            state = State.Roll;
            stateTimer = rollDuration;
            SetInvulnerable(rollDuration * 0.95f);
            rb.linearVelocity = new Vector2(rollDir * rollSpeed, Grounded ? rb.linearVelocity.y : Mathf.Max(0.5f, rb.linearVelocity.y * 0.2f));
            Sfx.Play("roll", 0.5f);
            StartCoroutine(RollGhosts());
        }

        IEnumerator RollGhosts()
        {
            for (int i = 0; i < 4 && state == State.Roll; i++)
            {
                Fx.Glow(transform.position + Vector3.up * 0.9f, 1.4f, new Color(0.6f, 0.85f, 1f, 0.35f), 0.22f);
                yield return new WaitForSeconds(0.06f);
            }
        }

        void StartSlam()
        {
            if (combat != null) combat.CancelForMovement();
            state = State.Slam;
            Sfx.Play("swingHeavy", 0.6f);
        }

        void DoSlamImpact()
        {
            state = State.Normal;
            float dmg = 20f * (Game.I != null ? Game.I.run.StatMult(StatColor.Kuvvet) : 1f);
            var targets = new System.Collections.Generic.List<IDamageable>();
            Util.FindTargets(transform.position + Vector3.up * 0.6f, new Vector2(5f, 2.2f), Team.Player, targets);
            foreach (var t in targets)
            {
                var info = DamageInfo.Make(dmg, transform.position, Team.Player);
                info.knockback = new Vector2(Mathf.Sign(t.transform.position.x - transform.position.x) * 6f, 7f);
                info.heavy = true;
                info.status = Status.Stun;
                info.statusDuration = 1.2f;
                float dealt = t.TakeDamage(info);
                if (dealt > 0) PlayerCombat.NotifyHit(dealt, false);
            }
            Fx.Ring(transform.position, 2.5f, new Color(1f, 0.9f, 0.6f, 0.9f), 0.3f);
            Fx.Debris(transform.position, new Color(0.7f, 0.6f, 0.5f), 12, 8f, 0.12f, 0.5f);
            Fx.Shake(0.45f);
            Fx.HitStop(targets.Count > 0 ? 0.08f : 0.03f);
            Sfx.Play("explode", 0.6f, 0.05f, 1.3f);
            landSquash = 1f;
            airTime = 0;
        }

        void TryMantle(int dir)
        {
            Bounds b = col.bounds;
            float chestY = b.min.y + 1.0f;
            float headY = b.max.y + 0.35f;
            float reach = b.extents.x + 0.35f;
            var chest = Physics2D.Raycast(new Vector2(b.center.x, chestY), Vector2.right * dir, reach, Layers.SolidMask);
            if (chest.collider == null) return;
            var head = Physics2D.Raycast(new Vector2(b.center.x, headY), Vector2.right * dir, reach + 0.3f, Layers.SolidMask);
            if (head.collider != null) return;
            Vector2 downOrigin = new Vector2(chest.point.x + dir * 0.35f, headY);
            var top = Physics2D.Raycast(downOrigin, Vector2.down, headY - chestY + 0.2f, Layers.SolidMask);
            if (top.collider == null) return;
            // Üstte duracak kadar boşluk var mı?
            Vector2 standCenter = new Vector2(top.point.x + dir * 0.2f, top.point.y + b.size.y * 0.5f + 0.05f);
            if (Physics2D.OverlapBox(standCenter, new Vector2(b.size.x * 0.9f, b.size.y * 0.9f), 0, Layers.SolidMask) != null) return;
            StartCoroutine(Mantle(new Vector2(top.point.x + dir * 0.2f, top.point.y + 0.02f)));
        }

        IEnumerator Mantle(Vector2 feetTarget)
        {
            state = State.Mantle;
            rb.linearVelocity = Vector2.zero;
            rb.bodyType = RigidbodyType2D.Kinematic;
            Vector2 start = rb.position;
            Vector2 end = feetTarget;
            float t = 0, dur = 0.14f;
            anim.Play("walk", 0.3f);
            while (t < dur)
            {
                t += Time.deltaTime;
                float k = Mathf.SmoothStep(0, 1, t / dur);
                // önce yukarı sonra ileri
                Vector2 p = new Vector2(Mathf.Lerp(start.x, end.x, k * k), Mathf.Lerp(start.y, end.y, Mathf.Sqrt(k)));
                rb.MovePosition(p);
                yield return null;
            }
            rb.position = end;
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.linearVelocity = new Vector2(Facing * 2f, 0);
            usedDoubleJump = false;
            if (state == State.Mantle) state = State.Normal;
        }

        void UpdateAnimation()
        {
            if (anim == null || dead) return;
            anim.SetFrozen(IsFrozen);
            if (combat != null && combat.OverridesAnimation) return;
            switch (state)
            {
                case State.Roll: anim.Play("walk", rollDuration * 0.8f); break;
                case State.Slam: anim.Play("attack", 0.25f); break;
                case State.Hurt: anim.Play("hurt", 0.3f); break;
                case State.Mantle: break;
                default:
                    if (!Grounded) anim.Play(Velocity.y > 0 ? "walk" : "idle", Velocity.y > 0 ? 0.35f : 0f);
                    else if (Mathf.Abs(Velocity.x) > 0.5f) anim.Play("walk", Mathf.Lerp(0.9f, 0.45f, Mathf.Abs(Velocity.x) / runSpeed));
                    else anim.Play("idle");
                    break;
            }
        }

        // ---------------- Hasar ----------------

        protected override float ModifyIncoming(ref DamageInfo info)
        {
            if (state == State.Roll && !info.unblockable) return 0;
            float amount = info.amount;
            if (combat != null) amount = combat.FilterIncoming(ref info, amount);
            return amount;
        }

        protected override void OnDamaged(DamageInfo info, float dealt)
        {
            rally += dealt;
            rallyDecayDelay = 1.2f;
            SetInvulnerable(0.55f);
            if (combat != null) combat.CancelForMovement();
            Vector2 kb = info.knockback;
            if (kb == Vector2.zero)
            {
                float dir = Mathf.Sign(transform.position.x - info.sourcePos.x);
                if (dir == 0) dir = -Facing;
                kb = new Vector2(dir * 7f, 6f);
            }
            rb.linearVelocity = kb;
            if (state != State.Mantle && state != State.Dead)
            {
                if (rb.bodyType != RigidbodyType2D.Dynamic) rb.bodyType = RigidbodyType2D.Dynamic;
                state = State.Hurt;
                hurtUntil = Time.time + 0.18f;
            }
            Fx.Shake(0.3f);
            Fx.HitStop(0.06f);
            Sfx.Play("hurt", 0.8f);
            if (GameAssets.I != null) Fx.Burst(GameAssets.I.bloodEffect, transform.position + Vector3.up, 2f);
            if (Game.I != null) Game.I.run.damageTakenThisBiome += Mathf.RoundToInt(dealt);
            if (Hud.I != null) Hud.I.DamageVignette();
        }

        protected override void OnDeath(DamageInfo info)
        {
            state = State.Dead;
            rally = 0;
            rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
            anim.SetFrozen(false);
            anim.Play("die", 0, true, true);
            Fx.Shake(0.7f);
            Fx.HitStop(0.25f);
            if (Game.I != null) Game.I.OnPlayerDeath();
        }

        public void Heal(float amount, bool showText = true)
        {
            if (dead) return;
            float before = hp;
            hp = Mathf.Min(maxHp, hp + amount);
            rally = Mathf.Max(0, rally - (hp - before));
            if (showText && hp - before >= 1f) Fx.Text(transform.position + Vector3.up * 2.2f, "+" + Mathf.RoundToInt(hp - before), new Color(0.4f, 1f, 0.45f), 4.5f);
        }

        /// <summary>Düşmana vurunca kaybedilen canın bir kısmını geri kazan (rally).</summary>
        public void RallyOnHit(float damageDealt)
        {
            if (rally <= 0 || dead) return;
            float rate = 0.35f + 0.15f * Meta.Level("rally");
            float gain = Mathf.Min(rally, damageDealt * rate);
            rally -= gain;
            hp = Mathf.Min(maxHp, hp + gain);
        }

        public void RefreshMaxHp(float newMax, bool healDifference)
        {
            float diff = newMax - maxHp;
            maxHp = newMax;
            if (healDifference && diff > 0) hp += diff;
            hp = Mathf.Min(hp, maxHp);
        }
    }
}
