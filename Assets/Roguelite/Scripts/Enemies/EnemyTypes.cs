using System.Collections;
using UnityEngine;

namespace Rogue
{
    public static class EnemyFactory
    {
        public static Enemy Spawn(EnemyType type, Vector3 pos, RunState run, bool elite)
        {
            Enemy e;
            switch (type)
            {
                case EnemyType.Rusher: e = Enemy.Create<Rusher>(pos, "Thief", new Vector2(0.7f, 1.7f)); break;
                case EnemyType.Caster: e = Enemy.Create<Caster>(pos, "Priest", new Vector2(0.7f, 1.8f)); break;
                case EnemyType.Archer: e = Enemy.Create<Archer>(pos, "Peasant", new Vector2(0.7f, 1.7f)); break;
                case EnemyType.Leaper: e = Enemy.Create<Leaper>(pos, "Peasant", new Vector2(0.7f, 1.7f)); break;
                case EnemyType.Shielder: e = Enemy.Create<Shielder>(pos, "Soldier", new Vector2(0.9f, 2.0f), 1.15f); break;
                case EnemyType.Flyer: e = Enemy.Create<Flyer>(pos, null, new Vector2(0.8f, 0.8f), 1f, false); break;
                case EnemyType.Boss: e = Enemy.Create<Boss>(pos, "Knight", new Vector2(1.5f, 3.9f), 2.15f); break;
                default: e = Enemy.Create<Grunt>(pos, "Soldier", new Vector2(0.75f, 1.8f)); break;
            }
            e.ApplyScaling(run, elite);
            return e;
        }

        public static string Name(EnemyType t)
        {
            switch (t)
            {
                case EnemyType.Rusher: return "Hırsız";
                case EnemyType.Caster: return "Kara Rahip";
                case EnemyType.Archer: return "Okçu";
                case EnemyType.Leaper: return "Çılgın Köylü";
                case EnemyType.Shielder: return "Kalkanlı Muhafız";
                case EnemyType.Flyer: return "Dikenli Küre";
                case EnemyType.Boss: return "Kara Şövalye";
                default: return "Muhafız Er";
            }
        }
    }

    /// <summary>Muhafız Er: yürür, yaklaşınca kılıç sallar. Basit ama kalabalıkta tehlikeli.</summary>
    public class Grunt : Enemy
    {
        protected override void Init()
        {
            type = EnemyType.Grunt; displayName = EnemyFactory.Name(type);
            maxHp = 55; damage = 12; moveSpeed = 2.6f; attackRange = 1.7f; attackCooldown = 1.1f; goldValue = 6;
        }

        protected override IEnumerator Attack()
        {
            anim.Play("idle");
            yield return Telegraph(0.45f);
            anim.Play("attack", 0.45f, true);
            useCustomMovement = true;
            rb.linearVelocity = new Vector2(Facing * 4f, rb.linearVelocity.y);
            yield return new WaitForSeconds(0.12f);
            Sfx.Play("swing", 0.4f, 0.1f, 0.85f);
            Fx.Slash(transform.position + new Vector3(Facing * 0.8f, 1f), Facing, 1.1f, new Color(1f, 0.6f, 0.5f), 0, 0.12f);
            HitBox(new Vector2(1.1f, 1f), new Vector2(1.9f, 1.5f), 1f, new Vector2(7f, 5f));
            useCustomMovement = false;
            yield return new WaitForSeconds(0.35f);
        }
    }

    /// <summary>Hırsız: aynı platformda hizalanınca uyarır ve hızla atılır; sonrasında kısa süre savunmasız kalır.</summary>
    public class Rusher : Enemy
    {
        protected override void Init()
        {
            type = EnemyType.Rusher; displayName = EnemyFactory.Name(type);
            maxHp = 45; damage = 15; moveSpeed = 3.4f; attackRange = 7f; attackCooldown = 1.8f; goldValue = 7;
        }

