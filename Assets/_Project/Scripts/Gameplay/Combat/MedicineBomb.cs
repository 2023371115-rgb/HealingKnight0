using HealingKnight.Gameplay.Audio;
using System;
using System.Collections.Generic;
using HealingKnight.Core.Combat;
using HealingKnight.Core.Damage;
using HealingKnight.Gameplay.Effects;
using UnityEngine;

namespace HealingKnight.Gameplay.Combat
{
    /// <summary>
    /// Bomba de medicamento (la "granada" de Metal Slug): sale en arco girando con la mecha encendida, rebota en el
    /// piso y revienta liberando el medicamento seleccionado en un área. Cada enemigo del área recibe daño según la
    /// tabla de efectividad, así que también hay que elegir bien qué medicamento lanzar.
    /// Cada medicamento tiene su dibujo (WeaponArt: Art/Armas/Resources/Armas/Bomba_&lt;medicamento&gt;.png) y revienta
    /// distinto (BombPayload): el antiviral rebota más, el antiparasitario atraviesa enemigos, el anticoagulante
    /// llega más lejos...
    /// </summary>
    public class MedicineBomb : MonoBehaviour
    {
        /// <summary>Cada cosa que alcanza una explosión (los jefes reaccionan cuando les cae una bomba).</summary>
        public static event Action<Hurtbox> HitTarget;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => HitTarget = null;

        internal static void RaiseHit(Hurtbox h) => HitTarget?.Invoke(h);

        private const float ArtWidth = 0.64f;                       // el dibujo (con su tapa y su mecha) mide esto de ancho
        private static readonly Vector2 FuseTip = new Vector2(0.145f, 0.25f);   // la punta de la mecha en ese dibujo

        [SerializeField] private SpriteRenderer spriteRenderer;
        [Tooltip("Ya no se usa (la explosión la dibuja BlastFx); se queda para no romper el prefab.")]
        [SerializeField] private SpriteRenderer blastRenderer;
        [SerializeField] private float gravity = 30f;
        [SerializeField] private float radius = 0.25f;
        [SerializeField] private float fuseTime = 1.6f;
        [SerializeField] private float blastDuration = 0.25f;
        [SerializeField] private float neuroprotectionRadius = 3.5f;
        [SerializeField] private float neuroprotectionSeconds = 8f;

        private Vector2 velocity;
        private float damage;
        private float blastRadius;
        private MedicationData medication;
        private LayerMask groundMask;
        private Action<MedicineBomb> onFinished;
        private int bounces, maxBounces, pierceLeft;
        private float pierceDamage;
        private float timer, trail, sparkTimer;
        private float blastTimer = -1f;
        private Color color;
        private Sprite prefabSprite;
        private Vector3 prefabScale;
        private bool prefabRead;
        private SpriteRenderer spark;
        private readonly List<Hurtbox> pierced = new List<Hurtbox>(4);
        private readonly List<Hurtbox> query = new List<Hurtbox>(8);

        public void Launch(Vector2 origin, Vector2 initialVelocity, float bombDamage, float bombBlastRadius,
            MedicationData med, LayerMask ground, Action<MedicineBomb> finished)
        {
            transform.position = origin;
            transform.rotation = Quaternion.identity;
            velocity = initialVelocity;
            damage = bombDamage;
            blastRadius = bombBlastRadius;
            medication = med;
            groundMask = ground;
            onFinished = finished;
            bounces = 0;
            timer = fuseTime;
            blastTimer = -1f;
            color = med != null ? med.color : BombPayload.DefaultColor;

            // Cómo vuela según el medicamento (lo que pasa al reventar lo decide BombPayload).
            BombStyle style = med != null ? med.bombStyle : BombStyle.Normal;
            BombPayload.Profile p = BombPayload.ProfileOf(style);
            maxBounces = style == BombStyle.Cadena ? 3 : 1;                  // REBOTA: brinca más antes de reventar
            pierceLeft = style == BombStyle.Perfora ? p.extras : 0;          // PERFORA: atraviesa a los primeros
            pierceDamage = damage * p.extraDamage;
            if (style == BombStyle.Corriente) velocity.x *= 1.25f;          // LARGO ALCANCE: llega más lejos
            pierced.Clear();

            ApplyArt(med);
            if (blastRenderer != null) blastRenderer.enabled = false;
        }

