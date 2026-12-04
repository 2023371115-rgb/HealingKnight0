using HealingKnight.Core.Progression;
using HealingKnight.Gameplay.Enemies;
using UnityEngine;

namespace HealingKnight.Gameplay.Level
{
    /// <summary>
    /// Suma puntos cuando cae un enemigo. Los puntos salen de las reglas del asset RunStats (no de la escena):
    /// vida máxima del enemigo × factor, así un jefe vale mucho más que un germen chico.
    /// Lo agrega el LevelManager al empezar el nivel.
    /// </summary>
    public class ScoreKeeper : MonoBehaviour
    {
        private RunStats stats;

        public void Init(RunStats runStats) => stats = runStats;

        private void OnEnable() => EnemyHealth.AnyDied += OnEnemyDied;
        private void OnDisable() => EnemyHealth.AnyDied -= OnEnemyDied;

        private void OnEnemyDied(EnemyHealth enemy)
        {
            if (stats == null || enemy == null || enemy.Data == null) return;
            if (!ArenaZone.ShouldAwardScore(enemy)) return;
            stats.AddScoreAt(stats.PointsForEnemy(enemy.Data.maxHealth), enemy.transform.position);
        }
    }
}
