using System.Collections.Generic;
using HealingKnight.Core.Combat;
using HealingKnight.Core.Damage;
using HealingKnight.Gameplay.Audio;
using HealingKnight.Gameplay.Combat;
using HealingKnight.Gameplay.Effects;
using HealingKnight.Gameplay.Enemies;
using HealingKnight.Gameplay.Level;
using HealingKnight.Gameplay.Player;
using UnityEngine;

namespace HealingKnight.Gameplay.Flight
{
    /// <summary>
    /// MISIL de la nave (en vuelo reemplaza a la bomba, {bomba}): sale hacia adelante, acelera y BUSCA al enemigo más
    /// cercano que tenga enfrente, echando fuego y humo. Al tocarlo (o a una pared, o al acabarse el combustible)
    /// revienta y suelta el medicamento que traes, igual que la bomba (BombPayload: cada medicamento revienta distinto)
    /// y además borra las balas enemigas que alcanza.
    /// Su dibujo es Art/Armas/Resources/Armas/Misil_&lt;medicamento&gt;.png (WeaponArt); sin dibujo, un cohetito en código.
    /// El de anticoagulante (LARGO ALCANCE) es más rápido y dura más; el de antiparasitario (PERFORA) atraviesa a los
    /// primeros dos enemigos.
    /// </summary>
    public class ShipMissile : MonoBehaviour
    {
        private const float StartSpeed = 7f, TopSpeed = 19f, Acceleration = 26f, TurnRate = 320f;
        private const float Fuel = 2.6f, HitRadius = 0.45f, SeekRange = 16f, ArtWidth = 1.05f;

        private float damage, blastRadius, age, speed, retarget, puff, fuel, seek, topSpeed, pierceDamage;
        private int pierceLeft;
        private bool done;
        private MedicationData medication;
        private LayerMask groundMask;
        private Vector2 heading;
        private Transform target;
        private Transform flame;
        private GameObject body;
        private Color color;
        private readonly List<Hurtbox> pierced = new List<Hurtbox>(4);
        private readonly List<Hurtbox> query = new List<Hurtbox>(8);

        /// <summary>Dispara un misil desde la nariz de la nave del jugador.</summary>
        public static ShipMissile Launch(PlayerController player, float damage, float radius, MedicationData med, LayerMask ground)
        {
            Vector2 forward = Vector2.right;   // la nave siempre dispara hacia +X (aunque la cámara esté girada)
            Vector2 origin = player.Position + new Vector2(0f, 0.55f * player.Size) + forward * 1.3f * player.Size;
            var go = new GameObject("MisilDeMedicamento");
            go.transform.position = origin;
            var m = go.AddComponent<ShipMissile>();
            m.damage = damage;
            m.blastRadius = radius;
            m.medication = med;
            m.groundMask = ground;
            m.heading = forward.normalized;
            m.color = med != null ? med.color : BombPayload.DefaultColor;

            BombStyle style = med != null ? med.bombStyle : BombStyle.Normal;
            bool far = style == BombStyle.Corriente;                       // LARGO ALCANCE
            m.topSpeed = TopSpeed * (far ? 1.25f : style == BombStyle.Racimo ? 1.1f : 1f);
            m.fuel = Fuel * (far ? 1.35f : 1f);
            m.seek = SeekRange * (far ? 1.3f : 1f);
            m.pierceLeft = style == BombStyle.Perfora ? BombPayload.ProfileOf(style).extras : 0;
            m.pierceDamage = damage * BombPayload.ProfileOf(BombStyle.Perfora).extraDamage;

            m.speed = StartSpeed + (player.Flight != null ? Mathf.Max(0f, Vector2.Dot(player.Flight.Velocity, forward)) : 0f);
            m.Build(med);
            Sfx.EffectAt("Nave_Despegue", origin, 0.45f);
            ParticleFX.Smoke(origin - forward * 0.4f, new Color(0.85f, 0.85f, 0.9f, 0.7f), 4);
            return m;
        }

        private void Build(MedicationData med)
        {
            body = new GameObject("Cuerpo");
            body.transform.SetParent(transform, false);
            Transform b = body.transform;
            Sprite art = WeaponArt.Missile(med, out Color tint);
            if (art != null)
            {
                SpriteRenderer r = CodeSprites.Art(b, art, ArtWidth, 41, Vector2.zero, "Dibujo");
                r.color = tint;
            }
            else
            {
                Color outline = new Color(0.12f, 0.05f, 0.12f);
                // Cohetito con forma de cápsula: punta blanca, cuerpo del color del medicamento, aletas.
                CodeSprites.Add(b, CodeSprites.Square, outline, 40, new Vector2(-0.05f, 0f), new Vector2(0.72f, 0.36f), "Contorno");
                CodeSprites.Add(b, CodeSprites.Circle, outline, 40, new Vector2(0.31f, 0f), new Vector2(0.4f, 0.36f), "ContornoPunta");
                CodeSprites.Add(b, CodeSprites.Square, color, 41, new Vector2(-0.08f, 0f), new Vector2(0.6f, 0.24f), "Cuerpo");
                CodeSprites.Add(b, CodeSprites.Circle, Color.white, 41, new Vector2(0.3f, 0f), new Vector2(0.3f, 0.24f), "Punta");
                CodeSprites.Add(b, CodeSprites.Square, outline, 39, new Vector2(-0.33f, 0.17f), new Vector2(0.2f, 0.16f), "AletaArriba");
                CodeSprites.Add(b, CodeSprites.Square, outline, 39, new Vector2(-0.33f, -0.17f), new Vector2(0.2f, 0.16f), "AletaAbajo");
                CodeSprites.Add(b, CodeSprites.Circle, new Color(1f, 1f, 1f, 0.5f), 42, new Vector2(0f, 0.06f), new Vector2(0.4f, 0.06f), "Brillo");
            }
            // Fuego de la tobera: llama del color del medicamento con centro blanco.
            flame = new GameObject("Fuego").transform;
            flame.SetParent(b, false);
            flame.localPosition = new Vector3(art != null ? -ArtWidth * 0.4f : -0.42f, 0f, 0f);
            Color hot = Color.Lerp(new Color(1f, 0.72f, 0.3f), color, 0.35f);
            CodeSprites.Add(flame, CodeSprites.Glow, new Color(hot.r, hot.g, hot.b, 0.95f), 38, new Vector2(-0.22f, 0f), new Vector2(0.8f, 0.42f), "Llama");
            CodeSprites.Add(flame, CodeSprites.Glow, new Color(1f, 1f, 0.85f, 1f), 38, new Vector2(-0.08f, 0f), new Vector2(0.32f, 0.2f), "Centro");
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || done) return;