        protected override IEnumerator Attack()
        {
            anim.Play("idle");
            yield return Telegraph(0.55f);
            anim.Play("walk", 0.2f);
            useCustomMovement = true;
            float t = 0;
            bool hit = false;
            while (t < 0.45f)
            {
                t += Time.deltaTime;
                if (WallAhead(Facing) || LedgeAhead(Facing)) break;
                rb.linearVelocity = new Vector2(Facing * 15f, rb.linearVelocity.y);
                if (!hit && HitBox(new Vector2(0.4f, 0.9f), new Vector2(1.2f, 1.4f), 1f, new Vector2(9f, 5f))) hit = true;
                if (Random.value < 0.5f) Fx.Glow(transform.position + Vector3.up * 0.9f, 1.2f, new Color(0.4f, 0.4f, 0.5f, 0.3f), 0.2f);
                yield return null;
            }
            rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
            useCustomMovement = false;
            // savunmasız an
            anim.Play("hurt", 0.7f);
            yield return new WaitForSeconds(0.7f);
        }
    }

    /// <summary>Kara Rahip: mesafe korur, yaklaşırsan ışınlanır, hedef arayan büyü küresi atar (parry ile yansıtılabilir).</summary>
    public class Caster : Enemy
    {
        float blinkCd;

        protected override void Init()
        {
            type = EnemyType.Caster; displayName = EnemyFactory.Name(type);
            maxHp = 40; damage = 14; moveSpeed = 2.2f; attackRange = 10f; aggroRange = 12f; attackCooldown = 2.4f; goldValue = 8;
        }

        protected override bool InAttackRange() => DistToPlayer <= attackRange && CanSeePlayer(attackRange);

        protected override void Think()
        {
            blinkCd -= Time.deltaTime;
            if (aggro && !attacking && DistToPlayer < 3.2f && blinkCd <= 0) { Blink(); return; }
            base.Think();
        }

        protected override void Chase()
        {
            if (DistToPlayerX < 5f) { desiredVX = 0; anim.Play("idle"); return; }
            base.Chase();
        }

        void Blink()
        {
            blinkCd = 3.5f;
            for (int i = 0; i < 8; i++)
            {
                int dir = Random.value < 0.5f ? -1 : 1;
                float dist = Random.Range(5f, 8f);
                Vector2 target = (Vector2)player.position + new Vector2(dir * dist, 1.5f);
                var down = Physics2D.Raycast(target, Vector2.down, 5f, Layers.GroundMask);
                if (down.collider == null) continue;
                Vector2 feet = down.point + Vector2.up * 0.05f;
                if (Physics2D.OverlapBox(feet + Vector2.up * 1f, new Vector2(0.6f, 1.6f), 0, Layers.SolidMask) != null) continue;
                Fx.Glow(transform.position + Vector3.up, 2f, new Color(0.6f, 0.3f, 1f, 0.7f), 0.35f);
                transform.position = feet;
                rb.linearVelocity = Vector2.zero;
                Fx.Glow(transform.position + Vector3.up, 2f, new Color(0.6f, 0.3f, 1f, 0.7f), 0.35f);
                Sfx.Play("roll", 0.4f, 0.05f, 0.7f);
                FacePlayer();
                return;
            }
        }

        protected override IEnumerator Attack()
        {
            anim.Play("casting", 0.7f, true);
            var orbGlow = Util.MakeSprite("Charge", RuntimeSprites.Glow, transform, transform.position + new Vector3(Facing * 0.6f, 1.5f), new Color(0.7f, 0.3f, 1f, 0.8f), 100, 0.3f);
            float t = 0;
            SetTelegraph(true);
            Sfx.Play("telegraph", 0.3f, 0.05f, 0.9f);
            while (t < 0.65f)
            {
                t += Time.deltaTime;
                orbGlow.transform.localScale = Vector3.one * Mathf.Lerp(0.3f, 1.2f, t / 0.65f);
                yield return null;
            }
            SetTelegraph(false);
            Destroy(orbGlow.gameObject);
            if (!PlayerAlive) yield break;
            Vector2 dir = ((Vector2)player.position + Vector2.up - ((Vector2)transform.position + new Vector2(Facing * 0.6f, 1.5f))).normalized;
            var info = DamageInfo.Make(damage, transform.position, Team.Enemy);
            var p = Projectile.Spawn(RuntimeSprites.Glow, transform.position + new Vector3(Facing * 0.6f, 1.5f), dir * 7f, info, new Color(0.75f, 0.35f, 1f), 0.9f);
            p.homing = 1.3f;
            p.radius = 0.35f;
            p.life = 5f;
            p.rotateToVelocity = false;
            p.explodeColor = new Color(0.7f, 0.3f, 1f);
            p.gameObject.AddComponent<Trail>().Init(new Color(0.6f, 0.25f, 1f, 0.45f));
            Sfx.Play("shoot", 0.4f, 0.05f, 0.6f);
            yield return new WaitForSeconds(0.4f);
        }
    }

