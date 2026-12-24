using System;
using System.Collections.Generic;

namespace HealingKnight.Gameplay.Enemies.Rules
{
    /// <summary>
    /// Elige el SIGUIENTE ATAQUE de un enemigo: cada opción tiene peso, enfriamiento propio y una condición opcional.
    /// No repite el mismo ataque si hay otro disponible. El tiempo entre ataques se escala (crisis, fases, dificultad).
    /// Con semilla fija es reproducible (pruebas). Lógica pura (sin Unity).
    /// </summary>
    public sealed class AttackScheduler
    {
        private sealed class Option
        {
            public int Id;
            public float Weight, Cooldown, ReadyAt;
            public Func<bool> Available;
        }

        private readonly List<Option> options = new List<Option>();
        private readonly List<Option> candidates = new List<Option>();
        private readonly Random rng;
        private float time;

        public float BaseInterval { get; set; }
        public float NextAttackIn { get; private set; }
        public int LastId { get; private set; } = -1;
        public bool Ready => NextAttackIn <= 0f;

        public AttackScheduler(float baseInterval, int seed, float firstDelay = -1f)
        {
            BaseInterval = Math.Max(0.1f, baseInterval);
            rng = new Random(seed);
            NextAttackIn = firstDelay >= 0f ? firstDelay : BaseInterval;
        }

        public void Add(int id, float weight, float cooldown, Func<bool> available = null)
        {
            options.Add(new Option { Id = id, Weight = Math.Max(0.01f, weight), Cooldown = Math.Max(0f, cooldown), Available = available });
        }

        public void Tick(float dt)
        {
            if (dt <= 0f) return;
            time += dt;
            NextAttackIn -= dt;
        }

        /// <summary>Elige un ataque (o -1 si ninguno está listo). 'intervalMultiplier' escala la espera al siguiente.</summary>
        public int Pick(float intervalMultiplier = 1f)
        {
            candidates.Clear();
            foreach (Option o in options)
                if (time >= o.ReadyAt && (o.Available == null || o.Available())) candidates.Add(o);
            if (candidates.Count == 0)
            {
                NextAttackIn = 0.25f;   // vuelve a intentar pronto
                return -1;
            }
            if (candidates.Count > 1) candidates.RemoveAll(o => o.Id == LastId);
            float total = 0f;
            foreach (Option o in candidates) total += o.Weight;
            double roll = rng.NextDouble() * total;
            Option chosen = candidates[candidates.Count - 1];
            foreach (Option o in candidates)
            {
                roll -= o.Weight;
                if (roll <= 0) { chosen = o; break; }
            }
            chosen.ReadyAt = time + chosen.Cooldown;
            LastId = chosen.Id;
            NextAttackIn = BaseInterval * Math.Max(0.15f, intervalMultiplier);
            return chosen.Id;
        }

        /// <summary>Retrasa el siguiente ataque (una ventana de castigo, una pausa por fase).</summary>
        public void Delay(float seconds) => NextAttackIn = Math.Max(NextAttackIn, seconds);

        public void ResetTimers(float firstDelay)
        {
            time = 0f;
            foreach (Option o in options) o.ReadyAt = 0f;
            LastId = -1;
            NextAttackIn = Math.Max(0f, firstDelay);
        }
    }
}
