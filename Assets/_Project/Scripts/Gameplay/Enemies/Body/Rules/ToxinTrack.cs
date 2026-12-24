using System;
using System.Collections.Generic;

namespace HealingKnight.Gameplay.Enemies.Rules
{
    /// <summary>
    /// TOXINA TETÁNICA (N-02): pulsos que viajan por las FIBRAS nerviosas desde la herida hacia el sistema nervioso
    /// central (como la tetanospasmina, que sube por los nervios en sentido contrario al impulso). Cada pulso va por una
    /// fibra; al llegar al final (Arrived) causa el espasmo SOLO si Knight sigue en esa fibra: hay que cambiarse antes.
    /// Lógica pura (sin Unity).
    /// </summary>
    public sealed class ToxinTrack
    {
        public sealed class Pulse
        {
            public int Fiber { get; internal set; }
            /// <summary>0 = en la herida, 1 = llegó al SNC.</summary>
            public float Progress { get; internal set; }
            public float Speed { get; internal set; }
        }

        private readonly List<Pulse> pulses = new List<Pulse>();
        private readonly List<Pulse> arrived = new List<Pulse>();

        public int FiberCount { get; }
        /// <summary>Largo de las fibras (unidades del mundo).</summary>
        public float Length { get; }
        public int MaxPulses { get; set; } = 4;
        public IReadOnlyList<Pulse> Pulses => pulses;

        public event Action<Pulse> Arrived;

        public ToxinTrack(int fiberCount, float length)
        {
            FiberCount = Math.Max(1, fiberCount);
            Length = Math.Max(0.5f, length);
        }

        /// <summary>Suelta un pulso por la fibra (null si ya hay demasiados o la fibra no existe).</summary>
        public Pulse Launch(int fiber, float speed)
        {
            if (fiber < 0 || fiber >= FiberCount || pulses.Count >= MaxPulses || speed <= 0f) return null;
            var p = new Pulse { Fiber = fiber, Progress = 0f, Speed = speed };
            pulses.Add(p);
            return p;
        }

        public void Tick(float dt)
        {
            if (dt <= 0f || pulses.Count == 0) return;
            arrived.Clear();
            foreach (Pulse p in pulses)
            {
                p.Progress += p.Speed * dt / Length;
                if (p.Progress >= 1f) { p.Progress = 1f; arrived.Add(p); }
            }
            foreach (Pulse p in arrived)
            {
                pulses.Remove(p);
                Arrived?.Invoke(p);
            }
        }

        public float TimeToArrival(Pulse p) => p == null || p.Speed <= 0f ? float.PositiveInfinity : (1f - p.Progress) * Length / p.Speed;

        /// <summary>La antitoxina neutraliza la toxina que circula: borra los pulsos. Devuelve cuántos.</summary>
        public int NeutralizeAll()
        {
            int n = pulses.Count;
            pulses.Clear();
            return n;
        }

        /// <summary>¿En qué fibra está algo a la altura 'y'? (-1 si en ninguna). 'heights' = altura de cada fibra.</summary>
        public static int FiberAt(float y, float[] heights, float tolerance)
        {
            if (heights == null) return -1;
            int best = -1;
            float bestDist = tolerance;
            for (int i = 0; i < heights.Length; i++)
            {
                float d = Math.Abs(y - heights[i]);
                if (d <= bestDist) { bestDist = d; best = i; }
            }
            return best;
        }
    }
}