    /// <summary>Okçu: uzaktan nişan alır (kırmızı nişan çizgisi), hızlı ok atar.</summary>
    public class Archer : Enemy
    {
        LineRenderer aim;

        protected override void Init()
        {
            type = EnemyType.Archer; displayName = EnemyFactory.Name(type);
            maxHp = 38; damage = 13; moveSpeed = 2.4f; attackRange = 13f; aggroRange = 14f; attackCooldown = 2.2f; goldValue = 7;
            var go = new GameObject("Aim");
            go.transform.SetParent(transform, false);
            aim = go.AddComponent<LineRenderer>();
            // Build'de "Sprites/Default" garanti değil; zaten build'e giren flash shader'ı kırmızıya ayarlayıp kullan.
            var baseMat = GameAssets.I != null ? GameAssets.I.flashMaterial : null;
            if (baseMat != null)
            {
                aim.material = new Material(baseMat);
                aim.material.SetColor("_FlashColor", new Color(1f, 0.15f, 0.1f, 1f));
            }
            aim.widthMultiplier = 0.05f;
            aim.positionCount = 2;
            aim.startColor = aim.endColor = new Color(1f, 0.15f, 0.1f, 0.6f);
            aim.sortingOrder = 95;
            aim.enabled = false;
        }

        protected override bool InAttackRange() => DistToPlayer <= attackRange && Mathf.Abs(player.position.y - transform.position.y) < 5f && CanSeePlayer(attackRange);

        protected override void Chase()
        {
            if (DistToPlayerX < 6f)
            {
                int away = -DirToPlayer;
                if (!WallAhead(away) && !LedgeAhead(away)) { desiredVX = away * moveSpeed; anim.Play("walk", 0.6f); return; }
            }
            base.Chase();
        }

        protected override void OnInterrupted() { if (aim != null) aim.enabled = false; }

        protected override IEnumerator Attack()
        {
            anim.Play("casting", 0.8f, true, true);
            aim.enabled = true;
            float t = 0;
            Vector2 dir = Vector2.right * Facing;
            Vector2 origin = Vector2.zero;
            SetTelegraph(true);
            while (t < 0.75f)
            {
                t += Time.deltaTime;
                origin = (Vector2)transform.position + new Vector2(Facing * 0.5f, 1.1f);
                if (t < 0.6f && player != null) { FacePlayer(); dir = ((Vector2)player.position + Vector2.up * 1f - origin).normalized; }
                var hit = Physics2D.Raycast(origin, dir, 20f, Layers.SolidMask);
                aim.SetPosition(0, origin);
                aim.SetPosition(1, hit.collider != null ? (Vector3)hit.point : (Vector3)(origin + dir * 20f));
                float a = t > 0.6f ? (Mathf.Repeat(t * 20f, 1f) > 0.5f ? 0.9f : 0.2f) : 0.45f;
                aim.startColor = aim.endColor = new Color(1f, 0.15f, 0.1f, a);
                yield return null;
            }
            SetTelegraph(false);
            aim.enabled = false;
            anim.Play("attack", 0.3f, true);
            var info = DamageInfo.Make(damage, origin, Team.Enemy);
            var arrow = GameAssets.I.Sprite("Arrow");
            var p = Projectile.Spawn(arrow != null ? arrow : RuntimeSprites.Square, origin, dir * 21f, info, new Color(1f, 0.8f, 0.8f), 1f);
            p.radius = 0.3f;
            Sfx.Play("shoot", 0.4f);
            yield return new WaitForSeconds(0.4f);
        }
    }

    /// <summary>Çılgın Köylü: oyuncuya doğru yay çizerek sıçrar, inişte şok dalgası.</summary>
    public class Leaper : Enemy
    {
        protected override void Init()
        {
            type = EnemyType.Leaper; displayName = EnemyFactory.Name(type);
            maxHp = 50; damage = 16; moveSpeed = 3f; attackRange = 7f; attackCooldown = 2f; goldValue = 7;
        }

