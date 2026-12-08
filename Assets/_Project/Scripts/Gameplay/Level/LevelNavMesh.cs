using System.Collections.Generic;
using HealingKnight.Gameplay.Enemies;
using HealingKnight.Gameplay.Movement;
using UnityEngine;
using UnityEngine.AI;
#if HK_NAVMESH
using Unity.AI.Navigation;
#endif

namespace HealingKnight.Gameplay.Level
{
    /// <summary>
    /// NAVEGACIÓN (paquete AI Navigation): al empezar el nivel arma un NavMesh del AIRE para los enemigos que vuelan.
    /// El juego es 2D de lado, así que la superficie se gira -90° en X (su "arriba" mira a la cámara) y queda sobre el
    /// plano XY: lo caminable es todo el rectángulo del nivel y cada pared o piso sólido (Collider2D de la capa Ground)
    /// se vuelve un obstáculo "Not Walkable" (NavMeshModifier). Las cosas que se mueven o se pueden destruir (paredes
    /// tratables, plataformas móviles) NO se hornean: llevan un NavMeshObstacle con carving, así que el NavMesh se
    /// recorta y se vuelve a abrir EN VIVO cuando desaparecen.
    /// Los voladores (EnemyBrain) piden el camino con NavMesh.CalculatePath cada ~0.3 s (NavSteering) y rodean
    /// las paredes en vez de atravesarlas. Sin el paquete, este componente no hace nada y vuelan directo.
    /// </summary>
    public class LevelNavMesh : MonoBehaviour
    {
        [Tooltip("Tamaño del vóxel al hornear (más chico = más preciso y más lento).")]
        [SerializeField] private float voxelSize = 0.2f;
        [Tooltip("Margen extra alrededor de los límites del nivel.")]
        [SerializeField] private float margin = 6f;

        /// <summary>true cuando ya hay NavMesh en este nivel.</summary>
        public static bool Ready { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Ready = false;

        private void OnDestroy() => Ready = false;

        private void Start()
        {
#if HK_NAVMESH
            Build();
#endif
        }

#if HK_NAVMESH
        private static readonly Unity.Profiling.ProfilerMarker BuildMarker = new Unity.Profiling.ProfilerMarker("HK.LevelNavMesh.Build");

        private void Build()
        {
            using (BuildMarker.Auto()) BuildInner();   // pico de CARGA: una sola vez al entrar al nivel
        }

        private void BuildInner()
        {
            LevelManager level = LevelManager.Current;
            if (level == null) return;
            Rect bounds = level.LevelBounds;

            var surfaceGo = new GameObject("NavMesh del aire");
            surfaceGo.transform.SetParent(transform, false);
            surfaceGo.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(-90f, 0f, 0f));
            var surface = surfaceGo.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.overrideVoxelSize = true;
            surface.voxelSize = Effects.WebPerformance.IsWeb ? Mathf.Max(voxelSize, 0.35f) : voxelSize;   // en Web, más rápido de hornear

            var temp = new List<GameObject>();
            // Lo "caminable": una losa que cubre el nivel; su cara de arriba (hacia la cámara) queda en z = 0.
            temp.Add(Box(surfaceGo.transform, "Aire", new Vector3(bounds.center.x, bounds.center.y, 0.5f),
                new Vector3(bounds.width + margin * 2f, bounds.height + margin * 2f, 1f), false));

            int obstacles = 0, dynamicObstacles = 0;
#pragma warning disable CS0618
            Collider2D[] colliders = FindObjectsByType<Collider2D>(FindObjectsSortMode.None);
#pragma warning restore CS0618
            foreach (Collider2D c in colliders)
            {
                if (c == null || !c.enabled || c.isTrigger || c.usedByEffector) continue;
                if (c.gameObject.layer != PhysicsLayers.Ground) continue;
                Bounds b = c.bounds;
                if (b.size.x < 0.05f || b.size.y < 0.05f) continue;

                Rigidbody2D rb = c.attachedRigidbody;
                bool moves = rb != null && rb.bodyType != RigidbodyType2D.Static;
                bool breakable = c.GetComponentInParent<EnemyHealth>() != null;
                if (moves || breakable)
                {
                    // Obstáculo dinámico: recorta el NavMesh mientras exista (y lo devuelve al destruirse).
                    var holder = new GameObject("Obstáculo NavMesh");
                    holder.transform.SetParent(c.transform, false);
                    holder.transform.SetPositionAndRotation(new Vector3(b.center.x, b.center.y, 0f), Quaternion.Euler(-90f, 0f, 0f));
                    var obstacle = holder.AddComponent<NavMeshObstacle>();
                    obstacle.shape = NavMeshObstacleShape.Box;
                    Vector3 lossy = holder.transform.lossyScale;
                    obstacle.size = new Vector3(b.size.x / Mathf.Max(0.01f, Mathf.Abs(lossy.x)), 6f, b.size.y / Mathf.Max(0.01f, Mathf.Abs(lossy.y)));
                    obstacle.carving = true;
                    obstacle.carveOnlyStationary = false;
                    dynamicObstacles++;
                    continue;
                }

                temp.Add(Box(surfaceGo.transform, "Pared", new Vector3(b.center.x, b.center.y, -1.5f),
                    new Vector3(b.size.x, b.size.y, 5f), true));
                obstacles++;
            }

            surface.BuildNavMesh();
            foreach (GameObject t in temp) Destroy(t);   // ya horneado: las cajas de ayuda sobran
            Ready = surface.navMeshData != null;
            Debug.Log($"[NavMesh] Horneado el aire del nivel: {obstacles} paredes fijas y {dynamicObstacles} obstáculos dinámicos.");
        }

        private static GameObject Box(Transform parent, string name, Vector3 center, Vector3 size, bool blocked)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(center, Quaternion.identity);
            var box = go.AddComponent<BoxCollider>();
            box.size = size;
            if (blocked)
            {
                var mod = go.AddComponent<NavMeshModifier>();
                mod.overrideArea = true;
                mod.area = 1;   // "Not Walkable"
            }
            return go;
        }
#endif
    }
}
