using System;
using System.Collections.Generic;

namespace HealingKnight.Gameplay.Enemies.Rules
{
    /// <summary>
    /// LEISHMANIA (C-01): elige el siguiente MACRÓFAGO huésped. Prefiere uno sano, vivo, distinto del actual y lejos de
    /// Knight (se esconde donde no la esperas); si no hay sanos, cualquiera vivo distinto del actual.
    /// La Leishmania NUNCA le quita vida a su huésped (eso lo garantiza el comportamiento: aquí solo se elige).
    /// Lógica pura (sin Unity).
    /// </summary>
    public static class HostHopRules
    {
        public struct Host
        {
            public float X;
            public bool Alive;
            public bool Infected;
        }

        /// <summary>Índice del huésped elegido, o -1 si no hay a dónde ir.</summary>
        public static int ChooseHost(IList<Host> hosts, int current, float playerX, float maxDistanceFromParasite, float parasiteX)
        {
            if (hosts == null) return -1;
            int best = -1;
            float bestScore = float.NegativeInfinity;
            for (int pass = 0; pass < 2 && best < 0; pass++)
            {
                for (int i = 0; i < hosts.Count; i++)
                {
                    Host h = hosts[i];
                    if (i == current || !h.Alive) continue;
                    if (pass == 0 && h.Infected) continue;
                    if (Math.Abs(h.X - parasiteX) > maxDistanceFromParasite) continue;
                    float score = Math.Abs(h.X - playerX);
                    if (score > bestScore) { bestScore = score; best = i; }
                }
            }
            return best;
        }
    }
}
