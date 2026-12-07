using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Rogue
{
    /// <summary>
    /// Kara Şövalye (boss). Kendine özgü görünüm: kara zırh, boynuzlu miğfer, kızıl gözler, yırtık pelerin, dev kara balta ve karanlık aura.
    /// Faz 1: balta kombosu, hücum (duvara çarparsa sersemler), sıçrayıp yere vurma (şok dalgaları), gölge adımı.
    /// Faz 2 (%50 altı): daha hızlı, kara alev yağmuru, sık gölge adımı ve yardımcı çağırma.
    /// </summary>
    public class Boss : Enemy
    {
        int phase = 1;
        int lastAttack = -1;
        bool introDone;
        BossLook look;

        static readonly Color SlashCol = new Color(0.75f, 0.12f, 0.2f);
        static readonly Color DarkFire = new Color(0.55f, 0.12f, 0.75f);

        protected override void Init()
        {
            type = EnemyType.Boss; displayName = EnemyFactory.Name(type);
            maxHp = 1100; damage = 18; moveSpeed = 3.2f; attackRange = 14f; aggroRange = 30f; attackCooldown = 0.9f;
            goldValue = 250; poise = 140; knockResist = 0.9f;
        }

        protected override void Start()
        {
            base.Start();
            look = gameObject.AddComponent<BossLook>();
            look.Apply(anim);
        }

        public void BeginFight()
        {
            introDone = true;
            aggro = true;
            Fx.Shake(0.5f);
            if (look != null) look.Roar();
        }

        protected override void Think()
        {
            if (!introDone) { desiredVX = 0; anim.Play("idle"); return; }
            if (phase == 1 && HpRatio < 0.5f) { StartCoroutine(PhaseTwo()); return; }
            if (attacking) return;
            FacePlayer();
            if (cooldownTimer <= 0 && PlayerAlive)
            {
                attackCo = StartCoroutine(AttackWrapperBoss());
                return;
            }
            if (DistToPlayerX > 3f) { desiredVX = DirToPlayer * moveSpeed; anim.Play("walk", 0.6f); }
            else { desiredVX = 0; anim.Play("idle"); }
        }

        IEnumerator AttackWrapperBoss()
        {
            attacking = true;
            desiredVX = 0;
            yield return Attack();
            attacking = false;
            cooldownTimer = (phase == 1 ? 1.1f : 0.6f) * Random.Range(0.8f, 1.2f);
            SetTelegraph(false);
            if (anim != null) anim.SetAlpha(1f);
            attackCo = null;
        }

        IEnumerator PhaseTwo()
        {
            phase = 2;
            Interrupt();
            attacking = true;
            desiredVX = 0;
            SetInvulnerable(1.6f);
            anim.Play("victory", 1.5f, true);
            Fx.Text(transform.position + Vector3.up * 5f, "ÖFKE!", new Color(1f, 0.25f, 0.2f), 7f, 1.4f);
            Fx.Shake(0.8f);
            Sfx.Play("explode", 0.8f, 0.05f, 0.6f);
            if (look != null) look.Enrage();
            for (int i = 0; i < 6; i++)
            {
                Fx.Ring(transform.position + Vector3.up * 1.9f, 2f + i, new Color(0.7f, 0.1f, 0.25f, 0.7f), 0.4f);
                yield return new WaitForSeconds(0.2f);
            }
            moveSpeed *= 1.35f;
            for (int i = -1; i <= 1; i += 2)
            {
                var pos = transform.position + new Vector3(i * 5f, 1f);
                Fx.Glow(pos + Vector3.up, 3f, new Color(0.5f, 0.1f, 0.8f, 0.8f), 0.6f);
                var add = EnemyFactory.Spawn(EnemyType.Grunt, pos, Game.I.run, false);
                Game.I.RegisterLevelObject(add.gameObject);
            }
            attacking = false;
            cooldownTimer = 0.5f;
        }

        protected override IEnumerator Attack()
        {
            int choice;
            float d = DistToPlayerX;
            do
            {
                if (d < 3.5f) choice = Random.value < 0.6f ? 0 : 2;
                else if (d > 8f) choice = Random.value < 0.45f ? 1 : (Random.value < 0.5f ? 2 : 4);
                else choice = Random.Range(0, phase == 2 ? 5 : 3);
                if (choice == 4 && phase == 1 && Random.value < 0.5f) choice = 1;
            } while (choice == lastAttack && Random.value < 0.7f);
            lastAttack = choice;

            switch (choice)
            {
                case 0: yield return Combo(); break;
                case 1: yield return Charge(); break;
                case 2: yield return LeapSlam(); break;
                case 3: yield return FireVolley(); break;
                default: yield return ShadowStep(); break;
            }
        }

        IEnumerator Combo()
        {
            int hits = phase == 2 ? 4 : 3;
            for (int i = 0; i < hits; i++)
            {
                FacePlayer();
                yield return Telegraph(i == 0 ? 0.55f : 0.28f, i == 0);
                anim.Play("attack", 0.4f, true);
                useCustomMovement = true;
                rb.linearVelocity = new Vector2(Facing * 9f, rb.linearVelocity.y);
                yield return new WaitForSeconds(0.1f);
                Sfx.Play("swingHeavy", 0.7f, 0.05f, 0.7f);
                Fx.Slash(transform.position + new Vector3(Facing * 1.7f, 2f), Facing, 2.2f, SlashCol, i % 2 == 0 ? 20 : -30, 0.17f);
                HitBox(new Vector2(2f, 1.9f), new Vector2(3.6f, 3.2f), 1f, new Vector2(10f, 6f));
                rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
                useCustomMovement = false;
                yield return new WaitForSeconds(0.22f);
            }
            yield return new WaitForSeconds(0.4f);
        }

        IEnumerator Charge()
        {
            FacePlayer();
            yield return Telegraph(0.75f);
            anim.Play("walk", 0.25f);
            useCustomMovement = true;
            float t = 0;
            bool hitPlayer = false, hitWall = false;
            while (t < 1.6f)
            {
                t += Time.deltaTime;
                if (WallAhead(Facing)) { hitWall = true; break; }
                rb.linearVelocity = new Vector2(Facing * 17f, rb.linearVelocity.y);
                if (!hitPlayer && HitBox(new Vector2(0.6f, 1.9f), new Vector2(2.2f, 3.2f), 1.3f, new Vector2(14f, 8f))) hitPlayer = true;
                if (look != null && Random.value < 0.7f) look.Wisp(transform.position + new Vector3(-Facing * 0.8f, Random.Range(0.3f, 2.8f)), 0.9f);
                yield return null;
            }
            rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
            useCustomMovement = false;
            if (hitWall)
            {
                Fx.Shake(0.7f);
                Sfx.Play("explode", 0.7f, 0.05f, 0.8f);
                Fx.Text(transform.position + Vector3.up * 4.5f, "Sersemledi!", new Color(1f, 0.9f, 0.3f), 4.5f, 1f);
                ApplyStatus(Status.Stun, phase == 2 ? 1.3f : 2f);
                for (int i = 0; i < 4; i++)
                {
                    var info = DamageInfo.Make(damage * 0.6f, transform.position, Team.Enemy);
                    var rock = GameAssets.I.Sprite("Rock 01");
                    var p = Projectile.Spawn(rock != null ? rock : RuntimeSprites.Square, transform.position + new Vector3(Random.Range(-6f, 6f), 9f), Vector2.down * 2f, info, Color.white, 1f);
                    p.gravity = 20f;
                    p.radius = 0.4f;
                    p.rotateToVelocity = false;
                }
            }
            else yield return new WaitForSeconds(0.5f);
        }

        IEnumerator LeapSlam()
        {
            FacePlayer();
            yield return Telegraph(0.5f);
            if (!PlayerAlive) yield break;
            useCustomMovement = true;
            anim.Play("attack", 1.2f, true);
            float g = Physics2D.gravity.magnitude * rb.gravityScale;
            float vy = 19f;
            float flight = 2f * vy / g;
            float dx = Mathf.Clamp(player.position.x - transform.position.x, -12f, 12f);
            rb.linearVelocity = new Vector2(dx / flight, vy);
            Sfx.Play("jump", 0.7f, 0.05f, 0.6f);
            yield return new WaitForSeconds(0.2f);
            float t = 0;
            while (!Grounded() && t < 3f) { t += Time.deltaTime; yield return null; }
            rb.linearVelocity = Vector2.zero;
            useCustomMovement = false;
            Fx.Shake(0.7f);
            Fx.Ring(transform.position, 4f, new Color(0.8f, 0.2f, 0.3f), 0.4f);
            Sfx.Play("explode", 0.8f, 0.05f, 0.7f);
            if (look != null) for (int i = 0; i < 10; i++) look.Wisp(transform.position + new Vector3(Random.Range(-2.5f, 2.5f), 0.2f), 1.2f);
            HitBox(new Vector2(0, 1f), new Vector2(5f, 2f), 1.2f, new Vector2(10f, 9f));
            int waves = phase == 2 ? 2 : 1;
            for (int w = 0; w < waves; w++)
            {
                for (int dir = -1; dir <= 1; dir += 2)
                {
                    var info = DamageInfo.Make(damage * 0.8f, transform.position, Team.Enemy);
                    var p = Projectile.Spawn(RuntimeSprites.Triangle, transform.position + new Vector3(dir * 1.2f, 0.05f), new Vector2(dir * (9f + w * 3f), 0), info, new Color(0.75f, 0.15f, 0.3f), 1.4f);
                    p.radius = 0.5f;
                    p.rotateToVelocity = false;
                    p.reflectable = false;
                    p.life = 2.5f;
                    p.explodeColor = new Color(0.7f, 0.15f, 0.3f);
                    p.gameObject.AddComponent<Trail>().Init(new Color(0.6f, 0.1f, 0.3f, 0.45f));
                }
                yield return new WaitForSeconds(0.35f);
            }
            anim.Play("idle");
            yield return new WaitForSeconds(0.5f);
        }

        IEnumerator FireVolley()
        {
            anim.Play("casting", 1f, true, true);
            yield return Telegraph(0.6f);
            for (int i = 0; i < 6; i++)
            {
                if (!PlayerAlive) break;
                Vector3 from = transform.position + new Vector3(Random.Range(-2f, 2f), 5f);
                Vector2 dir = ((Vector2)player.position + Vector2.up - (Vector2)from).normalized;
                var info = DamageInfo.Make(damage * 0.7f, from, Team.Enemy);
                var p = Projectile.Spawn(RuntimeSprites.Glow, from, dir * 9f, info, DarkFire, 0.95f);
                p.radius = 0.35f;
                p.homing = 0.6f;
                p.rotateToVelocity = false;
                p.explodeColor = DarkFire;
                p.gameObject.AddComponent<Trail>().Init(new Color(0.35f, 0.05f, 0.5f, 0.5f));
                Sfx.Play("shoot", 0.4f, 0.1f, 0.55f);
                yield return new WaitForSeconds(0.22f);
            }
            yield return new WaitForSeconds(0.6f);
        }

        /// <summary>Gölge adımı: kara dumana dönüşür, oyuncunun arkasında belirip baltayı indirir.</summary>
        IEnumerator ShadowStep()
        {
            if (!PlayerAlive) yield break;
            FacePlayer();
            anim.Play("casting", 0.5f, true, true);
            yield return Telegraph(0.35f);
            Sfx.Play("roll", 0.8f, 0.05f, 0.5f);
            for (int i = 0; i < 14; i++) look?.Wisp(transform.position + new Vector3(Random.Range(-1f, 1f), Random.Range(0.2f, 3.4f)), 1.3f);
            anim.SetAlpha(0f);
            SetInvulnerable(0.7f);
            rb.linearVelocity = Vector2.zero;
            yield return new WaitForSeconds(0.45f);

            var pc = PlayerController.I;
            int pf = pc != null ? pc.Facing : 1;
            float tx = player.position.x - pf * 2.4f;
            var lb = Game.I.level.bounds;
            if (tx < lb.xMin + 3 || tx > lb.xMax - 3 || Physics2D.OverlapBox(new Vector2(tx, player.position.y + 1.6f), new Vector2(1.4f, 3f), 0, Layers.GroundMask))
                tx = player.position.x + pf * 2.4f;
            var hit = Physics2D.Raycast(new Vector2(tx, player.position.y + 1.5f), Vector2.down, 20f, Layers.GroundMask);
            float ty = hit.collider != null ? hit.point.y + 0.05f : transform.position.y;
            transform.position = new Vector3(tx, ty);
            Physics2D.SyncTransforms();
            FacePlayer();
            anim.SetAlpha(1f);
            for (int i = 0; i < 14; i++) look?.Wisp(transform.position + new Vector3(Random.Range(-1f, 1f), Random.Range(0.2f, 3.4f)), 1.1f);
            Fx.Glow(transform.position + Vector3.up * 2f, 3.2f, new Color(0.45f, 0.05f, 0.25f, 0.8f), 0.35f);
            yield return Telegraph(phase == 2 ? 0.28f : 0.36f, true);
            anim.Play("attack", 0.4f, true);
            Sfx.Play("swingHeavy", 0.8f, 0.05f, 0.6f);
            Fx.Slash(transform.position + new Vector3(Facing * 1.6f, 2.1f), Facing, 2.6f, SlashCol, -50, 0.2f);
            HitBox(new Vector2(1.8f, 1.8f), new Vector2(3.8f, 3.6f), 1.25f, new Vector2(12f, 8f));
            yield return new WaitForSeconds(0.55f);
        }

        protected override void OnDeath(DamageInfo info)
        {
            if (look != null) look.Die();
            base.OnDeath(info);
            if (Game.I != null) Game.I.OnBossKilled();
        }
    }

    /// <summary>
    /// Kara Şövalye'nin görünümü: Miniature Army iskeletinin üstüne kara zırh, kara tüylü miğfer, hilal balta;
    /// kodla çizilen boynuzlar, kızıl göz parıltısı, rüzgârda dalgalanan yırtık pelerin ve sürekli yükselen kara duman.
    /// </summary>
    public class BossLook : MonoBehaviour
    {
        CharacterAnim anim;
        Transform cape;
        readonly List<SpriteRenderer> eyes = new List<SpriteRenderer>();
        float wispTimer;
        bool enraged, dead;
        Rigidbody2D rb;
        Color wispColor = new Color(0.08f, 0.02f, 0.07f, 0.6f);

        static Sprite horns, capeSprite;

        static Sprite Horns => horns ??= RuntimeSprites.FromAscii(new[]
        {
            "t......................t",
            "to....................ot",
            "tbo..................obt",
            ".sbo................obs.",
            ".sbbo..............obbs.",
            "..sbbo............obbs..",
            "..osbbo..........obbso..",
            "...osbbo........obbso...",
            "....osbbbo....obbbso....",
            ".....oosbbbbbbbbsoo.....",
            ".......oooooooooo.......",
        }, new Dictionary<char, Color>
        {
            { 't', new Color(0.55f, 0.1f, 0.1f) }, { 'o', new Color(0.1f, 0.08f, 0.08f) },
            { 'b', new Color(0.86f, 0.8f, 0.68f) }, { 's', new Color(0.55f, 0.5f, 0.42f) },
        }, new Vector2(0.5f, 0.15f), 32f);

        static Sprite CapeSprite => capeSprite ??= RuntimeSprites.FromAscii(new[]
        {
            ".oooooooooooo.",
            "ohhrrrrrrrrrdo",
            "ohrrrrrrrrrrdo",
            "orhrrrrrrrrddo",
            "orrrrrrrrrrddo",
            "orrhrrrrrrdddo",
            "orrrrrrrrrrddo",
            "orrrhrrrrrdddo",
            "orrrrrrrrrdddo",
            "orrrrhrrrrdddo",
            "orrrrrrrrrrddo",
            "orrrrrhrrrdddo",
            "orrrrrrrrrrddo",
            "orrrrrrrrrdddo",
            "orrrrrrrrdddo.",
            "orrrorrrrrddo.",
            "orro.orrrrdo..",
            "oro..orrrddo..",
            "oo...orrrdo...",
            "o.....orro....",
            "......oro.....",
            ".......o......",
        }, new Dictionary<char, Color>
        {
            { 'o', new Color(0.06f, 0.02f, 0.03f) }, { 'r', new Color(0.34f, 0.05f, 0.08f) },
            { 'd', new Color(0.2f, 0.03f, 0.05f) }, { 'h', new Color(0.5f, 0.1f, 0.12f) },
        }, new Vector2(0.5f, 1f), 24f);

        public void Apply(CharacterAnim a)
        {
            anim = a;
            rb = GetComponent<Rigidbody2D>();
            if (anim == null || anim.model == null) return;
            var A = GameAssets.I;

            // Kara zırh parçaları
            anim.SetPartSprite("Body", A.Sprite("army/knight-body-black"));
            anim.SetPartSprite("Head", A.Sprite("army/helmet-black"));
            var weapon = anim.SetPartSprite("sword", A.Sprite("army/polearm"));
            anim.ShowPart("shield", false);
            var steel = new Color(0.36f, 0.34f, 0.42f);
            foreach (var part in new[] { "Front arm", "Back arm", "Front leg", "Back leg" }) anim.RecolorPart(part, steel);
            anim.RecolorPart("Head", new Color(0.5f, 0.47f, 0.56f));
            anim.RecolorPart("Body", new Color(0.8f, 0.75f, 0.85f));
            anim.RecolorPart("sword", new Color(0.75f, 0.68f, 0.78f));

            int minOrder = int.MaxValue;
            foreach (var r in anim.model.GetComponentsInChildren<SpriteRenderer>(true)) minOrder = Mathf.Min(minOrder, r.sortingOrder);

            // Boynuzlar + kızıl gözler (miğfere bağlı, animasyonla birlikte hareket eder)
            var head = anim.FindPart("Head");
            var headSr = head != null ? head.GetComponent<SpriteRenderer>() : null;
            if (headSr != null && headSr.sprite != null)
            {
                var hb = headSr.sprite.bounds;
                var h = Child("Horns", head, Horns, new Vector3(hb.center.x, hb.max.y - hb.size.y * 0.22f), headSr.sortingOrder - 1);
                h.transform.localScale = Vector3.one * (hb.size.x * 2.3f / Horns.bounds.size.x);
                Vector3 eyePos = new Vector3(hb.min.x + hb.size.x * 0.3f, hb.center.y - hb.size.y * 0.02f);
                var e1 = Child("Eye", head, RuntimeSprites.Glow, eyePos, headSr.sortingOrder + 2);
                e1.color = new Color(1f, 0.15f, 0.1f, 1f); e1.transform.localScale = Vector3.one * hb.size.x * 0.22f;
                var e2 = Child("EyeGlow", head, RuntimeSprites.Glow, eyePos, headSr.sortingOrder + 2);
                e2.color = new Color(1f, 0.1f, 0.05f, 0.45f); e2.transform.localScale = Vector3.one * hb.size.x * 0.7f;
                eyes.Add(e1); eyes.Add(e2);
            }

            // Pelerin (gövdenin arkasında)
            var body = anim.FindPart("Body");
            var bodySr = body != null ? body.GetComponent<SpriteRenderer>() : null;
            if (bodySr != null && bodySr.sprite != null)
            {
                var bb = bodySr.sprite.bounds;
                var c = Child("Cape", body, CapeSprite, new Vector3(bb.center.x + bb.extents.x * 0.35f, bb.max.y - bb.size.y * 0.08f), minOrder - 1);
                c.transform.localScale = Vector3.one * (bb.size.y * 1.2f / CapeSprite.bounds.size.y);
                cape = c.transform;
            }

            // Baltanın ağzında kızıl parıltı
            if (weapon != null && weapon.sprite != null)
            {
                var wb = weapon.sprite.bounds;
                var g = Child("AxeGlow", weapon.transform, RuntimeSprites.Glow, new Vector3(wb.min.x + wb.size.x * 0.3f, wb.max.y - wb.size.y * 0.15f), weapon.sortingOrder - 1);
                g.color = new Color(0.8f, 0.1f, 0.2f, 0.35f);
                g.transform.localScale = Vector3.one * wb.size.x * 1.4f;
            }

            anim.RefreshRenderers();
            Game.I.SpawnPointLight(transform.position + Vector3.up * 2.5f, new Color(1f, 0.2f, 0.25f), 5f, 0.8f, transform);
        }

        static SpriteRenderer Child(string name, Transform parent, Sprite sprite, Vector3 localPos, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
            return sr;
        }

        public void Roar()
        {
            Sfx.Play("explode", 0.6f, 0.02f, 0.45f);
            for (int i = 0; i < 18; i++) Wisp(transform.position + new Vector3(Random.Range(-1.4f, 1.4f), Random.Range(0.2f, 3.8f)), 1.4f);
            Fx.Ring(transform.position + Vector3.up * 2f, 4f, new Color(0.6f, 0.08f, 0.2f, 0.8f), 0.5f);
        }

        public void Enrage()
        {
            enraged = true;
            wispColor = new Color(0.25f, 0.02f, 0.06f, 0.65f);
            foreach (var e in eyes) if (e != null) e.transform.localScale *= 1.4f;
            if (anim != null) anim.Tint(new Color(1f, 0.72f, 0.72f));
        }

        public void Die()
        {
            dead = true;
            foreach (var e in eyes) if (e != null) e.enabled = false;
            for (int i = 0; i < 30; i++) Wisp(transform.position + new Vector3(Random.Range(-1.5f, 1.5f), Random.Range(0.2f, 4f)), 2f);
        }

        /// <summary>Yükselen kara duman parçacığı.</summary>
        public void Wisp(Vector3 pos, float life)
        {
            var sr = Util.MakeSprite("Wisp", RuntimeSprites.Glow, Game.I.LevelRoot, pos, wispColor, 39, Random.Range(0.6f, 1.2f));
            sr.gameObject.AddComponent<Rise>().Init(life, new Vector2(Random.Range(-0.4f, 0.4f), Random.Range(0.8f, 1.8f)));
        }

        void Update()
        {
            if (anim == null || dead) return;
            float t = Time.time;
            // Pelerin: rüzgârda ve harekete göre dalgalanır (yerel uzayda arka taraf +x)
            if (cape != null)
            {
                float speed = rb != null ? Mathf.Abs(rb.linearVelocity.x) : 0;
                float ang = 6f + Mathf.Sin(t * 2.2f) * 4f + Mathf.Min(speed * 2.2f, 28f);
                cape.localRotation = Quaternion.Euler(0, 0, ang);
            }
            // Göz nabzı
            for (int i = 0; i < eyes.Count; i++)
            {
                if (eyes[i] == null) continue;
                var c = eyes[i].color;
                c.a = (i == 0 ? 0.85f : 0.35f) + Mathf.Sin(t * (enraged ? 9f : 4f)) * 0.15f;
                eyes[i].color = c;
            }
            // Sürekli aura
            wispTimer -= Time.deltaTime;
            if (wispTimer <= 0)
            {
                wispTimer = enraged ? 0.05f : 0.09f;
                Wisp(transform.position + new Vector3(Random.Range(-1.1f, 1.1f), Random.Range(0f, 1.2f)), Random.Range(0.8f, 1.4f));
                if (enraged && Random.value < 0.5f)
                {
                    var e = Util.MakeSprite("Ember", RuntimeSprites.Glow, Game.I.LevelRoot, transform.position + new Vector3(Random.Range(-1f, 1f), Random.Range(0.5f, 3f)), new Color(1f, 0.35f, 0.15f, 0.9f), 41, 0.18f);
                    e.gameObject.AddComponent<Rise>().Init(0.9f, new Vector2(Random.Range(-0.6f, 0.6f), 2.5f));
                }
            }
        }
    }

    /// <summary>Yükselip büyüyerek sönen parçacık.</summary>
    public class Rise : MonoBehaviour
    {
        float life, t; Vector2 vel; SpriteRenderer sr; Color c0; Vector3 s0;
        public void Init(float life, Vector2 vel) { this.life = life; this.vel = vel; sr = GetComponent<SpriteRenderer>(); c0 = sr.color; s0 = transform.localScale; }
        void Update()
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / life);
            transform.position += (Vector3)(vel * Time.deltaTime);
            transform.localScale = s0 * (1f + k * 0.8f);
            var c = c0; c.a = c0.a * Mathf.Sin(k * Mathf.PI); sr.color = c;
            if (t >= life) Destroy(gameObject);
        }
    }
}