        /// <summary>Pone el dibujo del medicamento (o el del prefab pintado de su color si no hay dibujo).</summary>
        private void ApplyArt(MedicationData med)
        {
            if (spriteRenderer == null) return;
            if (!prefabRead)
            {
                prefabRead = true;
                prefabSprite = spriteRenderer.sprite;
                prefabScale = spriteRenderer.transform.localScale;
            }
            Sprite art = WeaponArt.Bomb(med, out Color tint);
            bool hasArt = art != null;
            spriteRenderer.enabled = true;
            spriteRenderer.sprite = hasArt ? art : prefabSprite;
            spriteRenderer.color = hasArt ? tint : color;
            spriteRenderer.transform.localScale = hasArt
                ? Vector3.one * (ArtWidth / Mathf.Max(0.01f, art.bounds.size.x))
                : prefabScale;
            // La "tapita" cuadrada del prefab viejo sobra con el dibujo.
            foreach (Transform child in spriteRenderer.transform) child.gameObject.SetActive(!hasArt);

            // La chispa de la mecha (se arma la primera vez).
            if (spark == null)
                spark = CodeSprites.Add(transform, CodeSprites.Glow, new Color(1f, 0.8f, 0.3f), spriteRenderer.sortingOrder + 2, FuseTip, Vector2.one * 0.3f, "Chispa");
            spark.transform.localPosition = hasArt ? (Vector3)FuseTip : new Vector3(0f, 0.3f, 0f);
            spark.enabled = true;
        }

        private void Update()
        {
            float dt = Time.deltaTime;

            if (blastTimer >= 0f)
            {
                blastTimer += dt;
                if (blastTimer >= blastDuration) Finish();
                return;
            }

            timer -= dt;
            velocity += Vector2.down * gravity * dt;
            Vector2 next = (Vector2)transform.position + velocity * dt;
            transform.position = next;
            transform.Rotate(0f, 0f, -540f * dt * Mathf.Sign(velocity.x == 0f ? 1f : velocity.x));
            FlightFx(dt, next);

            // Al tocar a un enemigo: revienta (o lo atraviesa, si perfora).
            Hurtbox touched = FirstNew(next);
            if (touched != null)
            {
                if (pierceLeft <= 0)
                {
                    Explode();
                    return;
                }
                pierceLeft--;
                pierced.Add(touched);
                BombPayload.Hit(touched, next, pierceDamage, 3f, medication);
                ParticleFX.Burst(touched.Center, color, 1.1f);
                Sfx.EffectAt("Impacto_Antiparasitario", next, 0.7f);
                velocity *= 0.85f;
            }

            // Rebota en el piso (una vez, o más si rebota) y revienta al siguiente contacto.
            if (velocity.y < 0f && Physics2D.OverlapCircle(next, radius, groundMask) != null)
            {
                if (bounces < maxBounces)
                {
                    bounces++;
                    float keep = maxBounces > 1 ? 0.62f : 0.45f;
                    velocity = new Vector2(velocity.x * (maxBounces > 1 ? 0.8f : 0.5f), -velocity.y * keep);
                    ParticleFX.Play(ParticleFX.Kind.Hit, next + Vector2.down * radius, Color.Lerp(color, Color.white, 0.4f), 6);
                    if (maxBounces > 1) Sfx.EffectAt("Alveolo_Rebote", next, 0.45f);
                }
                else
                {
                    Explode();
                    return;
                }
            }

            if (timer <= 0f) Explode();
        }

        /// <summary>La estela del color del medicamento y la chispa de la mecha, que parpadea y suelta chispitas.</summary>
        private void FlightFx(float dt, Vector2 at)
        {
            trail -= dt;
            if (trail <= 0f)
            {
                trail = 0.035f;
                ParticleFX.Trail(at, Color.Lerp(color, Color.white, 0.25f));
            }
            if (spark == null) return;
            float flicker = 0.85f + Mathf.PerlinNoise(Time.time * 18f, 0.3f) * 0.6f;
            spark.transform.localScale = Vector3.one * (0.26f * flicker);
            spark.color = Color.Lerp(new Color(1f, 0.55f, 0.15f), new Color(1f, 0.95f, 0.55f), flicker - 0.85f);
            sparkTimer -= dt;
            if (sparkTimer <= 0f)
            {
                sparkTimer = 0.05f;
                ParticleFX.Trail(spark.transform.position, new Color(1f, 0.75f, 0.25f));
            }
        }

        /// <summary>El primer enemigo que toca y que no haya atravesado ya.</summary>
        private Hurtbox FirstNew(Vector2 at)
        {
            if (pierced.Count == 0) return Hurtbox.FirstInCircle(Team.Enemy, at, radius);
            Hurtbox.QueryCircle(Team.Enemy, at, radius, query);
            for (int i = 0; i < query.Count; i++)
                if (query[i] != null && !pierced.Contains(query[i])) return query[i];
            return null;
        }

        private void Explode()
        {
            blastTimer = 0f;
            if (spriteRenderer != null) spriteRenderer.enabled = false;
            if (spark != null) spark.enabled = false;
            BombPayload.Detonate(transform.position, damage, blastRadius, medication, groundMask, false,
                neuroprotectionRadius, neuroprotectionSeconds);
        }

        private void Finish()
        {
            if (onFinished != null) onFinished(this);
            else gameObject.SetActive(false);
        }
    }
}
