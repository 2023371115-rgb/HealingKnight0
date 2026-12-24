using System;

namespace HealingKnight.Gameplay.Enemies.Rules
{
    /// <summary>
    /// NEUROCISTICERCOSIS (N-01): fases del cisticerco y la INFLAMACIÓN que provoca.
    ///  - Fase 1 QUISTE: mientras la membrana resista. Fase 2 REACCIÓN INFLAMATORIA: al romperse. Fase 3 COMBINADA: con
    ///    poca vida (ataques del parásito + alteraciones neurológicas).
    ///  - Tres medicamentos, tres efectos distintos (como en la vida real, se usan juntos):
    ///      antiparasitario = daña al parásito, pero al morir la larva SUBE la inflamación;
    ///      antiinflamatorio = baja la inflamación y debilita las ondas un rato (no daña al parásito);
    ///      anticonvulsivo = bloquea las convulsiones y descargas un rato (no daña al parásito).
    /// Lógica pura (sin Unity).
    /// </summary>
    public sealed class CysticercusRules
    {
        public enum Phase { Cyst = 1, Inflammation = 2, Combined = 3 }

        public float CombinedAt { get; set; } = 0.4f;
        public float Inflammation { get; private set; }
        public float MaxInflammation { get; set; } = 100f;
        public float RisePerSecond { get; set; } = 2.5f;
        public float AntiparasiticRaise { get; set; } = 6f;
        public float AntiInflammatoryRelief { get; set; } = 22f;
        public float AntiInflammatoryDuration { get; set; } = 6f;
        public float AnticonvulsantDuration { get; set; } = 7f;
        public float SeizureBlockLeft { get; private set; }
        public float AntiInflammatoryLeft { get; private set; }

        public bool SeizuresAllowed => SeizureBlockLeft <= 0f;
        public float Inflammation01 => MaxInflammation > 0f ? Inflammation / MaxInflammation : 0f;

        public Phase Resolve(bool membraneIntact, float health01) =>
            membraneIntact ? Phase.Cyst : health01 <= CombinedAt ? Phase.Combined : Phase.Inflammation;

        public void OnAntiparasitic() => Inflammation = Math.Min(MaxInflammation, Inflammation + AntiparasiticRaise);

        public void OnAntiInflammatory()
        {
            Inflammation = Math.Max(0f, Inflammation - AntiInflammatoryRelief);
            AntiInflammatoryLeft = Math.Max(AntiInflammatoryLeft, AntiInflammatoryDuration);
        }

        public void OnAnticonvulsant() => SeizureBlockLeft = Math.Max(SeizureBlockLeft, AnticonvulsantDuration);

        /// <summary>Avanza el tiempo: en las fases 2 y 3 la inflamación sube sola (menos con antiinflamatorio).</summary>
        public void Tick(float dt, Phase phase)
        {
            if (dt <= 0f) return;
            if (SeizureBlockLeft > 0f) SeizureBlockLeft = Math.Max(0f, SeizureBlockLeft - dt);
            if (AntiInflammatoryLeft > 0f) AntiInflammatoryLeft = Math.Max(0f, AntiInflammatoryLeft - dt);
            if (phase == Phase.Cyst) return;
            float rate = AntiInflammatoryLeft > 0f ? -RisePerSecond : RisePerSecond * (phase == Phase.Combined ? 1.4f : 1f);
            Inflammation = Math.Max(0f, Math.Min(MaxInflammation, Inflammation + rate * dt));
        }

        /// <summary>Fuerza de las ondas inflamatorias (0.3 .. 1.4).</summary>
        public float WaveStrength => (AntiInflammatoryLeft > 0f ? 0.5f : 1f) * (0.6f + 0.8f * Inflammation01);

        /// <summary>× el tiempo entre ataques: con mucha inflamación ataca más seguido.</summary>
        public float AttackIntervalMultiplier => 1.2f - 0.55f * Inflammation01;

        public void Reset()
        {
            Inflammation = 0f;
            SeizureBlockLeft = 0f;
            AntiInflammatoryLeft = 0f;
        }
    }
}
