using System.Collections.Generic;
using UnityEngine;

namespace Rogue
{
    /// <summary>Ok, ateş topu, büyü mermisi, bomba. Karakterlere çarpmayı overlap ile, zemine çarpmayı raycast ile kontrol eder.</summary>
    public class Projectile : MonoBehaviour
    {
        public DamageInfo damage;
        public Vector2 velocity;
        public float gravity;
        public float radius = 0.25f;
        public float life = 4f;
        public int pierce;
        public bool reflectable = true;
        public bool rotateToVelocity = true;
        public float explodeRadius;         // >0 ise patlar
        public float fuse;                  // >0 ise zemine çarpınca sekip süre dolunca patlar (bomba)
        public float homing;                // düşmana doğru dönüş hızı
        public Color explodeColor = new Color(1f, 0.6f, 0.2f);
        public System.Action<Vector3> onExplode;

        readonly List<IDamageable> hits = new List<IDamageable>();
        readonly List<IDamageable> buffer = new List<IDamageable>();
        float t;
        bool done;
        SpriteRenderer sr;

        public static Projectile Spawn(Sprite sprite, Vector3 pos, Vector2 velocity, DamageInfo dmg, Color color, float scale = 1f, int order = 110)
        {
            var srr = Util.MakeSprite("Projectile", sprite, null, pos, color, order, scale);
            var p = srr.gameObject.AddComponent<Projectile>();
            p.sr = srr;
            p.velocity = velocity;
            p.damage = dmg;
            return p;
        }

        public void Reflect(Team newTeam)
        {
            damage.team = newTeam;
            velocity = -velocity * 1.4f;
            damage.amount *= 2f;
            damage.crit = true;
            hits.Clear();
            if (sr != null) sr.color = new Color(1f, 0.95f, 0.4f);
        }

        void Update()
        {
            if (done) return;
            float dt = Time.deltaTime;
            t += dt;
            if (t >= life) { Finish(); return; }

            if (homing > 0)
            {
                Transform target = FindTarget();
                if (target != null)
                {
                    Vector2 to = ((Vector2)target.position + Vector2.up - (Vector2)transform.position).normalized;
                    float speed = velocity.magnitude;
                    velocity = Vector2.Lerp(velocity.normalized, to, homing * dt).normalized * speed;
                }
            }

            velocity.y -= gravity * dt;
            Vector2 pos = transform.position;
            Vector2 step = velocity * dt;

            var hit = Physics2D.CircleCast(pos, radius * 0.6f, step.normalized, step.magnitude, Layers.SolidMask);
            if (hit.collider != null)
            {
                if (fuse > 0)
                {
                    transform.position = hit.centroid + hit.normal * 0.05f;
                    velocity = Vector2.Reflect(velocity, hit.normal) * 0.45f;
                    if (velocity.magnitude < 1.5f) velocity = Vector2.zero;
                }
                else
                {
                    transform.position = hit.centroid;
                    Finish();
                    return;
                }
            }
            else transform.position = pos + step;

            if (rotateToVelocity && velocity.sqrMagnitude > 0.1f)
                transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg);

            if (fuse > 0)
            {
                if (t >= fuse) Finish();
                return;
            }

            Util.FindTargetsCircle(transform.position, radius, damage.team, buffer);
            foreach (var d in buffer)
            {
                if (hits.Contains(d)) continue;
                hits.Add(d);
                if (explodeRadius > 0) { Finish(); return; }
                var info = damage;
                info.sourcePos = (Vector2)transform.position - velocity.normalized;
                info.isProjectile = true;
                info.source = this;
                float dealt = d.TakeDamage(info);
                if (done) return; // kalkan tarafından yansıtıldıysa
                if (dealt > 0)
                {
                    Fx.Debris(transform.position, explodeColor, 4, 4f, 0.1f, 0.4f);
                    if (damage.team == Team.Player) PlayerCombat.NotifyHit(dealt, info.crit);
                }
                if (damage.team != info.team) return; // yansıtıldı
                if (pierce-- <= 0) { Finish(); return; }
            }
        }

        Transform FindTarget()
        {
            if (damage.team == Team.Enemy)
                return PlayerController.I != null ? PlayerController.I.transform : null;
            float best = 9f * 9f; Transform bt = null;
            foreach (var e in Enemy.All)
            {
                if (e == null || e.dead) continue;
                float d = ((Vector2)e.transform.position - (Vector2)transform.position).sqrMagnitude;
                if (d < best) { best = d; bt = e.transform; }
            }
            return bt;
        }

        public void Finish()
        {
            if (done) return;
            done = true;
            if (explodeRadius > 0)
            {
                Fx.Ring(transform.position, explodeRadius, explodeColor, 0.35f);
                Fx.Glow(transform.position, explodeRadius * 1.6f, explodeColor, 0.3f);
                Fx.Debris(transform.position, explodeColor, 14, 9f, 0.15f, 0.6f);
                Fx.Shake(0.35f);
                Sfx.Play("explode", 0.9f);
                Util.FindTargetsCircle(transform.position, explodeRadius, damage.team, buffer);
                foreach (var d in buffer)
                {
                    var info = damage;
                    info.sourcePos = transform.position;
                    float dealt = d.TakeDamage(info);
                    if (dealt > 0 && damage.team == Team.Player) PlayerCombat.NotifyHit(dealt, info.crit);
                }
                onExplode?.Invoke(transform.position);
            }
            else
            {
                Fx.Debris(transform.position, explodeColor, 3, 3f, 0.08f, 0.3f);
            }
            Destroy(gameObject);
        }

        /// <summary>Kalkan/parry için: belirli alandaki düşman mermilerini bulur.</summary>
        public static readonly List<Projectile> Live = new List<Projectile>();
        void OnEnable() { Live.Add(this); }
        void OnDisable() { Live.Remove(this); }
    }
}
