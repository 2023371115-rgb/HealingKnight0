using System;

namespace HealingKnight.Gameplay.Enemies.Rules
{
    /// <summary>
    /// TRATAMIENTO COMPLETO de la tuberculosis (R-07). La TB solo se puede terminar cuando el tratamiento del encuentro
    /// está completo: cada DOSIS es un golpe de antibiótico mientras está activa, con un mínimo de tiempo entre dosis
    /// (no se completa con una sola ráfaga). Las dosis NO se pierden por dejar de atacar unos segundos: aquí no existe
    /// "resistencia automática". Si abandonas el encuentro, la bacteria vuelve a la latencia y se reactivará luego
    /// (eso lo maneja AbandonWatch), pero las dosis ya dadas se quedan.
    /// Lógica pura (sin Unity).
    /// </summary>
    public sealed class TreatmentCourse
    {
        private float sinceDose = float.PositiveInfinity;

        public int DosesRequired { get; }
        public int Doses { get; private set; }
        public float DoseCooldown { get; }
        public bool Complete => Doses >= DosesRequired;
        public float Progress01 => DosesRequired > 0 ? Math.Min(1f, Doses / (float)DosesRequired) : 1f;

        public TreatmentCourse(int dosesRequired, float doseCooldown)
        {
            DosesRequired = Math.Max(1, dosesRequired);
            DoseCooldown = Math.Max(0f, doseCooldown);
        }

        /// <summary>Intenta contar una dosis. Devuelve true si contó.</summary>
        public bool TryDose()
        {
            if (Complete || sinceDose < DoseCooldown) return false;
            Doses++;
            sinceDose = 0f;
            return true;
        }

        public void Tick(float dt)
        {
            if (dt > 0f && !float.IsPositiveInfinity(sinceDose)) sinceDose += dt;
        }

        /// <summary>Piso de vida mientras falte tratamiento (0 cuando ya está completo).</summary>
        public float HealthFloor(float floorWhileIncomplete) => Complete ? 0f : floorWhileIncomplete;
    }

    /// <summary>
    /// ¿El jugador ABANDONÓ el encuentro? (estuvo lejos 'Seconds' seguidos). Se usa para que la TB regrese a la latencia
    /// y se reactive después; no tiene nada que ver con dejar de atacar.
    /// </summary>
    public sealed class AbandonWatch
    {
        private float away;

        public float Seconds { get; set; }
        public bool Abandoned { get; private set; }

        public AbandonWatch(float seconds) { Seconds = Math.Max(0.1f, seconds); }

        /// <summary>Devuelve true justo el cuadro en que se considera abandonado.</summary>
        public bool Tick(float dt, bool playerInside)
        {
            if (playerInside)
            {
                away = 0f;
                Abandoned = false;
                return false;
            }
            if (Abandoned) return false;
            away += Math.Max(0f, dt);
            if (away < Seconds) return false;
            Abandoned = true;
            return true;
        }
    }
}
