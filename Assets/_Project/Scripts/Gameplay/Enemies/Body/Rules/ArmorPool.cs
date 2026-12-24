using System;

namespace HealingKnight.Gameplay.Enemies.Rules
{
    /// <summary>
    /// ARMADURA con su propia barra de resistencia (cubierta de fibrina, cápsula, membrana del quiste...).
    ///  - Absorb: el golpe le pega primero a la armadura; con armadura solo pasa 'Passthrough' del daño al cuerpo.
    ///    Las bombas le pegan 'BombMultiplier' veces más (las bombas rompen cubiertas).
    ///  - Rota, deja de proteger hasta reconstruirse a 'RestoreFraction'.
    ///  - Se regenera sola si NO la interrumpes (RegenDelay sin golpes; si estaba rota, RebuildDelay).
    /// Lógica pura (sin Unity).
    /// </summary>
    public sealed class ArmorPool
    {
        private float sinceHit;
        private bool broken;

        public float Max { get; }
        public float Value { get; private set; }
        public float RegenDelay { get; set; }
        public float RegenPerSecond { get; set; }
        public float RebuildDelay { get; set; }
        public float BombMultiplier { get; set; } = 4f;
        /// <summary>Parte del daño que pasa al cuerpo aunque haya armadura (0 = nada).</summary>
        public float Passthrough { get; set; }
        /// <summary>Al reconstruirse, vuelve a proteger cuando llega a esta fracción.</summary>
        public float RestoreFraction { get; set; } = 0.3f;
        /// <summary>× la regeneración cuando el enemigo se refugia a propósito.</summary>
        public float HastenMultiplier { get; set; } = 3f;

        public bool Broken => broken;
        public bool Regenerating { get; private set; }
        public float Normalized => Max > 0f ? Value / Max : 0f;

        public event Action Broke;
        public event Action Restored;

        public ArmorPool(float max, float regenDelay, float regenPerSecond, float rebuildDelay)
        {
            Max = Math.Max(1f, max);
            Value = Max;
            RegenDelay = Math.Max(0f, regenDelay);
            RegenPerSecond = Math.Max(0f, regenPerSecond);
            RebuildDelay = Math.Max(0f, rebuildDelay);
        }

        /// <summary>Recibe un golpe. Devuelve cuánto daño le llega al cuerpo.</summary>
        public float Absorb(float amount, bool bomb)
        {
            if (amount <= 0f) return 0f;
            sinceHit = 0f;
            if (broken) return amount;
            float mult = bomb ? Math.Max(1f, BombMultiplier) : 1f;
            float toArmor = amount * mult;
            if (toArmor < Value)
            {
                Value -= toArmor;
                return amount * Passthrough;
            }
            // Se rompe: lo que sobró del golpe sí llega al cuerpo.
            float leftover = (toArmor - Value) / mult;
            Value = 0f;
            broken = true;
            Broke?.Invoke();
            return leftover + amount * Passthrough;
        }

        /// <summary>La rompe de golpe (una bomba especial, el fin de una fase).</summary>
        public void Shatter()
        {
            if (broken) return;
            Value = 0f;
            broken = true;
            sinceHit = 0f;
            Broke?.Invoke();
        }

        /// <summary>Interrumpe la regeneración (un golpe que no le hizo daño también cuenta).</summary>
        public void Interrupt() => sinceHit = 0f;

        /// <summary>Avanza el tiempo; 'hastened' = se está refugiando (se rehace más rápido).</summary>
        public void Tick(float dt, bool hastened = false)
        {
            if (dt <= 0f) return;
            sinceHit += dt;
            float wait = broken ? RebuildDelay : RegenDelay;
            if (hastened) wait *= 0.25f;
            if (sinceHit < wait || Value >= Max) { Regenerating = false; return; }
            Regenerating = true;
            // Solo regenera la parte del tiempo que ya pasó la espera (no depende del tamaño del cuadro).
            float active = Math.Min(dt, sinceHit - wait);
            Value = Math.Min(Max, Value + RegenPerSecond * (hastened ? HastenMultiplier : 1f) * active);
            if (broken && Value >= Max * RestoreFraction)
            {
                broken = false;
                Restored?.Invoke();
            }
        }

        /// <summary>Armadura completa (al reiniciar la pelea).</summary>
        public void Refill()
        {
            Value = Max;
            broken = false;
            sinceHit = 0f;
            Regenerating = false;
        }
    }
}
