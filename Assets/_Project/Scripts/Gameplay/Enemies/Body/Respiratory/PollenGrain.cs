using System;
using HealingKnight.Core.Combat;
using HealingKnight.Core.Damage;
using HealingKnight.Gameplay.Audio;
using HealingKnight.Gameplay.Combat;
using HealingKnight.Gameplay.Effects;
using HealingKnight.Gameplay.Level;
using HealingKnight.Gameplay.Player;
using UnityEngine;

namespace HealingKnight.Gameplay.Enemies
{
    /// <summary>
    /// GRANO DE POLEN del encuentro del mastocito: flota haciendo ondas hacia el mastocito. Si llega, lo irrita
    /// (Arrived). Knight lo quita reventándolo de un disparo o ASPIRÁNDOLO al tocarlo (no le hace daño a Knight).
    /// No cuenta como enemigo (no bloquea arenas ni da puntos).
    /// </summary>
    public class PollenGrain : MonoBehaviour, IDamageable
    {
        private Transform art;
        private Vector2 target;
        private float speed, age, wobble, arriveRadius;
        private bool done;

        public Team Team => Team.Enemy;
        public bool IsAlive => !done;

        /// <summary>Lo quitó Knight (true = aspirado, false = reventado).</summary>
        public event Action<PollenGrain, bool> Removed;
        /// <summary>Llegó al mastocito.</summary>
        public event Action<PollenGrain> Arrived;

        public static PollenGrain Spawn(Vector2 at, Vector2 target, float speed, float arriveRadius)
        {
            var go = new GameObject("GranoDePolen");
            go.transform.position = at;
            PollenGrain p = go.AddComponent<PollenGrain>();
            p.target = target;
            p.speed = Mathf.Max(0.5f, speed);
            p.arriveRadius = Mathf.Max(0.3f, arriveRadius);
            p.wobble = UnityEngine.Random.value * 6f;
            p.BuildArt();
            Hurtbox box = go.AddComponent<Hurtbox>();
            box.SetBox(Vector2.zero, new Vector2(0.7f, 0.7f));
            return p;
        }

        public void SetTarget(Vector2 t) => target = t;

        private void BuildArt()
        {
            art = new GameObject("Dibujo").transform;
            art.SetParent(transform, false);
            Color yellow = new Color(1f, 0.86f, 0.25f);
            CodeSprites.Add(art, CodeSprites.Glow, new Color(1f, 0.9f, 0.4f, 0.4f), 22, Vector2.zero, Vector2.one * 1.1f, "Brillo");
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f;
                CodeSprites.Add(art, CodeSprites.Circle, new Color(0.8f, 0.6f, 0.1f), 23, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.24f, Vector2.one * 0.14f, "Espina" + i);
            }
            CodeSprites.Add(art, CodeSprites.Circle, new Color(0.55f, 0.4f, 0.05f), 24, Vector2.zero, Vector2.one * 0.44f, "Contorno");
            CodeSprites.Add(art, CodeSprites.Circle, yellow, 25, Vector2.zero, Vector2.one * 0.36f, "Grano");
        }

        private void Update()
        {
            if (done) return;
            float dt = Time.deltaTime;
            age += dt;
            Vector2 p = transform.position;
            Vector2 d = target - p;
            if (d.magnitude <= arriveRadius)
            {
                done = true;
                ParticleFX.Play(ParticleFX.Kind.Sparkle, p, new Color(1f, 0.85f, 0.3f), 6);
                Arrived?.Invoke(this);
                Destroy(gameObject);
                return;
            }
            Vector2 dir = d.normalized;
            Vector2 side = new Vector2(-dir.y, dir.x) * Mathf.Sin(age * 3f + wobble) * 1.2f;
            transform.position = p + (dir * speed + side) * dt;
            if (art != null) art.Rotate(0f, 0f, 90f * dt);

            // Aspirarlo: Knight lo toca y se lo lleva (no hace daño).
            PlayerController pc = PlayerController.Current;
            if (pc == null || !pc.Health.IsAlive) return;
            if (((Vector2)transform.position - pc.Motor.Center).sqrMagnitude > 0.8f) return;
            Remove(true);
        }

        private void Remove(bool aspirated)
        {
            if (done) return;
            done = true;
            ParticleFX.Play(ParticleFX.Kind.Burst, transform.position, new Color(1f, 0.9f, 0.4f), 6);
            Sfx.EffectAt(aspirated ? "Aire_Impulso" : "Gas_Revienta", transform.position, 0.35f);
            Removed?.Invoke(this, aspirated);
            Destroy(gameObject);
        }

        public HitResult ApplyDamage(DamageInfo info)
        {
            if (done || info.sourceTeam != Team.Player) return HitResult.Ignored;
            Remove(false);
            return new HitResult { outcome = HitOutcome.Killed, effectiveness = Effectiveness.Effective, damageDealt = info.amount };
        }
    }
}