        protected override void Start()
        {
            base.Start();
            if (anim != null) { anim.ShowPart("bow", false); anim.ShowPart("arrow", false); anim.Tint(new Color(0.9f, 0.8f, 0.7f)); }
        }

        protected override bool InAttackRange() => DistToPlayer <= attackRange && Mathf.Abs(player.position.y - transform.position.y) < 4f && Grounded();

        protected override IEnumerator Attack()
        {
            anim.Play("idle");
            yield return Telegraph(0.5f);
            if (!PlayerAlive) yield break;
            useCustomMovement = true;
            float dx = Mathf.Clamp(player.position.x - transform.position.x, -7f, 7f);
            float g = Physics2D.gravity.magnitude * rb.gravityScale;
            float vy = 13f;
            float flight = 2f * vy / g;
            rb.linearVelocity = new Vector2(dx / flight, vy);
            anim.Play("attack", flight, true);
            Sfx.Play("jump", 0.4f, 0.05f, 0.8f);
            yield return new WaitForSeconds(0.15f);
            float t = 0;
            while (!Grounded() && t < 2f) { t += Time.deltaTime; yield return null; }
            rb.linearVelocity = Vector2.zero;
            useCustomMovement = false;
            Fx.Ring(transform.position, 2f, new Color(0.9f, 0.7f, 0.5f), 0.3f);
            Fx.Debris(transform.position, new Color(0.6f, 0.5f, 0.4f), 8, 6f, 0.1f, 0.4f);
            Fx.Shake(0.15f);
            Sfx.Play("land", 0.6f, 0.05f, 0.7f);
            HitBox(new Vector2(0, 0.6f), new Vector2(3.6f, 1.4f), 1f, new Vector2(6f, 7f));
            anim.Play("hurt", 0.6f);
            yield return new WaitForSeconds(0.6f);
        }
    }

    /// <summary>Kalkanlı Muhafız: önden gelen hafif saldırıları bloklar. Arkadan, ağır saldırı veya statü efektiyle kır.</summary>
    public class Shielder : Enemy
    {
        float guardBrokenUntil;

        protected override void Init()
        {
            type = EnemyType.Shielder; displayName = EnemyFactory.Name(type);
            maxHp = 90; damage = 16; moveSpeed = 1.8f; attackRange = 1.9f; attackCooldown = 1.6f; goldValue = 10; knockResist = 0.5f;
        }

        protected override void Start()
        {
            base.Start();
            if (anim != null) anim.Tint(new Color(0.75f, 0.85f, 1f));
        }

        protected override float ModifyIncoming(ref DamageInfo info)
        {
            bool front = Mathf.Sign(info.sourcePos.x - transform.position.x) == Facing;
            if (front && !attacking && Time.time > guardBrokenUntil && !IsDisabled)
            {
                if (info.heavy || info.status == Status.Freeze)
                {
                    guardBrokenUntil = Time.time + 2.5f;
                    staggerUntil = Time.time + 0.9f;
                    Fx.Text(transform.position + Vector3.up * 2.6f, "Savunma kırıldı!", new Color(1f, 0.8f, 0.3f), 3.5f, 0.9f);
                    Sfx.Play("crit", 0.6f, 0.05f, 0.8f);
                    return info.amount;
                }
                Sfx.Play("block", 0.6f, 0.1f, 0.8f);
                Fx.Debris(transform.position + new Vector3(Facing * 0.6f, 1.1f), new Color(1f, 0.95f, 0.7f), 4, 4f, 0.08f, 0.3f);
                info.knockback *= 0.3f;
                if (info.source is Projectile p) { p.Finish(); return 0; }
                return info.amount * 0.1f;
            }
            return info.amount;
        }

        protected override IEnumerator Attack()
        {
            anim.Play("idle");
            yield return Telegraph(0.55f);
            anim.Play("attack", 0.5f, true);
            useCustomMovement = true;
            rb.linearVelocity = new Vector2(Facing * 6f, rb.linearVelocity.y);
            yield return new WaitForSeconds(0.12f);
            Sfx.Play("swingHeavy", 0.5f, 0.05f, 0.8f);
            Fx.Slash(transform.position + new Vector3(Facing * 0.9f, 1f), Facing, 1.4f, new Color(0.8f, 0.9f, 1f), -10, 0.14f);
            HitBox(new Vector2(1.1f, 1f), new Vector2(2.1f, 1.8f), 1.2f, new Vector2(11f, 6f));
            useCustomMovement = false;
            yield return new WaitForSeconds(0.5f);
        }
    }

