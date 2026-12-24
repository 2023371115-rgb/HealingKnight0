using System;

namespace HealingKnight.Gameplay.Enemies.Rules
{
    /// <summary>
    /// ARRITMIAS del Coxsackie (C-03, miocarditis): alterna intervalos de RITMO ESTABLE (ahí se le puede pegar bien)
    /// con una alteración: latido prematuro, latido débil (las plataformas suben menos), taquicardia o fibrilación
    /// temporal. Avisa la que viene ('Upcoming', 'InTelegraph'). Al neutralizarlo vuelve el ritmo NORMAL.
    /// Lógica pura (sin Unity): el comportamiento traduce 'EffectOf' al latido del nivel (Heartbeat).
    /// </summary>
    public sealed class CardiacRhythmRules
    {
        public enum Mode { Normal, Stable, Premature, Weak, Tachycardia, Fibrillation }

        /// <summary>Cómo cambia el latido: BPM extra, irregularidad 0..1, fuerza 0..1 y si fuerza un latido antes.</summary>
        public struct Effect
        {
            public float ExtraBpm, Irregular, Strength;
            public bool EarlyBeat;
        }

        private static readonly Mode[] Arrhythmias = { Mode.Premature, Mode.Weak, Mode.Tachycardia, Mode.Fibrillation };
        private readonly Random rng;
        private Mode last = Mode.Normal;

        public Mode Current { get; private set; } = Mode.Normal;
        public Mode Upcoming { get; private set; } = Mode.Normal;
        public float TimeLeft { get; private set; }
        public float StableDuration { get; set; } = 3.5f;
        public float ArrhythmiaDuration { get; set; } = 4f;
        public float TelegraphTime { get; set; } = 1.2f;
        /// <summary>× la duración de las arritmias (dificultad).</summary>
        public float Severity { get; set; } = 1f;
        public bool Neutralized { get; private set; }
        public bool Running => Current != Mode.Normal && !Neutralized;
        public bool InTelegraph => Running && Current == Mode.Stable && TimeLeft <= TelegraphTime;
        /// <summary>¿Momento de pegarle? (ritmo estable o normal).</summary>
        public bool StableWindow => Current == Mode.Stable || Current == Mode.Normal;

        public event Action<Mode> Changed;

        public CardiacRhythmRules(int seed) { rng = new Random(seed); }

        public void Begin()
        {
            Neutralized = false;
            Upcoming = PickNext();
            Enter(Mode.Stable, StableDuration);
        }

        public void Tick(float dt)
        {
            if (!Running || dt <= 0f) return;
            TimeLeft -= dt;
            if (TimeLeft > 0f) return;
            if (Current == Mode.Stable)
            {
                Mode next = Upcoming;
                Upcoming = Mode.Stable;
                Enter(next, ArrhythmiaDuration * Math.Max(0.3f, Severity));
            }
            else
            {
                Upcoming = PickNext();
                Enter(Mode.Stable, StableDuration);
            }
        }

        /// <summary>El enemigo quedó neutralizado: ritmo normal para siempre.</summary>
        public void Neutralize()
        {
            if (Neutralized) return;
            Neutralized = true;
            Upcoming = Mode.Normal;
            Enter(Mode.Normal, 0f);
        }

        public static Effect EffectOf(Mode m)
        {
            switch (m)
            {
                case Mode.Premature: return new Effect { ExtraBpm = 0f, Irregular = 0.2f, Strength = 1f, EarlyBeat = true };
                case Mode.Weak: return new Effect { ExtraBpm = 0f, Irregular = 0f, Strength = 0.35f };
                case Mode.Tachycardia: return new Effect { ExtraBpm = 55f, Irregular = 0.05f, Strength = 0.85f };
                case Mode.Fibrillation: return new Effect { ExtraBpm = 30f, Irregular = 0.95f, Strength = 0.25f };
                default: return new Effect { ExtraBpm = 0f, Irregular = 0f, Strength = 1f };
            }
        }

        private Mode PickNext()
        {
            Mode m;
            int guard = 0;
            do { m = Arrhythmias[rng.Next(Arrhythmias.Length)]; } while (m == last && ++guard < 8);
            last = m;
            return m;
        }

        private void Enter(Mode m, float seconds)
        {
            Current = m;
            TimeLeft = seconds;
            Changed?.Invoke(m);
        }
    }
}