            age += dt;
            speed = Mathf.Min(topSpeed, speed + Acceleration * dt);
            retarget -= dt;
            if (retarget <= 0f || target == null || !target.gameObject.activeInHierarchy) { retarget = 0.15f; target = FindTarget(); }

            // Gira hacia el objetivo (después de un instante, para que primero salga derecho).
            if (target != null && age > 0.1f)
            {
                Vector2 to = (Vector2)TargetPoint(target) - (Vector2)transform.position;
                if (to.sqrMagnitude > 0.001f)
                {
                    float angle = Vector2.SignedAngle(heading, to);
                    float step = Mathf.Clamp(angle, -TurnRate * dt, TurnRate * dt);
                    heading = Quaternion.Euler(0f, 0f, step) * heading;
                }
            }
            Vector2 next = (Vector2)transform.position + heading * speed * dt;
            transform.position = next;
            body.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(heading.y, heading.x) * Mathf.Rad2Deg);
            if (flame != null) flame.localScale = new Vector3(1f + Mathf.Sin(Time.time * 45f) * 0.2f, 1f + Mathf.Sin(Time.time * 31f) * 0.12f, 1f);

            // Estela: humo gris y chispitas del color del medicamento detrás de la tobera.
            puff -= dt;
            if (puff <= 0f)
            {
                puff = 0.03f;
                Vector2 tail = next - heading * (ArtWidth * 0.55f);
                ParticleFX.Smoke(tail, new Color(0.8f, 0.78f, 0.85f, 0.55f));
                ParticleFX.Trail(tail, Color.Lerp(color, Color.white, 0.3f));
            }

            Hurtbox touched = FirstNew(next);
            if (touched != null && pierceLeft > 0)
            {
                // PERFORA: le pega y sigue de largo.
                pierceLeft--;
                pierced.Add(touched);
                BombPayload.Hit(touched, next, pierceDamage, 3f, medication);
                ParticleFX.Burst(touched.Center, color, 1.1f);
                Sfx.EffectAt("Impacto_Antiparasitario", next, 0.7f);
                touched = null;
            }
            if (touched != null
                || (age > 0.08f && Physics2D.OverlapCircle(next, 0.15f, groundMask) != null)
                || age > fuel || OutOfView(next))
                Explode();
        }

        private static bool OutOfView(Vector2 p)
        {
            FlightRoute route = FlightRoute.Current;
            if (route == null) return false;
            Rect v = route.View;
            return p.x < v.xMin - 3f || p.x > v.xMax + 3f || p.y < v.yMin - 3f || p.y > v.yMax + 3f;
        }

        /// <summary>El primer enemigo que toca y que no haya atravesado ya.</summary>
        private Hurtbox FirstNew(Vector2 at)
        {
            if (pierced.Count == 0) return Hurtbox.FirstInCircle(Team.Enemy, at, HitRadius);
            Hurtbox.QueryCircle(Team.Enemy, at, HitRadius, query);
            for (int i = 0; i < query.Count; i++)
                if (query[i] != null && !pierced.Contains(query[i])) return query[i];
            return null;
        }

        /// <summary>El enemigo vivo más cercano que esté ENFRENTE del misil (no se da la vuelta por uno de atrás).</summary>
        private Transform FindTarget()
        {
            Transform best = null;
            float bestScore = float.MaxValue;
            Vector2 p = transform.position;
            foreach (EnemyHealth e in EnemyHealth.Active)
            {
                if (e == null || !e.IsAlive) continue;
                if (pierced.Count > 0 && IsPierced(e)) continue;
                Vector2 to = (Vector2)TargetPoint(e.transform) - p;
                float d = to.magnitude;
                if (d > seek || d < 0.01f) continue;
                float facing = Vector2.Dot(to / d, heading);
                if (facing < 0.1f) continue;
                float score = d * (1.6f - facing);   // prefiere lo que tiene más de frente
                if (score < bestScore) { bestScore = score; best = e.transform; }
            }
            return best;
        }

        private bool IsPierced(EnemyHealth e)
        {
            for (int i = 0; i < pierced.Count; i++)
                if (pierced[i] != null && pierced[i].transform.IsChildOf(e.transform)) return true;
            return false;
        }

        private static Vector3 TargetPoint(Transform t)
        {
            Hurtbox h = t.GetComponent<Hurtbox>();
            return h != null ? (Vector3)h.Center : t.position;
        }

        private void Explode()
        {
            done = true;
            if (body != null) body.SetActive(false);
            BombPayload.Detonate(transform.position, damage, blastRadius, medication, groundMask, true);
            Destroy(gameObject, 0.05f);
        }
    }
}
