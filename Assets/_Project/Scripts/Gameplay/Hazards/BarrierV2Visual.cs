using System;
using HealingKnight.Core.Combat;
using UnityEngine;

namespace HealingKnight.Gameplay.Hazards
{
    internal enum BarrierPhase { Idle, Anticipation, Release, Recovery, Hurt }

    /// <summary>Sprites de una barrera V2 y las proporciones de sus estados de tratamiento. null si falta alguna hoja.</summary>
    internal sealed class BarrierV2Clips
    {
        public const int StageCount = 6;
        public Sprite[] idle, attack, hurt, treatment;
        /// <summary>Altura relativa de cada estado de tratamiento (1 = intacta).</summary>
        public readonly float[] ratio = new float[StageCount];
        /// <summary>Con el cuerpo intacto el collider usa el frame más bajo/estrecho de todas las animaciones.</summary>
        public float slackHeight = 1f, slackWidth = 1f;

        public static BarrierV2Clips Load(ThreatType threat, float minHeightRatio)
        {
            string c = BarrierArtV2.Character(threat);
            var clips = new BarrierV2Clips
            {
                idle = BarrierArtV2.Get(c + "/Idle", 6),
                attack = BarrierArtV2.Get(c + "/Ataque", 6),
                hurt = BarrierArtV2.Get(c + "/Dano", 4),
                treatment = BarrierArtV2.Get(c + "/Tratamiento", StageCount)
            };
            if (clips.idle == null || clips.attack == null || clips.hurt == null || clips.treatment == null) return null;
            clips.Measure(minHeightRatio);
            return clips;
        }

        private void Measure(float minHeightRatio)
        {
            BarrierArtV2.Body(treatment[0], out Vector3 first);
            ratio[0] = 1f;
            for (int k = 1; k < StageCount; k++)
            {
                BarrierArtV2.Body(treatment[k], out Vector3 b);
                ratio[k] = Mathf.Min(ratio[k - 1], b.y / Mathf.Max(0.01f, first.y));
            }
            // El último estado puede encogerse más allá de su dibujo (escala uniforme) hasta la altura mínima.
            ratio[StageCount - 1] = Mathf.Min(ratio[StageCount - 1], Mathf.Max(0.05f, minHeightRatio));

            slackHeight = 1f;
            slackWidth = float.MaxValue;
            foreach (Sprite[] clip in new[] { idle, attack, hurt })
            {
                float refHeight = RefHeight(clip);
                foreach (Sprite s in clip)
                {
                    BarrierArtV2.Body(s, out Vector3 b);
                    slackHeight = Mathf.Min(slackHeight, b.y / refHeight);
                    slackWidth = Mathf.Min(slackWidth, b.x / refHeight);
                }
            }
        }

        /// <summary>Altura del cuerpo en el primer frame de la animación (la escala se fija con ese frame).</summary>
        public float RefHeight(Sprite[] clip)
        {
            BarrierArtV2.Body(clip[0], out Vector3 r);
            return Mathf.Max(0.01f, r.y);
        }
    }

    /// <summary>
    /// Único dueño del SpriteRenderer de una barrera V2. Decide qué sprite se ve (reposo, ataque, daño o estado de tratamiento)
    /// y lo dibuja con escala UNIFORME, de modo que el cuerpo mida justo la altura pedida.
    /// Prioridad: Daño interrumpe solo la anticipación si el golpe es fuerte; durante la expulsión no se interrumpe.
    /// Avanza con el dt que recibe (Time.deltaTime), así que respeta la pausa.
    /// </summary>
    internal sealed class BarrierV2Visual
    {
        private const float HurtFps = 12f;
        private const float HurtCooldown = 0.6f;

        private readonly SpriteRenderer art;
        private readonly Transform artTransform;
        private readonly BarrierV2Clips clips;
        private readonly float closedHeight, minHeight, idleFps, maxWidthFactor;
        private readonly float seed;
        private int stage;
        private float idleTime, phaseTime, phaseDuration, releaseHold = 0.14f, recoveryTime = 0.3f, lastHurt = -10f;
        private bool stopped;

