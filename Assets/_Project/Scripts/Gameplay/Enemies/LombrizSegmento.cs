using HealingKnight.Core.Combat;
using HealingKnight.Core.Damage;
using HealingKnight.Gameplay.Combat;
using UnityEngine;

namespace HealingKnight.Gameplay.Enemies
{
    /// <summary>
    /// Un anillo del cuerpo de la lombriz. TODO el cuerpo se puede golpear, no solo la cabeza: el daño va a la
    /// misma vida del jefe (no es un pedazo aparte como los anillos de la Tenia, así que no se corta ni da
    /// recompensa propia). El jefe prende y apaga estas zonas según qué anillos están fuera de la tierra.
    /// </summary>
    public sealed class LombrizSegmento : MonoBehaviour, IDamageable
    {
        private EnemyHealth health;

        public Hurtbox Box { get; private set; }
        public Team Team => Team.Enemy;
        public bool IsAlive => health != null && health.IsAlive;

        internal void Init(EnemyHealth vital)
        {
            health = vital;
            Box = gameObject.AddComponent<Hurtbox>();
            Box.enabled = false;
        }

        /// <summary>Tamaño de la zona golpeable (el anillo es redondo: un cuadrado un poco menor que su grosor).</summary>
        internal void Resize(float grosor)
        {
            if (Box != null) Box.SetBox(Vector2.zero, Vector2.one * (grosor * 0.85f));
        }

        public HitResult ApplyDamage(DamageInfo hit) =>
            health != null ? health.ApplyDamage(hit) : HitResult.Ignored;
    }
}
