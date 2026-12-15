using System.Collections.Generic;
using HealingKnight.Core.Combat;
using HealingKnight.Core.Damage;
using HealingKnight.Gameplay.Audio;
using HealingKnight.Gameplay.Effects;
using UnityEngine;

namespace HealingKnight.Gameplay.Combat
{
    /// <summary>
    /// LO QUE HACE UNA BOMBA (o un misil de la nave) AL REVENTAR. Cada medicamento revienta distinto, como sus cápsulas
    /// (MedicationData.bombStyle, lo pone DataSetup):
    ///  - RACIMO (antibiótico, amplio espectro): estallido y 4 bombitas que caen alrededor.
    ///  - CADENA (antiviral, REBOTA): una bolita brinca a 3 enemigos de al lado y revienta en cada uno.
    ///  - PERFORA (antiparasitario): en el aire atraviesa a los primeros 2 enemigos (les pega) y luego revienta.
    ///  - ONDA (antihistamínico, ONDA ANCHA): estallido más grande que avienta lejos y borra las balas enemigas.
    ///  - EXPLOSIONES (antiinflamatorio, EXPLOTA): revienta, y luego 3 veces más alrededor.
    ///  - CHARCO (mucolítico): deja un gel 4 s que daña poquito a lo que se quede adentro.
    ///  - CALMA (anticonvulsivo, ATURDE): aturde 2.5 s a todo lo que alcanza (y deja el campo neuroprotector).
    ///  - CORRIENTE (anticoagulante, LARGO ALCANCE): dos corrientes corren 7 unidades por el piso, una a cada lado.
    /// Cada enemigo recibe el daño según su tabla de efectividad (también hay que elegir bien qué bomba usar).
    /// Ningún estilo pega más de ~1.4 veces lo de una bomba normal a un solo enemigo (lo revisan las pruebas): lo que
    /// cambia es CÓMO reparte el daño.
    /// </summary>
    public static class BombPayload
    {
        public static readonly Color DefaultColor = new Color(1f, 0.8f, 0.4f);

        /// <summary>Números de cada estilo (× los de la bomba normal).</summary>
        public struct Profile
        {
            public float radius, damage, knockback;   // el estallido principal
            public int extras;                          // bombitas, brincos, enemigos que atraviesa, estallidos, golpes del charco...
            public float extraDamage, extraRadius;      // cada extra
            public float seconds;                       // cuánto dura el charco, el aturdido o la corriente
        }

        public static Profile ProfileOf(BombStyle style)
        {
            switch (style)
            {
                case BombStyle.Racimo: return new Profile { radius = 0.85f, damage = 0.6f, knockback = 0.8f, extras = 4, extraDamage = 0.2f, extraRadius = 0.5f };
                case BombStyle.Cadena: return new Profile { radius = 0.9f, damage = 1f, knockback = 1f, extras = 3, extraDamage = 0.45f, extraRadius = 0.45f };
                case BombStyle.Perfora: return new Profile { radius = 0.9f, damage = 0.95f, knockback = 1f, extras = 2, extraDamage = 0.35f };
                case BombStyle.Onda: return new Profile { radius = 1.5f, damage = 0.85f, knockback = 2.6f };
                case BombStyle.Explosiones: return new Profile { radius = 0.85f, damage = 0.65f, knockback = 1f, extras = 3, extraDamage = 0.25f, extraRadius = 0.55f };
                case BombStyle.Charco: return new Profile { radius = 0.85f, damage = 0.6f, knockback = 0.6f, extras = 8, extraDamage = 0.1f, extraRadius = 1f, seconds = 4f };
                case BombStyle.Calma: return new Profile { radius = 1.15f, damage = 0.85f, knockback = 0.4f, seconds = 2.5f };
                case BombStyle.Corriente: return new Profile { radius = 0.8f, damage = 0.75f, knockback = 1f, extras = 2, extraDamage = 0.4f, extraRadius = 0.7f, seconds = 0.75f };
                default: return new Profile { radius = 1f, damage = 1f, knockback = 1f };
            }
        }

