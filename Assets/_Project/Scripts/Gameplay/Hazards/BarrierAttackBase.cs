using HealingKnight.Gameplay.Enemies;
using HealingKnight.Gameplay.Player;
using UnityEngine;

namespace HealingKnight.Gameplay.Hazards
{
    /// <summary>
    /// Ciclo de ataque común de las barreras V2: espera a que Knight entre en el alcance, respeta el intervalo entre ataques,
    /// lanza la anticipación en BarrierV2Visual y llama a OnReleased() en el frame de expulsión.
    /// Los parámetros viven en TreatableObstacle (Inspector). Al morir la barrera se llama Cancel() y no hay más ataques.
    /// </summary>
    public abstract class BarrierAttackBase : MonoBehaviour
    {
        private float nextAttackTime;
        private bool cancelled;

        protected TreatableObstacle Owner { get; private set; }
        protected EnemyHealth Health { get; private set; }
        internal BarrierV2Visual Visual => Owner != null ? Owner.V2 : null;

        /// <summary>Hacia qué lado mira el ataque actual (solo la mucosidad lo usa; voltea el dibujo).</summary>
        public bool FaceLeft { get; protected set; }

        protected abstract float DetectionRange { get; }
        protected abstract float AttackInterval { get; }

        internal void Init(TreatableObstacle owner)
        {
            Owner = owner;
            Health = owner.GetComponent<EnemyHealth>();
            Owner.V2.Released += HandleReleased;
            nextAttackTime = Time.time + 1f;      // un respiro antes del primer ataque
        }

        protected virtual void OnDestroy()
        {
            if (Owner != null && Owner.V2 != null) Owner.V2.Released -= HandleReleased;
        }

        private void HandleReleased()
        {
            if (!cancelled && Health != null && Health.IsAlive) OnReleased();
        }

        /// <summary>La barrera murió o se desactivó: no se inicia nada nuevo y se limpia lo que haya en pantalla.</summary>
        public virtual void Cancel() => cancelled = true;

        protected virtual void Update()
        {
            if (cancelled || Visual == null || Health == null || !Health.IsAlive) return;
            if (Visual.Phase != BarrierPhase.Idle) return;
            if (Time.time < nextAttackTime) return;

            PlayerController player = PlayerController.Current;
            if (player == null || !player.Health.IsAlive) return;
            if (Mathf.Abs(player.Position.x - transform.position.x) > DetectionRange) return;   // lejos: reposo

            if (BeginAttack(player)) nextAttackTime = Time.time + AttackInterval;
        }

        protected abstract bool BeginAttack(PlayerController player);
        protected abstract void OnReleased();
    }
}