        public BarrierPhase Phase { get; private set; }
        public int Stage => stage;
        public float ColliderWidth { get; private set; } = 1f;
        public float ColliderHeight { get; private set; } = 1f;
        public float LastScale { get; private set; } = 1f;
        /// <summary>Altura real del cuerpo dibujado (puede ser menor que la pedida si se limitó el ensanchamiento).</summary>
        public float VisibleHeight { get; private set; } = 1f;
        public Sprite CurrentSprite => art != null ? art.sprite : null;
        public BarrierV2Clips Clips => clips;

        /// <summary>Se dispara una vez por ataque, en el frame de expulsión (nunca si el ataque se cancela).</summary>
        public event Action Released;

        public BarrierV2Visual(SpriteRenderer art, BarrierV2Clips clips, float closedHeight, float minHeight, float idleFps, float maxWidthFactor)
        {
            this.art = art;
            artTransform = art.transform;
            this.clips = clips;
            this.closedHeight = Mathf.Max(1f, closedHeight);
            this.minHeight = Mathf.Max(0.2f, minHeight);
            this.idleFps = idleFps;
            this.maxWidthFactor = Mathf.Max(1f, maxWidthFactor);
            seed = UnityEngine.Random.value * 10f;
        }

        /// <summary>Altura de la barrera según su vida (interpola entre las proporciones de los seis estados).</summary>
        public float HeightForHealth(float health01)
        {
            float p = (1f - Mathf.Clamp01(health01)) * (BarrierV2Clips.StageCount - 1);
            int k = Mathf.Min(BarrierV2Clips.StageCount - 2, Mathf.FloorToInt(p));
            float r = Mathf.Lerp(clips.ratio[k], clips.ratio[k + 1], p - k);
            return Mathf.Max(minHeight, closedHeight * r);
        }

        /// <summary>Escala uniforme para que el cuerpo del sprite mida 'height'.</summary>
        public float ScaleFor(Sprite sprite, float height)
        {
            BarrierArtV2.Body(sprite, out Vector3 b);
            return height / Mathf.Max(0.01f, b.y);
        }

        public bool BeginAttack(float anticipation, float hold, float recovery)
        {
            if (stopped || Phase != BarrierPhase.Idle) return false;
            Phase = BarrierPhase.Anticipation;
            phaseTime = 0f;
            phaseDuration = Mathf.Max(0.05f, anticipation);
            releaseHold = Mathf.Max(0.05f, hold);
            recoveryTime = Mathf.Max(0.05f, recovery);
            return true;
        }

        /// <summary>Daño recibido. Un golpe fuerte cancela la anticipación (sin proyectil ni pulso); uno normal solo hace reaccionar.</summary>
        public void Hurt(bool heavy)
        {
            if (stopped || Phase == BarrierPhase.Release) return;
            if (Phase == BarrierPhase.Anticipation && !heavy) return;
            if (Time.time - lastHurt < HurtCooldown) return;
            lastHurt = Time.time;
            Phase = BarrierPhase.Hurt;
            phaseTime = 0f;
            phaseDuration = clips.hurt.Length / HurtFps;
        }

        /// <summary>Muerte: ya no cambia de estado ni dispara eventos.</summary>
        public void Stop()
        {
            stopped = true;
            Phase = BarrierPhase.Idle;
        }

        public void Tick(float dt)
        {
            if (stopped) return;
            if (Phase == BarrierPhase.Idle)
            {
                idleTime += dt;
                return;
            }

            phaseTime += dt;
            if (phaseTime < phaseDuration) return;

            switch (Phase)
            {
                case BarrierPhase.Anticipation:
                    Phase = BarrierPhase.Release;
                    phaseTime = 0f;
                    phaseDuration = releaseHold;
                    Released?.Invoke();
                    break;
                case BarrierPhase.Release:
                    Phase = BarrierPhase.Recovery;
                    phaseTime = 0f;
                    phaseDuration = recoveryTime;
                    break;
                default:    // Recovery o Hurt
                    Phase = BarrierPhase.Idle;
                    phaseTime = 0f;
                    break;
            }
        }

