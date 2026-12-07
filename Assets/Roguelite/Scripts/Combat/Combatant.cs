using UnityEngine;

namespace Rogue
{
    /// <summary>Oyuncu ve düşmanların ortak tabanı: can, hasar, durum efektleri.</summary>
    public abstract class Combatant : MonoBehaviour, IDamageable
    {
        [Header("Can")]
        public float maxHp = 100;
        public float hp = 100;
        public bool dead;

        protected float invulnerableUntil;
        protected float burnUntil, freezeUntil, stunUntil, bleedUntil;
        protected int bleedStacks;
        protected float burnDps;
        float dotTick;

        public abstract Team Team { get; }
        public bool IsAlive => !dead;
        public bool IsBurning => Time.time < burnUntil;
        public bool IsFrozen => Time.time < freezeUntil;
        public bool IsStunnedRaw => Time.time < stunUntil;
        public bool IsBleeding => Time.time < bleedUntil && bleedStacks > 0;
        public bool IsDisabled => IsFrozen || IsStunnedRaw;
        public bool Invulnerable => Time.time < invulnerableUntil;
        public float HpRatio => maxHp <= 0 ? 0 : hp / maxHp;

        /// <summary>Gelen hasarı değiştirmek (blok, kalkan, zırh) için. Negatif dönerse tamamen engellendi.</summary>
        protected virtual float ModifyIncoming(ref DamageInfo info) => info.amount;
        protected virtual void OnDamaged(DamageInfo info, float dealt) { }
        protected virtual void OnDeath(DamageInfo info) { }
        protected virtual Vector3 NumberAnchor => transform.position + Vector3.up * 1.6f;
        protected virtual GameObject FlashRoot => gameObject;

        public void SetInvulnerable(float duration)
        {
            invulnerableUntil = Mathf.Max(invulnerableUntil, Time.time + duration);
        }

        public virtual float TakeDamage(DamageInfo info)
        {
            if (dead) return 0;
            if (Invulnerable && !info.unblockable) return 0;

            float amount = ModifyIncoming(ref info);
            if (amount <= 0) return 0;

            hp -= amount;
            ApplyStatus(info.status, info.statusDuration, amount);

            bool isPlayer = Team == Team.Player;
            Fx.DamageNumber(NumberAnchor, amount, info.crit, isPlayer ? new Color(1f, 0.35f, 0.3f) : (Color?)null);
            Fx.Flash(FlashRoot, isPlayer ? new Color(1f, 0.25f, 0.25f) : Color.white, info.crit ? 0.1f : 0.07f);

            OnDamaged(info, amount);

            if (hp <= 0)
            {
                hp = 0;
                dead = true;
                OnDeath(info);
            }
            return amount;
        }

        public void ApplyStatus(Status s, float duration, float baseAmount = 10f)
        {
            if (s == Status.None || dead) return;
            switch (s)
            {
                case Status.Burn:
                    burnUntil = Time.time + duration;
                    burnDps = Mathf.Max(burnDps, Mathf.Max(4f, baseAmount * 0.35f));
                    break;
                case Status.Bleed:
                    bleedUntil = Time.time + duration;
                    bleedStacks = Mathf.Min(bleedStacks + 1, 6);
                    break;
                case Status.Freeze:
                    freezeUntil = Time.time + duration;
                    Fx.Glow(transform.position + Vector3.up, 2.2f, new Color(0.5f, 0.85f, 1f, 0.7f), 0.4f);
                    break;
                case Status.Stun:
                    stunUntil = Mathf.Max(stunUntil, Time.time + duration);
                    break;
            }
        }

        public void ClearStatuses()
        {
            burnUntil = freezeUntil = stunUntil = bleedUntil = 0;
            bleedStacks = 0;
            burnDps = 0;
        }

        protected virtual void Update()
        {
            if (dead) return;
            dotTick += Time.deltaTime;
            if (dotTick >= 0.5f)
            {
                dotTick = 0;
                float dot = 0;
                if (IsBurning)
                {
                    dot += burnDps * 0.5f;
                    Fx.Debris(transform.position + Vector3.up * Random.Range(0.4f, 1.6f), new Color(1f, 0.55f, 0.1f), 2, 3f, 0.1f, 0.5f);
                }
                else burnDps = 0;
                if (IsBleeding)
                {
                    dot += bleedStacks * 3f * 0.5f;
                    Fx.Debris(transform.position + Vector3.up, new Color(0.7f, 0.05f, 0.05f), 2, 2f, 0.08f, 0.5f);
                }
                else bleedStacks = 0;

                if (dot > 0)
                {
                    hp -= dot;
                    Fx.DamageNumber(NumberAnchor, dot, false, IsBurning ? new Color(1f, 0.6f, 0.2f) : new Color(0.85f, 0.15f, 0.15f));
                    if (hp <= 0)
                    {
                        hp = 0;
                        dead = true;
                        OnDeath(DamageInfo.Make(dot, transform.position, Team == Team.Player ? Team.Enemy : Team.Player));
                    }
                }
            }
        }
    }
}
