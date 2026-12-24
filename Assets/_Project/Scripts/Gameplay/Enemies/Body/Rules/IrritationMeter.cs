using System;

namespace HealingKnight.Gameplay.Enemies.Rules
{
    /// <summary>
    /// IRRITACIÓN del mastocito (R-01): un medidor propio, independiente de su vida.
    ///  - Lo SUBEN el polen que lo toca y los golpes a lo loco (Add).
    ///  - Lo BAJAN quitarle el polen (Relieve) y el tiempo sin estímulos (Tick, después de 'CalmDelay').
    ///  - Al cruzar cada umbral hacia arriba suelta histamina (ThresholdCrossed), salvo si el antihistamínico lo tiene
    ///    BLOQUEADO: entonces la descarga no sale (SuppressedReleases) y además baja más rápido.
    ///  - Arriba de 'CrisisAt' está en CRISIS ALÉRGICA (ataca más seguido).
    ///  - En 0 queda CALMADO: así termina el encuentro (no se mata con daño).
    /// Lógica pura (sin Unity) para poder probarla fuera del motor.
    /// </summary>
    public sealed class IrritationMeter
    {
        private readonly float[] thresholds;
        private float sinceStimulus;

        public float Value { get; private set; }
        public float Max { get; }
        public float CrisisAt { get; }
        public float DecayPerSecond { get; set; }
        /// <summary>Segundos sin estímulo antes de que empiece a bajar solo.</summary>
        public float CalmDelay { get; set; }
        /// <summary>× la bajada mientras el antihistamínico lo bloquea.</summary>
        public float BlockDecayMultiplier { get; set; } = 2f;
        public float BlockTimeLeft { get; private set; }
        public bool Blocked => BlockTimeLeft > 0f;
        public bool InCrisis => Value >= CrisisAt;
        public bool Calmed { get; private set; }
        public float Normalized => Max > 0f ? Value / Max : 0f;
        /// <summary>Descargas que el antihistamínico impidió.</summary>
        public int SuppressedReleases { get; private set; }
        public int ThresholdCount => thresholds.Length;

        /// <summary>Índice del umbral cruzado (0 = el más bajo). Solo si no está bloqueado.</summary>
        public event Action<int> ThresholdCrossed;
        public event Action Calm;

        public IrritationMeter(float start, float max, float[] thresholdValues, float crisisAt, float decayPerSecond, float calmDelay)
        {
            Max = Math.Max(1f, max);
            thresholds = thresholdValues != null ? (float[])thresholdValues.Clone() : new float[0];
            Array.Sort(thresholds);
            CrisisAt = crisisAt;
            DecayPerSecond = Math.Max(0f, decayPerSecond);
            CalmDelay = Math.Max(0f, calmDelay);
            Value = Clamp(start, 0f, Max);
        }

        public float Threshold(int index) => thresholds[index];

        /// <summary>Estímulo (polen que lo toca, un golpe). Reinicia la espera para calmarse.</summary>
        public void Add(float amount)
        {
            if (Calmed || amount <= 0f) return;
            float before = Value;
            Value = Math.Min(Max, Value + amount);
            sinceStimulus = 0f;
            for (int i = 0; i < thresholds.Length; i++)
            {
                if (before >= thresholds[i] || Value < thresholds[i]) continue;
                if (Blocked) SuppressedReleases++;
                else ThresholdCrossed?.Invoke(i);
            }
        }

        /// <summary>Le quitaste un estímulo (aspiraste o reventaste polen): baja un poco al momento.</summary>
        public void Relieve(float amount)
        {
            if (Calmed || amount <= 0f) return;
            Value = Math.Max(0f, Value - amount);
            CheckCalm();
        }

        /// <summary>Antihistamínico: bloquea las descargas unos segundos (no se acumula, se extiende).</summary>
        public void Block(float seconds)
        {
            if (Calmed || seconds <= 0f) return;
            BlockTimeLeft = Math.Max(BlockTimeLeft, seconds);
        }

        /// <summary>Avanza el tiempo. 'stimulusNearby' = hay polen pegado a él (no deja que se calme).</summary>
        public void Tick(float dt, bool stimulusNearby)
        {
            if (Calmed || dt <= 0f) return;
            if (BlockTimeLeft > 0f) BlockTimeLeft = Math.Max(0f, BlockTimeLeft - dt);
            if (stimulusNearby) { sinceStimulus = 0f; return; }
            sinceStimulus += dt;
            if (sinceStimulus < CalmDelay) return;
            // Solo baja la parte del tiempo que ya pasó la espera (no depende del tamaño del cuadro).
            float active = Math.Min(dt, sinceStimulus - CalmDelay);
            float rate = DecayPerSecond * (Blocked ? BlockDecayMultiplier : 1f);
            Value = Math.Max(0f, Value - rate * active);
            CheckCalm();
        }

        /// <summary>× el tiempo entre ataques: en crisis ataca más seguido.</summary>
        public float AttackIntervalMultiplier(float crisisMultiplier) => InCrisis ? crisisMultiplier : 1f;

        /// <summary>Vuelve a empezar (el jugador murió y la pelea se reinicia).</summary>
        public void Reset(float start)
        {
            Value = Clamp(start, 0f, Max);
            Calmed = false;
            BlockTimeLeft = 0f;
            sinceStimulus = 0f;
            SuppressedReleases = 0;
        }

        private void CheckCalm()
        {
            if (Calmed || Value > 0f) return;
            Calmed = true;
            BlockTimeLeft = 0f;
            Calm?.Invoke();
        }

        private static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v;
    }
}
