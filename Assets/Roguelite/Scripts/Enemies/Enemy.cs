using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Rogue
{
    public enum EnemyType { Grunt, Rusher, Caster, Archer, Leaper, Shielder, Flyer, Boss }

    /// <summary>
    /// Tüm düşmanların ortak beyni: devriye, oyuncuyu görme, takip, uyarı (telegraph), saldırı,
    /// sendeleme (poise), geri savrulma, ölüm ve ganimet. Alt sınıflar Attack() ve isteğe bağlı hareketi tanımlar.
    /// </summary>
    public abstract class Enemy : Combatant
    {
        public static readonly List<Enemy> All = new List<Enemy>();

        public EnemyType type;
        public string displayName = "Düşman";
        public float damage = 10;
        public float moveSpeed = 3f;
        public float aggroRange = 10f;
        public float attackRange = 1.6f;
        public float attackCooldown = 1.2f;
        public float poise = 0;             // bu kadar hasar birikmeden sendelemez (elitler/boss)
        public float knockResist = 0f;
        public bool elite;
        public int goldValue = 5;
        public bool contactDamage;

        public Rigidbody2D rb;
        public BoxCollider2D col;
        public CharacterAnim anim;
        public int Facing { get; protected set; } = -1;

        protected Transform player;
        protected bool aggro;
        protected bool attacking;
        protected Coroutine attackCo;
        protected float cooldownTimer;
        protected float knockUntil;
        protected float staggerUntil;
        protected float poiseDamage;
        protected float desiredVX;
        protected bool useCustomMovement;
        float contactTimer;
        Transform hpBar, hpFill;
        float hpBarShowUntil;
        SpriteRenderer telegraphMark;
        GameObject eliteAura;
        protected float sleepCheck;
        protected bool asleep;

        public override Team Team => Team.Enemy;
        protected override GameObject FlashRoot => anim != null && anim.model != null ? anim.model.gameObject : gameObject;
        protected override Vector3 NumberAnchor => transform.position + Vector3.up * (col != null ? col.size.y * transform.localScale.y + 0.2f : 2f);
        public float Height => col != null ? col.size.y : 1.8f;

        // ------------------------------------------------------------------ Kurulum

        public static T Create<T>(Vector3 pos, string character, Vector2 colliderSize, float scale = 1f, bool gravity = true) where T : Enemy
        {
            var go = new GameObject(typeof(T).Name);
            go.transform.position = pos;
            go.layer = Layers.Enemy;
            var rb = go.AddComponent<Rigidbody2D>();
            rb.freezeRotation = true;
            rb.gravityScale = gravity ? 4f : 0f;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            var col = go.AddComponent<BoxCollider2D>();
            col.size = colliderSize;
            col.offset = new Vector2(0, colliderSize.y / 2f);
            col.sharedMaterial = new PhysicsMaterial2D("EnemyNoFriction") { friction = 0f };
            var e = go.AddComponent<T>();
            e.rb = rb;
            e.col = col;
            if (!string.IsNullOrEmpty(character))
                e.anim = CharacterAnim.Create(go.transform, character, scale, 40, 0f);
            e.Init();
            return e;
        }

        protected virtual void Init() { }

        public void ApplyScaling(RunState run, bool makeElite)
        {
            maxHp *= run.EnemyHpMult;
            damage *= run.EnemyDmgMult;
            if (makeElite && type != EnemyType.Boss)
            {
                elite = true;
                maxHp *= 2.6f;
                damage *= 1.3f;
                poise = Mathf.Max(poise, maxHp * 0.25f);
                knockResist = Mathf.Max(knockResist, 0.6f);
                goldValue *= 4;
                displayName = "Elit " + displayName;
                if (anim != null && anim.model != null)
                {
                    anim.model.localScale *= 1.25f;
                    anim.scale *= 1.25f;
                }
                col.size *= 1.2f;
                col.offset = new Vector2(0, col.size.y / 2f);
                var aura = Util.MakeSprite("EliteAura", RuntimeSprites.Glow, transform, transform.position + Vector3.up * col.size.y * 0.5f,
                    new Color(0.75f, 0.3f, 1f, 0.45f), 35, col.size.y * 1.6f);
                eliteAura = aura.gameObject;
            }
            hp = maxHp;
        }

        protected virtual void Start()
        {
            hp = Mathf.Max(hp, maxHp);
            BuildHealthBar();
            Facing = Random.value < 0.5f ? -1 : 1;
            if (anim != null) anim.SetFacing(Facing);
        }

        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        void BuildHealthBar()
        {
            float w = Mathf.Clamp(col.size.x * 1.4f, 0.9f, 2.4f);
            var bg = Util.MakeSprite("HpBg", RuntimeSprites.Square, transform, transform.position + Vector3.up * (col.size.y + 0.35f), new Color(0, 0, 0, 0.7f), 90, 1f);
            bg.transform.localScale = new Vector3(w + 0.08f, 0.16f, 1);
            var fill = Util.MakeSprite("HpFill", RuntimeSprites.Square, bg.transform, bg.transform.position, elite ? new Color(0.8f, 0.35f, 1f) : new Color(0.9f, 0.2f, 0.2f), 91, 1f);
            fill.transform.localScale = new Vector3(w / (w + 0.08f), 0.6f, 1);
            hpBar = bg.transform;
            hpFill = fill.transform;
            hpBar.gameObject.SetActive(false);

            telegraphMark = Util.MakeSprite("Telegraph", RuntimeSprites.Triangle, transform, transform.position + Vector3.up * (col.size.y + 0.7f), new Color(1f, 0.25f, 0.1f), 95, 0.5f);
            telegraphMark.transform.localRotation = Quaternion.Euler(0, 0, 180);
            telegraphMark.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ Döngü

        protected override void Update()
        {
            base.Update();
            if (dead || Game.I == null || Game.I.Paused) return;
            if (player == null && PlayerController.I != null) player = PlayerController.I.transform;
            if (player == null) return;

            sleepCheck -= Time.deltaTime;
            if (sleepCheck <= 0)
            {
                sleepCheck = 0.5f;
                asleep = Mathf.Abs(player.position.x - transform.position.x) > 34f || Mathf.Abs(player.position.y - transform.position.y) > 22f;
                rb.simulated = !asleep || type == EnemyType.Boss;
            }
            if (asleep && type != EnemyType.Boss) return;

            if (hpBar != null)
            {
                hpBar.gameObject.SetActive(Time.time < hpBarShowUntil || elite);
                Vector3 s = hpFill.localScale; s.x = Mathf.Max(0.001f, HpRatio) * (hpBar.localScale.x - 0.08f) / hpBar.localScale.x; hpFill.localScale = s;
                hpFill.localPosition = new Vector3(-(1f - s.x) * 0.5f, 0, 0);
            }

            if (anim != null) anim.SetFrozen(IsFrozen);

            if (IsDisabled || Time.time < staggerUntil)
            {
                if (attacking) Interrupt();
                desiredVX = 0;
                if (anim != null && !IsFrozen) anim.Play("hurt", 0.5f);
                return;
            }

            if (cooldownTimer > 0) cooldownTimer -= Time.deltaTime;

            Think();

            if (contactDamage) ContactCheck();
        }

        protected virtual void Think()
        {
            float dist = DistToPlayer;
            if (!aggro && CanSeePlayer(aggroRange)) { aggro = true; OnAggro(); }
            if (aggro && dist > aggroRange * 2.2f) aggro = false;

            if (attacking) return;

            if (!aggro) { Patrol(); return; }

            FacePlayer();
            if (InAttackRange() && cooldownTimer <= 0 && PlayerAlive)
            {
                attackCo = StartCoroutine(AttackWrapper());
                return;
            }
            Chase();
        }

        protected virtual void OnAggro()
        {
            Fx.Text(transform.position + Vector3.up * (Height + 0.9f), "!", new Color(1f, 0.8f, 0.2f), 6f, 0.6f);
        }

        protected virtual bool InAttackRange() => DistToPlayerX <= attackRange && Mathf.Abs(player.position.y - transform.position.y) < 1.8f;

        IEnumerator AttackWrapper()
        {
            attacking = true;
            desiredVX = 0;
            yield return Attack();
            attacking = false;
            cooldownTimer = attackCooldown * Random.Range(0.8f, 1.25f);
            SetTelegraph(false);
            attackCo = null;
        }

        protected abstract IEnumerator Attack();

        protected void Interrupt()
        {
            if (attackCo != null) StopCoroutine(attackCo);
            attackCo = null;
            attacking = false;
            useCustomMovement = false;
            SetTelegraph(false);
            OnInterrupted();
            cooldownTimer = Mathf.Max(cooldownTimer, 0.4f);
        }

        protected virtual void OnInterrupted() { }

        protected virtual void FixedUpdate()
        {
            if (dead || asleep || rb == null || !rb.simulated) return;
            if (Time.time < knockUntil || useCustomMovement) return;
            Vector2 v = rb.linearVelocity;
            v.x = Mathf.MoveTowards(v.x, desiredVX, 40f * Time.fixedDeltaTime);
            rb.linearVelocity = v;
        }

        // ------------------------------------------------------------------ Hareket yardımcıları

        protected bool PlayerAlive => PlayerController.I != null && !PlayerController.I.dead;
        protected float DistToPlayer => player == null ? 999f : Vector2.Distance(player.position, transform.position);
        protected float DistToPlayerX => player == null ? 999f : Mathf.Abs(player.position.x - transform.position.x);
        protected int DirToPlayer => player == null ? Facing : (player.position.x >= transform.position.x ? 1 : -1);

        protected void SetFacing(int dir)
        {
            if (dir == 0) return;
            Facing = dir;
            if (anim != null) anim.SetFacing(dir);
        }

        protected void FacePlayer() => SetFacing(DirToPlayer);

        protected bool CanSeePlayer(float range)
        {
            if (player == null || !PlayerAlive) return false;
            Vector2 a = (Vector2)transform.position + Vector2.up * Height * 0.7f;
            Vector2 b = (Vector2)player.position + Vector2.up * 1.2f;
            if (Vector2.Distance(a, b) > range) return false;
            if (Mathf.Abs(a.y - b.y) > 6f) return false;
            return Physics2D.Linecast(a, b, Layers.SolidMask).collider == null;
        }

        protected bool WallAhead(int dir)
        {
            Vector2 o = (Vector2)transform.position + new Vector2(0, 0.5f);
            return Physics2D.Raycast(o, Vector2.right * dir, col.size.x * 0.5f + 0.25f, Layers.SolidMask).collider != null;
        }

        protected bool LedgeAhead(int dir)
        {
            Vector2 o = (Vector2)transform.position + new Vector2(dir * (col.size.x * 0.5f + 0.3f), 0.3f);
            return Physics2D.Raycast(o, Vector2.down, 1.2f, Layers.GroundMask).collider == null;
        }

        protected bool Grounded()
        {
            Vector2 o = (Vector2)transform.position + Vector2.up * 0.1f;
            return Physics2D.BoxCast(o, new Vector2(col.size.x * 0.9f, 0.1f), 0, Vector2.down, 0.15f, Layers.GroundMask).collider != null;
        }

        protected virtual void Patrol()
        {
            if (WallAhead(Facing) || LedgeAhead(Facing)) SetFacing(-Facing);
            desiredVX = Facing * moveSpeed * 0.4f;
            if (anim != null) anim.Play("walk", 0.9f);
        }

        protected virtual void Chase()
        {
            int dir = DirToPlayer;
            if (DistToPlayerX < 0.4f || WallAhead(dir) || LedgeAhead(dir))
            {
                desiredVX = 0;
                if (anim != null) anim.Play("idle");
                return;
            }
            desiredVX = dir * moveSpeed;
            if (anim != null) anim.Play("walk", Mathf.Lerp(0.9f, 0.5f, moveSpeed / 6f));
        }

        protected void SetTelegraph(bool on)
        {
            if (telegraphMark != null) telegraphMark.gameObject.SetActive(on);
            if (anim != null) anim.Tint(on ? new Color(1f, 0.65f, 0.5f) : (elite ? new Color(0.92f, 0.8f, 1f) : Color.white));
        }

        protected IEnumerator Telegraph(float duration, bool sound = true)
        {
            SetTelegraph(true);
            if (sound) Sfx.Play("telegraph", 0.35f, 0.05f, 1.2f);
            float t = 0;
            while (t < duration)
            {
                t += Time.deltaTime;
                if (telegraphMark != null) telegraphMark.transform.localScale = Vector3.one * (0.4f + Mathf.PingPong(t * 4f, 0.25f));
                yield return null;
            }
            SetTelegraph(false);
        }

        /// <summary>Önündeki kutu alanında oyuncuya hasar verir. Vurduysa true.</summary>
        protected bool HitBox(Vector2 offset, Vector2 size, float dmgMult, Vector2 knock, bool unblockable = false)
        {
            if (!PlayerAlive) return false;
            Vector2 center = (Vector2)transform.position + new Vector2(Facing * offset.x, offset.y);
            var list = new List<IDamageable>();
            Util.FindTargets(center, size, Team.Enemy, list);
            bool hit = false;
            foreach (var t in list)
            {
                var info = DamageInfo.Make(damage * dmgMult, transform.position, Team.Enemy);
                info.knockback = new Vector2(Facing * knock.x, knock.y);
                info.unblockable = unblockable;
                info.source = this;
                if (t.TakeDamage(info) > 0) hit = true;
            }
            return hit;
        }

        void ContactCheck()
        {
            contactTimer -= Time.deltaTime;
            if (contactTimer > 0 || !PlayerAlive) return;
            var list = new List<IDamageable>();
            Util.FindTargets(col.bounds.center, col.bounds.size * 0.9f, Team.Enemy, list);
            foreach (var t in list)
            {
                var info = DamageInfo.Make(damage * 0.7f, transform.position, Team.Enemy);
                info.source = this;
                if (t.TakeDamage(info) > 0) contactTimer = 0.8f;
            }
        }

        // ------------------------------------------------------------------ Hasar / ölüm

        protected override float ModifyIncoming(ref DamageInfo info)
        {
            return info.amount;
        }

        protected override void OnDamaged(DamageInfo info, float dealt)
        {
            hpBarShowUntil = Time.time + 4f;
            if (!aggro) { aggro = true; FacePlayer(); }
            poiseDamage += dealt;

            bool stagger = poise <= 0 || info.heavy && poiseDamage >= poise * 0.5f || poiseDamage >= poise;
            if (stagger)
            {
                poiseDamage = 0;
                if (attacking) Interrupt();
                staggerUntil = Time.time + (info.heavy ? 0.45f : 0.22f);
            }
            if (info.knockback != Vector2.zero && rb != null && rb.simulated)
            {
                float resist = stagger ? knockResist : Mathf.Max(knockResist, 0.85f);
                rb.linearVelocity = info.knockback * (1f - resist);
                knockUntil = Time.time + 0.14f;
            }
            if (GameAssets.I != null) Fx.Burst(GameAssets.I.enemyBloodEffect, transform.position + Vector3.up * Height * 0.6f, 1.5f);
            Fx.Debris(transform.position + Vector3.up * Height * 0.6f, new Color(0.65f, 0.08f, 0.08f), info.crit ? 8 : 4, 5f, 0.1f, 0.45f);
        }

        protected override void OnDeath(DamageInfo info)
        {
            Interrupt();
            StopAllCoroutines();
            if (Game.I != null) Game.I.OnEnemyKilled(this);
            Sfx.Play("enemyDie", 0.6f);
            Fx.Shake(elite || type == EnemyType.Boss ? 0.6f : 0.18f);
            if (elite || type == EnemyType.Boss) Fx.HitStop(0.15f);
            DropLoot();
            if (hpBar != null) hpBar.gameObject.SetActive(false);
            if (eliteAura != null) Destroy(eliteAura);
            col.enabled = false;
            rb.linearVelocity = new Vector2(info.knockback.x * 0.5f, 4f);
            rb.gravityScale = 4f;
            gameObject.layer = Layers.Pickup; // zemine düşmeye devam etsin ama vurulamasın
            col.enabled = true;
            if (anim != null)
            {
                anim.SetFrozen(false);
                anim.Tint(Color.white);
                anim.Play("die", 0, true, true);
            }
            StartCoroutine(FadeOut());
        }

        IEnumerator FadeOut()
        {
            yield return new WaitForSeconds(1.2f);
            float t = 0;
            while (t < 0.5f)
            {
                t += Time.deltaTime;
                if (anim != null) anim.SetAlpha(1f - t / 0.5f);
                yield return null;
            }
            Destroy(gameObject);
        }

        protected virtual void DropLoot()
        {
            var run = Game.I != null ? Game.I.run : null;
            Vector3 p = transform.position + Vector3.up * 0.8f;
            int coins = Mathf.Max(1, goldValue / 5 + Random.Range(0, 2));
            for (int i = 0; i < coins; i++) Pickup.SpawnGold(p, Mathf.Max(1, goldValue / coins));
            int ruh = elite ? 3 : (Random.value < 0.35f ? 1 : 0);
            if (type == EnemyType.Boss) ruh = 15;
            for (int i = 0; i < ruh; i++) Pickup.SpawnRuh(p);
            if (Random.value < 0.04f || elite && Random.value < 0.4f) Pickup.SpawnFood(p);
            if (elite && run != null) Pickup.SpawnScroll(p + Vector3.up * 0.5f, (StatColor)Random.Range(0, 3));
        }
    }
}