        /// <summary>Lo más que le puede llegar a UN enemigo grande (si le caen todos los extras), × la bomba normal.</summary>
        public static float MaxOnOneTarget(BombStyle style)
        {
            Profile p = ProfileOf(style);
            switch (style)
            {
                case BombStyle.Racimo:
                case BombStyle.Explosiones:
                case BombStyle.Charco:
                    return p.damage + p.extras * p.extraDamage;
                case BombStyle.Perfora:
                case BombStyle.Corriente:
                    return p.damage + p.extraDamage;     // lo atraviesa (o la corriente le pasa) una sola vez
                default:
                    return p.damage;                     // CADENA brinca a OTROS enemigos
            }
        }

        private static readonly List<Hurtbox> hits = new List<Hurtbox>(16);
        private static readonly List<Hurtbox> mainHits = new List<Hurtbox>(16);

        /// <summary>
        /// Revienta en 'at'. 'damage' y 'radius' son los de la bomba normal (PlayerConfig); el estilo del medicamento
        /// los cambia. 'missile' = la explosión también borra balas enemigas (como siempre hizo el misil).
        /// </summary>
        public static void Detonate(Vector2 at, float damage, float radius, MedicationData med, LayerMask ground, bool missile,
            float neuroRadius = 3.5f, float neuroSeconds = 8f)
        {
            BombStyle style = med != null ? med.bombStyle : BombStyle.Normal;
            Profile p = ProfileOf(style);
            Color color = med != null ? med.color : DefaultColor;
            float r = radius * p.radius;

            Sfx.EffectAt("Bomba_Explota", at);
            ScreenFeedback.Blast(missile ? 0.7f : 1f);
            Shake(missile ? 0.14f : 0.2f, 0.2f);
            BlastFx.Spawn(at, r, color, style == BombStyle.Onda ? 0.75f : 1f, style == BombStyle.Onda ? 2 : 1);
            ParticleFX.Explosion(at, color);
            ParticleFX.Smoke(at, new Color(0.55f, 0.5f, 0.6f, 0.55f), 5);

            Strike(at, damage * p.damage, r, 5f * p.knockback, med, mainHits, true);
            if (missile || style == BombStyle.Onda) ClearBullets(at, r * (style == BombStyle.Onda ? 1.2f : 1f));

            switch (style)
            {
                case BombStyle.Racimo:
                    Sfx.EffectAt("Gas_Revienta", at, 0.5f);
                    for (int i = 0; i < p.extras; i++)
                    {
                        float side = i % 2 == 0 ? 1f : -1f;
                        var v = new Vector2(side * Random.Range(1.6f, 4.8f), Random.Range(5f, 8.5f));
                        Bomblet.Throw(at + Vector2.up * 0.25f, v, Random.Range(0.55f, 0.85f), damage * p.extraDamage, radius * p.extraRadius, med, ground);
                    }
                    break;
                case BombStyle.Cadena:
                    ChainHop.Begin(at, mainHits, p.extras, damage * p.extraDamage, radius * p.extraRadius, med);
                    break;
                case BombStyle.Onda:
                    Sfx.EffectAt("Aire_Impulso", at, 0.8f);
                    ParticleFX.Burst(at, Color.Lerp(color, Color.white, 0.4f), 2.5f);
                    break;
                case BombStyle.Explosiones:
                    float spin = Random.Range(0f, 360f);
                    for (int i = 0; i < p.extras; i++)
                    {
                        float a = (spin + i * 360f / p.extras) * Mathf.Deg2Rad;
                        Vector2 spot = at + new Vector2(Mathf.Cos(a), Mathf.Sin(a) * 0.6f + 0.25f) * (r * 0.75f);
                        Bomblet.Delayed(spot, 0.16f + i * 0.14f, damage * p.extraDamage, radius * p.extraRadius, med);
                    }
                    break;
                case BombStyle.Charco:
                    GelPuddle.Create(at, radius * p.extraRadius, p.seconds, p.extras, damage * p.extraDamage, med, ground);
                    break;
                case BombStyle.Calma:
                    Sfx.EffectAt("Neurona_Descarga", at, 0.7f);
                    ParticleFX.Electric(at, 18);
                    foreach (Hurtbox h in mainHits)
                    {
                        if (h == null) continue;
                        Enemies.EnemyBrain brain = h.GetComponentInParent<Enemies.EnemyBrain>();
                        if (brain != null) brain.Stun(p.seconds);
                        ParticleFX.Electric(h.Center, 6);
                    }
                    break;
                case BombStyle.Corriente:
                    Sfx.EffectAt("Coagulo_Disuelve", at, 0.8f);
                    var currentHits = new HashSet<Hurtbox>();
                    for (int i = 0; i < p.extras; i++)
                        BloodCurrent.Create(at, i % 2 == 0 ? 1f : -1f, 7f, p.seconds, damage * p.extraDamage, radius * p.extraRadius, med, ground, currentHits);
                    break;
            }

            // Anticonvulsivo: además deja el campo neuroprotector (las neuronas sanas no reciben daño adentro).
            if (med != null && med.calmsNeurons)
                Level.NeuroprotectionField.Create(at, neuroRadius, neuroSeconds, CodeSprites.Circle, color);
        }

