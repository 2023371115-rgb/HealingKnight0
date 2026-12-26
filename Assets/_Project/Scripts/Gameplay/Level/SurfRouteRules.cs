using System;
using System.Collections.Generic;

namespace HealingKnight.Gameplay.Level
{
    /// <summary>
    /// Algo que estorba en la carrera de la Médula, visto como regla: de qué X a qué X tapa, en qué fibras y cuándo.
    ///  - Fijo: bloqueo o fibra muerta (activeAt = desde cuándo cuenta).
    ///  - Se salta (needsJump): lesión.
    ///  - Por ritmo (period &gt; 0): descarga que se prende y se apaga.
    ///  - Que se mueve (speed distinto de 0): la onda o los disparos del Poliovirus.
    /// </summary>
    public struct SurfHazard
    {
        public float from, to;
        public int laneLow, laneHigh;
        public bool needsJump;
        public float period, onTime, phase;
        public float activeAt;
        /// <summary>Velocidad en X y el momento en que estaba en from..to.</summary>
        public float speed, timeRef;

        public bool Covers(int lane) => lane >= laneLow && lane <= laneHigh;

        public bool Solid(float x, float time)
        {
            if (time < activeAt) return false;
            float moved = speed != 0f ? speed * (time - timeRef) : 0f;
            if (x < from + moved || x > to + moved) return false;
            if (period <= 0f) return true;
            float c = (time + phase) % period;
            if (c < 0f) c += period;
            return c < onTime;
        }
    }

    /// <summary>
    /// ¿SIEMPRE HAY POR DÓNDE PASAR? Reglas puras (sin Unity) de la carrera de la Médula. Recorre el tiempo hacia
    /// adelante y va guardando en qué fibras podrías ir sin que nada te pegue, con tiempos humanos: cambiar de fibra
    /// tarda y entre un cambio y otro hay que reaccionar. Lo usan SurfTrack (al armar la carrera) y el Poliovirus
    /// (antes de cada ataque), así ninguna descarga, fibra muerta ni onda te deja sin salida.
    /// </summary>
    public static class SurfRouteRules
    {
        public const float Step = 0.05f;
        /// <summary>El brinquito a la otra fibra (0.2 s) más lo que tarda una persona en decidir el siguiente.</summary>
        public const float SwitchSeconds = 0.4f;
        /// <summary>A media vuelta del brinquito ya cuentas en la fibra nueva.</summary>
        private const float SwitchMiddle = 0.1f;
        private static bool[] open = new bool[0];   // se reutiliza: esto se pregunta muchas veces seguidas

        private static bool Blocked(IList<SurfHazard> hazards, int lane, float x, float time, bool canJump)
        {
            for (int i = 0; i < hazards.Count; i++)
            {
                SurfHazard h = hazards[i];
                if (!h.Covers(lane) || h.needsJump && canJump) continue;
                if (h.Solid(x, time)) return true;
            }
            return false;
        }

        private static bool Clear(IList<SurfHazard> hazards, int lane, float x, float speed, float time, float fromT, float toT, bool canJump)
        {
            for (float t = fromT; t <= toT + 0.0001f; t += Step)
                if (Blocked(hazards, lane, x + speed * t, time + t, canJump)) return false;
            return true;
        }

        /// <summary>
        /// Fibras en las que se puede llegar vivo a 'seconds' segundos de aquí, saliendo de 'lane' en 'x' a 'speed'.
        /// 'react' = lo que tardas en empezar a moverte. Una marca por fibra (null si no hay fibras).
        /// </summary>
        public static bool[] Reachable(IList<SurfHazard> hazards, int lanes, int lane, float x, float speed, float time, float seconds,
            bool canSwitch = true, bool canJump = true, float react = 0f)
        {
            int steps = Math.Max(1, (int)Math.Round(seconds / Step));
            int hop = (int)Math.Round(SwitchSeconds / Step);
            if (lane < 0 || lane >= lanes) return new bool[lanes];
            int size = (steps + hop + 1) * lanes;
            if (open.Length < size) open = new bool[size];
            else Array.Clear(open, 0, size);
            open[lane] = true;   // open[momento * lanes + fibra]
            for (int k = 0; k < steps; k++)
            {
                float t = k * Step;
                for (int l = 0; l < lanes; l++)
                {
                    if (!open[k * lanes + l]) continue;
                    if (!Blocked(hazards, l, x + speed * (t + Step), time + t + Step, canJump)) open[(k + 1) * lanes + l] = true;
                    if (!canSwitch || t < react) continue;
                    for (int d = -1; d <= 1; d += 2)
                    {
                        int n = l + d, there = (k + hop) * lanes + n;
                        if (n < 0 || n >= lanes || open[there]) continue;
                        // Mientras cambias de fibra no puedes saltar: no se vale caer encima de una lesión.
                        if (Clear(hazards, l, x, speed, time, t, t + SwitchMiddle, canJump) &&
                            Clear(hazards, n, x, speed, time, t + SwitchMiddle, t + SwitchSeconds, false)) open[there] = true;
                    }
                }
            }
            var result = new bool[lanes];
            for (int l = 0; l < lanes; l++)
                for (int k = steps; k <= steps + hop && !result[l]; k++)
                    result[l] = open[k * lanes + l] && (k == steps || Clear(hazards, l, x, speed, time, seconds, k * Step, canJump));
            return result;
        }

        /// <summary>¿Hay al menos una ruta sin golpe?</summary>
        public static bool Exists(IList<SurfHazard> hazards, int lanes, int lane, float x, float speed, float time, float seconds,
            bool canSwitch = true, bool canJump = true, float react = 0f)
        {
            foreach (bool ok in Reachable(hazards, lanes, lane, x, speed, time, seconds, canSwitch, canJump, react))
                if (ok) return true;
            return false;
        }

        /// <summary>¿Cuántas fibras están tapadas a la vez en esa X y en ese momento? (una compuerta nunca debe taparlas todas)</summary>
        public static int LanesClosed(IList<SurfHazard> hazards, int lanes, float x, float time)
        {
            int n = 0;
            for (int l = 0; l < lanes; l++) if (Blocked(hazards, l, x, time, true)) n++;
            return n;
        }
    }
}
