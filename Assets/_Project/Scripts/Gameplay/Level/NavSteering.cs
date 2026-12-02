using UnityEngine;
using UnityEngine.AI;

namespace HealingKnight.Gameplay.Level
{
    /// <summary>
    /// Camino de un volador por el NavMesh del aire (LevelNavMesh). Recalcula la ruta cada ~0.3 s (no cada cuadro:
    /// así 20 enemigos no pesan en el CPU) y devuelve a qué punto ir ahora. Si la línea recta está libre, o no hay
    /// NavMesh, devuelve el destino tal cual.
    /// </summary>
    public class NavSteering
    {
        private const float RepathTime = 0.3f;
        // Marca propia en el Profiler (vista Hierarchy): "HK.NavSteering.Repath".
        private static readonly Unity.Profiling.ProfilerMarker RepathMarker = new Unity.Profiling.ProfilerMarker("HK.NavSteering.Repath");
        // Se crea al primer uso: Unity no deja crear un NavMeshPath mientras se construye el enemigo
        // (inicializador de campo del EnemyBrain).
        private NavMeshPath path;
        private readonly Vector3[] corners = new Vector3[32];
        private int cornerCount;
        private int index;
        private float timer;   // 0 = calcula en el primer uso

        /// <summary>A dónde moverse para llegar a 'goal'. 'detour' = true si es una esquina intermedia (rodeando algo).</summary>
        public Vector2 Next(Vector2 from, Vector2 goal, out bool detour)
        {
            detour = false;
            if (!LevelNavMesh.Ready) return goal;

            if (path == null) path = new NavMeshPath();
            timer -= Time.deltaTime;
            if (timer <= 0f)
            {
                timer = RepathTime + Random.Range(0f, 0.1f);   // escalonado: no todos recalculan el mismo cuadro
                cornerCount = 0;
                index = 1;
                using (RepathMarker.Auto())
                if (NavMesh.SamplePosition(new Vector3(from.x, from.y, 0f), out NavMeshHit a, 2f, NavMesh.AllAreas)
                    && NavMesh.SamplePosition(new Vector3(goal.x, goal.y, 0f), out NavMeshHit b, 3f, NavMesh.AllAreas)
                    && NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, path)
                    && path.status != NavMeshPathStatus.PathInvalid)
                {
                    cornerCount = path.GetCornersNonAlloc(corners);
                }
            }

            if (cornerCount <= 2) return goal;   // camino recto: directo al destino
            while (index < cornerCount - 1 && ((Vector2)corners[index] - from).sqrMagnitude < 0.36f) index++;
            if (index >= cornerCount - 1) return goal;
            detour = true;
            return corners[index];
        }
    }
}