    /// <summary>Dikenli Küre: havada süzülür, uyarıdan sonra oyuncuya doğru fırlar. Temas hasarı verir.</summary>
    public class Flyer : Enemy
    {
        SpriteRenderer body;
        float bobSeed;

        protected override void Init()
        {
            type = EnemyType.Flyer; displayName = EnemyFactory.Name(type);
            maxHp = 28; damage = 12; moveSpeed = 2.5f; attackRange = 6f; aggroRange = 11f; attackCooldown = 2f; goldValue = 5;
            contactDamage = true;
            col.offset = Vector2.zero;
            var sprite = GameAssets.I != null ? GameAssets.I.Sprite("Spike Ball") : null;
            body = Util.MakeSprite("Body", sprite != null ? sprite : RuntimeSprites.Circle, transform, transform.position, new Color(1f, 0.85f, 0.85f), 45, 1.3f);
            Util.MakeSprite("Eye", RuntimeSprites.Glow, body.transform, transform.position, new Color(1f, 0.2f, 0.1f, 0.8f), 46, 0.35f);
            bobSeed = Random.value * 10f;
        }

        protected override GameObject FlashRoot => body != null ? body.gameObject : gameObject;
        protected override Vector3 NumberAnchor => transform.position + Vector3.up * 0.8f;

        protected override void Patrol()
        {
            desiredVX = 0;
            rb.linearVelocity = new Vector2(Mathf.Sin(Time.time + bobSeed) * 0.8f, Mathf.Cos(Time.time * 1.7f + bobSeed) * 0.6f);
        }

        protected override void Chase()
        {
            Vector2 to = ((Vector2)player.position + Vector2.up * 2.2f - (Vector2)transform.position);
            Vector2 v = to.normalized * moveSpeed + new Vector2(0, Mathf.Sin(Time.time * 3f + bobSeed) * 0.8f);
            rb.linearVelocity = Vector2.Lerp(rb.linearVelocity, v, Time.deltaTime * 3f);
        }

        protected override bool InAttackRange() => DistToPlayer < attackRange && CanSeePlayer(attackRange);

        protected override void FixedUpdate() { }

        protected override void Update()
        {
            base.Update();
            if (body != null) body.transform.Rotate(0, 0, (attacking ? -900f : -120f) * Time.deltaTime);
        }

        protected override IEnumerator Attack()
        {
            rb.linearVelocity = Vector2.zero;
            SetTelegraph(true);
            Sfx.Play("telegraph", 0.3f, 0.05f, 1.4f);
            Vector3 basePos = transform.position;
            float t = 0;
            while (t < 0.55f)
            {
                t += Time.deltaTime;
                transform.position = basePos + (Vector3)Random.insideUnitCircle * 0.08f;
                if (body != null) body.color = Color.Lerp(Color.white, new Color(1f, 0.4f, 0.3f), Mathf.PingPong(t * 6f, 1f));
                yield return null;
            }
            SetTelegraph(false);
            if (body != null) body.color = new Color(1f, 0.85f, 0.85f);
            if (!PlayerAlive) yield break;
            Vector2 dir = ((Vector2)player.position + Vector2.up - (Vector2)transform.position).normalized;
            t = 0;
            while (t < 0.55f)
            {
                t += Time.deltaTime;
                rb.linearVelocity = dir * 13f;
                if (Physics2D.Raycast(transform.position, dir, 0.6f, Layers.SolidMask).collider != null) { dir = -dir * 0.5f; break; }
                yield return null;
            }
            rb.linearVelocity = dir * 2f;
            yield return new WaitForSeconds(0.6f);
        }

        protected override void OnDeath(DamageInfo info)
        {
            base.OnDeath(info);
            rb.gravityScale = 3f;
            if (body != null) StartCoroutine(FadeBody());
        }

        IEnumerator FadeBody()
        {
            float t = 0;
            while (t < 1.5f && body != null)
            {
                t += Time.deltaTime;
                var c = body.color; c.a = 1f - t / 1.5f; body.color = c;
                yield return null;
            }
        }
    }
}
