using HealingKnight.Gameplay.Audio;
using HealingKnight.Gameplay.Player;
using UnityEngine;

namespace HealingKnight.Gameplay.Hazards
{
    /// <summary>
    /// Barrera de mucosidad: infla las mejillas (anticipación), escupe una bola de moco en arco hacia Knight en el frame de
    /// expulsión y se recupera. La bola es del MucusCannon existente (daño, ralentización, charco, medicamentos, tos y estornudo).
    /// </summary>
    public sealed class MucusBarrierAttack : BarrierAttackBase
    {
        private MucusCannon cannon;

        protected override float DetectionRange => Owner.MucusDetectionRange;
        protected override float AttackInterval => Owner.MucusAttackInterval;

        internal void Bind(TreatableObstacle owner, MucusCannon spitCannon)
        {
            cannon = spitCannon;
            Init(owner);
        }

        protected override bool BeginAttack(PlayerController player)
        {
            bool left = player.Position.x < transform.position.x;
            if (!Visual.BeginAttack(Owner.MucusAnticipation, 0.12f, 0.3f)) return false;
            FaceLeft = left;
            Sfx.EffectAt("Acido_Burbujeo", MouthPosition(), 0.25f);   // burbujeo al inflar
            Sfx.EffectAt("Tos_Inhala", MouthPosition(), 0.3f);        // preparación del escupitajo
            return true;
        }

        protected override void OnReleased()
        {
            PlayerController player = PlayerController.Current;
            if (cannon == null || player == null || !player.Health.IsAlive) return;   // sin proyectiles fantasma
            Vector2 target = player.Position + Vector2.up * 0.8f + new Vector2(player.Motor.Velocity.x * 0.4f, 0f);
            cannon.LaunchAt(MouthPosition(), target);
        }

        /// <summary>La boca está cerca del centro del cuerpo, un poco hacia el lado al que escupe.</summary>
        private Vector2 MouthPosition()
        {
            float w = Mathf.Max(1f, Visual.ColliderWidth);
            float h = Mathf.Max(1f, Visual.ColliderHeight);
            return (Vector2)transform.position + new Vector2((FaceLeft ? -1f : 1f) * w * 0.2f, h * 0.68f);
        }
    }
}
