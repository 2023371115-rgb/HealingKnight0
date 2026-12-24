using System;

namespace HealingKnight.Gameplay.Enemies.Rules
{
    /// <summary>
    /// PSEUDOMEMBRANA de la difteria (R-03): crece desde sus FOCOS y va tapando la tráquea.
    ///  - Cada foco vivo la hace crecer y sostiene hasta 'CapPerFocus' de cobertura.
    ///  - Si rompes focos, el tope baja y la membrana RETROCEDE: el escenario recupera espacio.
    /// Cobertura 0..1 (el comportamiento la traduce a paredes que se cierran y techo que baja).
    /// Lógica pura (sin Unity).
    /// </summary>
    public sealed class MembraneGrowth
    {
        public float Coverage { get; private set; }
        public float GrowPerFocusPerSecond { get; set; } = 0.02f;
        public float RecedePerSecond { get; set; } = 0.12f;
        public float CapPerFocus { get; set; } = 0.22f;
        public float MaxCoverage { get; set; } = 1f;
        /// <summary>× el crecimiento (las fases más graves crecen más rápido).</summary>
        public float RateMultiplier { get; set; } = 1f;

        public float Cap(int aliveFoci) => Math.Min(MaxCoverage, Math.Max(0, aliveFoci) * CapPerFocus);

        public void Tick(float dt, int aliveFoci)
        {
            if (dt <= 0f) return;
            float cap = Cap(aliveFoci);
            if (Coverage > cap)
            {
                Coverage = Math.Max(cap, Coverage - RecedePerSecond * dt);
                return;
            }
            if (aliveFoci > 0)
                Coverage = Math.Min(cap, Coverage + GrowPerFocusPerSecond * aliveFoci * Math.Max(0f, RateMultiplier) * dt);
        }

        public void Reset() => Coverage = 0f;
    }
}
