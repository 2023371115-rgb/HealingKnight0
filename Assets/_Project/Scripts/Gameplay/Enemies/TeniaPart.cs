using HealingKnight.Core.Combat;
using HealingKnight.Core.Damage;
using HealingKnight.Gameplay.Combat;
using UnityEngine;

namespace HealingKnight.Gameplay.Enemies
{
    // A piece never enters the arena's list of enemies or grants a second boss reward.
    public sealed class TeniaPart : MonoBehaviour, IDamageable
    {
        public enum Kind { Immature, Mature, Gravid, Loose, Egg }
        public int Id { get; private set; }
        public Kind Type { get; private set; }
        public SpriteRenderer Visual { get; private set; }
        public Hurtbox Box { get; private set; }
        public float Health01 => fraction;
        public Team Team => Team.Enemy;
        public bool IsAlive => gameObject.activeSelf && fraction > 0f && owner.Alive;
        internal float age, size, lifetime;
        internal Vector2 origin, destination, worldPosition;
        internal bool released;
        private TeniaBoss owner;
        private float fraction, maxHealth;

        internal void Init(TeniaBoss boss, int id)
        {
            owner = boss;
            Id = id;
            Visual = gameObject.AddComponent<SpriteRenderer>();
            Box = gameObject.AddComponent<Hurtbox>();
            gameObject.SetActive(false);
        }

        internal void Spawn(Kind type, float hp, float width, Vector2 position)
        {
            fraction = 1f;
            age = 0f;
            released = false;
            Resize(type, hp, width);
            transform.position = position;
            transform.rotation = Quaternion.identity;
            origin = destination = worldPosition = position;
            Visual.color = Color.white;
            gameObject.SetActive(true);
        }

        internal void Resize(Kind type, float hp, float width)
        {
            Type = type;
            maxHealth = Mathf.Max(1f, hp);
            size = width;
            Box.SetBox(Vector2.zero, new Vector2(width * .76f, width * .55f));
            transform.localScale = Vector3.one * width;
        }

        public HitResult ApplyDamage(DamageInfo hit)
        {
            if (!IsAlive || hit.sourceTeam == Team.Enemy) return HitResult.Ignored;
            if (!owner.FirstHitOfAttack(hit)) return HitResult.Ignored;
            EnemyData data = owner.SegmentData;
            var table = owner.Vital.Table;
            var effectiveness = Effectiveness.Effective;
            float damage = hit.amount;
            if (hit.medication != null && table != null)
            {
                effectiveness = data.Evaluate(table, hit.medication);
                damage *= table.GetMultiplier(effectiveness);
            }
            else if (hit.kind == DamageKind.Melee) damage *= data.meleeDamageTakenMultiplier;

            if (damage <= 0f)
            {
                owner.Resisted();
                return new HitResult { outcome = HitOutcome.Resisted, effectiveness = effectiveness };
            }
            float dealt = Mathf.Min(damage, fraction * maxHealth);
            fraction = Mathf.Max(0f, fraction - damage / maxHealth);
            bool killed = fraction <= 0f;
            owner.BodyHit(hit, dealt);
            if (killed) owner.Cut(this);
            return new HitResult { damageDealt = dealt, effectiveness = effectiveness,
                outcome = killed ? HitOutcome.Killed : HitOutcome.Damaged };
        }
    }
}