        /// <summary>
        /// Dibuja la barrera con el cuerpo midiendo 'height'. centerX es el centro del collider (en coordenadas locales del padre
        /// del dibujo) y parentScale la escala del padre (para que la escala final siga siendo uniforme).
        /// </summary>
        public void Render(float height, bool faceLeft, float centerX, float parentScale)
        {
            // Etapa de tratamiento que corresponde a esa altura (con histéresis para que no parpadee entre dos estados).
            float p = StageFromRatio(height / closedHeight);
            int want = Mathf.Clamp(Mathf.RoundToInt(p), 0, BarrierV2Clips.StageCount - 1);
            if (want != stage && Mathf.Abs(p - stage) > 0.58f) stage = want;

            bool intact = stage == 0;
            Sprite sprite;
            float refHeight;
            if (intact)
            {
                sprite = IntactSprite(out refHeight);
            }
            else
            {
                sprite = clips.treatment[stage];
                BarrierArtV2.Body(sprite, out Vector3 tb);
                refHeight = Mathf.Max(0.01f, tb.y);
            }

            BarrierArtV2.Body(sprite, out Vector3 body);
            float baseScale = height / refHeight;
            if (!intact)
            {
                // Los dibujos debilitados son más anchos que altos: se limita cuánto pueden ensancharse respecto al cuerpo intacto
                // (siempre con escala uniforme: si se limita el ancho, también baja la altura).
                float maxWidth = clips.slackWidth * closedHeight * maxWidthFactor;
                float width = body.x * baseScale;
                if (width > maxWidth) baseScale *= maxWidth / width;
            }
            float scale = baseScale * Puff();       // el "inflado" nunca es menor que 1: el dibujo no queda más bajo que el collider

            VisibleHeight = intact ? height : body.y * baseScale;
            ColliderHeight = intact ? height * clips.slackHeight : body.y * baseScale;
            ColliderWidth = Mathf.Max(0.3f, intact ? clips.slackWidth * height : body.x * baseScale);

            art.sprite = sprite;
            art.flipX = faceLeft;
            float inv = 1f / Mathf.Max(0.0001f, parentScale);
            LastScale = scale;
            artTransform.localScale = new Vector3(scale * inv, scale * inv, 1f);
            float cx = body.z * (faceLeft ? -1f : 1f);
            artTransform.localPosition = new Vector3(centerX - cx * scale * inv, 0f, 0f);
        }

        private float StageFromRatio(float q)
        {
            float[] r = clips.ratio;
            if (q >= r[0]) return 0f;
            for (int k = 0; k < BarrierV2Clips.StageCount - 1; k++)
            {
                if (q >= r[k + 1])
                {
                    float d = r[k] - r[k + 1];
                    return k + (d < 0.0001f ? 0f : (r[k] - q) / d);
                }
            }
            return BarrierV2Clips.StageCount - 1;
        }

        private Sprite IntactSprite(out float refHeight)
        {
            Sprite[] clip;
            int i;
            switch (Phase)
            {
                case BarrierPhase.Anticipation:
                    clip = clips.attack;
                    i = Mathf.Min(2, Mathf.FloorToInt(phaseTime / Mathf.Max(0.01f, phaseDuration) * 3f));
                    break;
                case BarrierPhase.Release:
                    clip = clips.attack;
                    i = 3;
                    break;
                case BarrierPhase.Recovery:
                    clip = clips.attack;
                    i = phaseTime < phaseDuration * 0.5f ? 4 : 5;
                    break;
                case BarrierPhase.Hurt:
                    clip = clips.hurt;
                    i = Mathf.Min(clip.Length - 1, Mathf.FloorToInt(phaseTime * HurtFps));
                    break;
                default:
                    clip = clips.idle;
                    i = Mathf.FloorToInt(idleTime * idleFps) % clip.Length;
                    break;
            }
            refHeight = clips.RefHeight(clip);
            return clip[i];
        }

        /// <summary>Respiración orgánica y, en los estados debilitados (sin dibujo propio de ataque), un inflado moderado y uniforme.</summary>
        private float Puff()
        {
            float k = 1f + 0.014f + 0.014f * Mathf.Sin(Time.time * 2.2f + seed);
            if (stage == 0) return k;
            float t = phaseDuration > 0f ? Mathf.Clamp01(phaseTime / phaseDuration) : 0f;
            switch (Phase)
            {
                case BarrierPhase.Anticipation: k *= 1f + 0.06f * Mathf.SmoothStep(0f, 1f, t); break;
                case BarrierPhase.Release: k *= 1f + 0.06f * (1f - t); break;
                case BarrierPhase.Hurt: k *= 1f + 0.04f * (1f - t); break;
            }
            return k;
        }
    }
}