        /// <summary>Estallido chico (bombitas, brincos, estallidos de más): su propia nubecita, poco temblor.</summary>
        public static void Small(Vector2 at, float damage, float radius, MedicationData med, string sound = "Bomba_Explota", HashSet<Hurtbox> alreadyHit = null)
        {
            Color color = med != null ? med.color : DefaultColor;
            Sfx.EffectAt(sound, at, 0.45f);
            ScreenFeedback.Blast(0.3f);
            Shake(0.08f, 0.12f);
            BlastFx.Spawn(at, radius, color, 0.9f, 1);
            ParticleFX.Burst(at, color, 0.9f);
            Strike(at, damage, radius, 3f, med, hits, false, alreadyHit);
        }

        /// <summary>Le pega a un solo enemigo (lo que atraviesa la bomba que PERFORA, la corriente, el charco).</summary>
        public static HitResult Hit(Hurtbox h, Vector2 from, float damage, float knockback, MedicationData med)
        {
            if (h == null || h.Damageable == null) return default(HitResult);
            DamageInfo info = DamageInfo.Create(damage, DamageKind.Projectile, Team.Player, from);
            info.knockback = knockback;
            info.medication = med;
            info.fromBomb = true;
            return h.Damageable.ApplyDamage(info);
        }

        private static void Strike(Vector2 at, float damage, float radius, float knockback, MedicationData med, List<Hurtbox> into, bool tellBosses, HashSet<Hurtbox> alreadyHit = null)
        {
            Hurtbox.QueryCircle(Team.Enemy, at, radius, into);
            for (int i = 0; i < into.Count; i++)
            {
                Hurtbox h = into[i];
                if (h == null || h.Damageable == null) continue;
                if (alreadyHit != null && !alreadyHit.Add(h)) continue;
                Hit(h, at, damage, knockback, med);
                if (tellBosses) MedicineBomb.RaiseHit(h);
            }
        }

        /// <summary>La onda también se lleva las balas enemigas cercanas.</summary>
        private static void ClearBullets(Vector2 at, float radius)
        {
            for (int i = Projectile.Flying.Count - 1; i >= 0; i--)
            {
                Projectile p = Projectile.Flying[i];
                if (p != null && p.SourceTeam == Team.Enemy && ((Vector2)p.Position - at).sqrMagnitude < radius * radius)
                {
                    ParticleFX.Sparkle(p.Position, Color.white);
                    p.Consume();
                }
            }
        }

        private static void Shake(float strength, float duration)
        {
            Camera cam = Camera.main;
            if (cam != null && cam.TryGetComponent(out CameraSystem.GameCamera gc)) gc.Shake(strength, duration);
        }
    }
}
