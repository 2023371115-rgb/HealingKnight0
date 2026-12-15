using HealingKnight.Core.Damage;
using HealingKnight.Gameplay.Audio;
using HealingKnight.Gameplay.Combat;
using HealingKnight.Gameplay.Player;
using UnityEngine;

namespace HealingKnight.Gameplay.Hazards
{
    /// <summary>
    /// Barrera de inflamación: se contrae (anticipación con aviso), libera una onda de presión circular y se relaja.
    /// La onda solo daña cuando su frente alcanza el área de Knight (comparando con el tamaño del dibujo de ese frame)
    /// y como máximo una vez por pulso. El daño y el empuje pasan por PlayerHealth (invulnerabilidad y escudo incluidos).
    /// </summary>
    public sealed class InflammationBarrierAttack : BarrierAttackBase
    {
        private SpriteClipPlayer warning, ring;
        private Sprite[] warningClip, ringClip;
        private float ringScale = 1f, warningScale = 1f;
        private bool pulsing, hitDone;
        private Vector2 center;

        protected override float DetectionRange => Owner.PulseDetectionRange;
        protected override float AttackInterval => Owner.PulseAttackInterval;

        internal void Bind(TreatableObstacle owner)
        {
            warningClip = BarrierArtV2.Get("Inflamacion/Advertencia", 4);
            ringClip = BarrierArtV2.Get("Inflamacion/Pulso", 6);
            Init(owner);
        }

        protected override bool BeginAttack(PlayerController player)
        {
            if (warningClip == null || ringClip == null) return false;
            if (!Visual.BeginAttack(Owner.PulseAnticipation, 0.18f, 0.35f)) return false;
            ShowWarning();
            Sfx.EffectAt("Latido_Lub", transform.position, 0.4f);   // latido
            Sfx.EffectAt("Tos_Inhala", transform.position, 0.3f);   // acumulación de presión
            return true;
        }

        protected override void OnReleased()
        {
            HideWarning();
            StartPulse();
        }

        public override void Cancel()
        {
            base.Cancel();
            HideWarning();
            EndPulse();
        }

        protected override void Update()
        {
            base.Update();
            // Si un golpe fuerte canceló la anticipación, el aviso desaparece con ella.
            if (warning != null && warning.gameObject.activeSelf && Visual != null && Visual.Phase != BarrierPhase.Anticipation)
                HideWarning();
            if (pulsing) StepPulse();
        }

        private Vector2 PulseCenter() => (Vector2)transform.position + Vector2.up * Owner.PulseCenterHeight;

        private void ShowWarning()
        {
            if (warning == null) warning = SpriteClipPlayer.Create(transform, "Advertencia", 8);
            Vector2 c = PulseCenter();
            warning.transform.position = c;
            float half = Mathf.Max(0.5f, warningClip[0].bounds.extents.x);
            warningScale = (Owner.PulseRadius + 0.4f) / half;
            warning.transform.localScale = Vector3.one * warningScale;
            warning.gameObject.SetActive(true);
            warning.Play(warningClip, 8f, true);
        }

        private void HideWarning()
        {
            if (warning != null) warning.gameObject.SetActive(false);
        }

        private void StartPulse()
        {
            if (ringClip == null) return;
            if (ring == null) ring = SpriteClipPlayer.Create(transform, "Pulso", 9);

            // El radio de daño (Owner.PulseRadius) es el del frame más grande del dibujo.
            float maxHalf = 0.5f;
            for (int i = 0; i < ringClip.Length - 1; i++)
            {
                BarrierArtV2.Body(ringClip[i], out Vector3 b);
                maxHalf = Mathf.Max(maxHalf, b.x * 0.5f);
            }
            ringScale = Owner.PulseRadius / maxHalf;

            center = PulseCenter();
            ring.transform.position = center;
            ring.transform.localScale = Vector3.one * ringScale;
            ring.gameObject.SetActive(true);
            ring.Play(ringClip, ringClip.Length / Mathf.Max(0.1f, Owner.PulseExpandTime), false, EndPulse);
            pulsing = true;
            hitDone = false;
            Sfx.EffectAt("Aire_Impulso", center, 0.6f);
        }

        private void StepPulse()
        {
            if (hitDone || ring == null) return;
            int frame = ring.CurrentFrame;
            if (frame >= ringClip.Length - 1) return;      // el último frame ya es solo un destello que se desvanece

            BarrierArtV2.Body(ringClip[frame], out Vector3 b);
            float radius = b.x * ringScale * 0.5f;

            PlayerController player = PlayerController.Current;
            if (player == null || !player.TryGetComponent(out Hurtbox box) || !box.IsAlive) return;
            if (!box.OverlapsCircle(center, radius)) return;

            hitDone = true;       // cada pulso daña una sola vez
            DamageInfo info = DamageInfo.Create(Owner.PulseDamage, DamageKind.Contact, Team.Enemy,
                new Vector2(center.x, transform.position.y));   // posición en el piso, como pide DamageInfo
            info.knockback = Owner.PulseKnockback;
            box.Damageable.ApplyDamage(info);
        }

        private void EndPulse()
        {
            pulsing = false;
            if (ring != null) ring.gameObject.SetActive(false);
        }
    }
}
