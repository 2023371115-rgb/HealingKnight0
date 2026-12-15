using HealingKnight.Gameplay.Player;
using UnityEngine;

namespace HealingKnight.Gameplay.Enemies
{
    /// <summary>
    /// Prueba de estrés para el reporte del Profiler (AU 4.1): copia enemigos comunes del nivel alrededor del jugador
    /// hasta que haya 'target' activos. Solo funciona en el Editor y en builds de desarrollo (F5 en el medidor).
    /// </summary>
    public static class StressTest
    {
        public static int Spawn(int target = 20)
        {
            if (!Debug.isDebugBuild) return 0;
            PlayerController player = PlayerController.Current;
            if (player == null) return 0;

            // Modelos: enemigos comunes (no jefes) que haya en el nivel, activos o esperando su oleada.
            var models = new System.Collections.Generic.List<EnemyHealth>();
#pragma warning disable CS0618
            foreach (EnemyHealth e in Object.FindObjectsByType<EnemyHealth>(FindObjectsInactive.Include, FindObjectsSortMode.None))
#pragma warning restore CS0618
                if (e != null && e.Data != null && e.Data.maxHealth < 200f && e.IsAlive) models.Add(e);
            if (models.Count == 0) return 0;

            int made = 0;
            Vector2 center = player.transform.position;
            for (int i = 0; EnemyHealth.Active.Count < target && i < target * 2; i++)
            {
                EnemyHealth model = models[i % models.Count];
                float side = i % 2 == 0 ? 1f : -1f;
                Vector3 pos = new Vector3(center.x + side * Random.Range(4f, 9f), center.y + Random.Range(1f, 4f), model.transform.position.z);
                GameObject copy = Object.Instantiate(model.gameObject, pos, model.transform.rotation);
                copy.name = model.gameObject.name + " (estrés)";
                copy.SetActive(true);
                made++;
            }
            Debug.Log($"[Estrés] {made} enemigos nuevos; activos: {EnemyHealth.Active.Count}.");
            return made;
        }
    }
}
