using System;
using UnityEngine;

namespace HealingKnight.Gameplay.Player
{
    /// <summary>
    /// PARÁLISIS MOTORA (lo que hace el Poliovirus): mata neuronas motoras de la médula, así que una acción deja de
    /// responder unos segundos (saltar, disparar, el dash o cambiar de fibra en el surf).
    /// La VACUNA da inmunidad un rato: no te paraliza y tus disparos le hacen más daño al virus (anticuerpos).
    /// La lee PlayerInputReader (salto, disparo y dash) y AxonSurf (cambiar de fibra).
    /// </summary>
    public static class MotorParalysis
    {
        public enum Ability { Jump, Shoot, Dash, Lanes }

        private static readonly float[] until = new float[4];
        private static float immuneUntil;

        /// <summary>Se avisa cuando una acción se paraliza (para el letrero y el brillo).</summary>
        public static event Action<Ability, float> Applied;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Clear();
            immuneUntil = 0f;
            Applied = null;
        }

        public static bool Immune => Time.time < immuneUntil;
        public static float ImmuneLeft => Mathf.Max(0f, immuneUntil - Time.time);

        public static bool Blocks(Ability ability) => Time.time < until[(int)ability];

        public static bool Any
        {
            get
            {
                for (int i = 0; i < until.Length; i++) if (Time.time < until[i]) return true;
                return false;
            }
        }

        /// <summary>Paraliza esa acción 'seconds' segundos. False si estás vacunado.</summary>
        public static bool Apply(Ability ability, float seconds)
        {
            if (Immune) return false;
            until[(int)ability] = Mathf.Max(until[(int)ability], Time.time + seconds);
            Applied?.Invoke(ability, seconds);
            return true;
        }

        /// <summary>Vacuna: inmune 'seconds' segundos y se te quita la parálisis que tuvieras.</summary>
        public static void Immunize(float seconds)
        {
            immuneUntil = Mathf.Max(immuneUntil, Time.time + seconds);
            Clear();
        }

        public static void Clear()
        {
            for (int i = 0; i < until.Length; i++) until[i] = 0f;
        }

        public static string Name(Ability ability)
        {
            switch (ability)
            {
                case Ability.Jump: return "SALTO";
                case Ability.Shoot: return "DISPARO";
                case Ability.Dash: return "DASH";
                default: return "CAMBIO DE FIBRA";
            }
        }
    }
}
