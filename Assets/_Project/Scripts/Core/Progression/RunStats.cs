using System;
using HealingKnight.Core.Events;
using UnityEngine;

namespace HealingKnight.Core.Progression
{
    /// <summary>
    /// Estadísticas de la partida en curso (puntaje y vidas) como CONTENEDOR DE DATOS (ScriptableObject).
    /// Nada de esto vive en un objeto de la escena: el LevelManager, el HUD, la pantalla de Game Over y el guardado
    /// leen y escriben aquí, y se enteran de los cambios por los canales de eventos (también assets).
    /// Las reglas (cuántas vidas, cuántos puntos vale cada cosa) se ajustan en el Inspector del asset.
    /// </summary>
    [CreateAssetMenu(menuName = "Healing Knight/Estadísticas de la partida", fileName = "RunStats")]
    public class RunStats : ScriptableObject
    {
        [Header("Vidas")]
        [Tooltip("Vidas al empezar cada nivel.")]
        [Min(1)] public int startingLives = 3;
        [Tooltip("Máximo de vidas que puedes juntar.")]
        [Min(1)] public int maxLives = 5;
        [Tooltip("Cada cuántos puntos ganas una vida extra (0 = nunca).")]
        [Min(0)] public int extraLifeEvery = 10000;

        [Header("Puntaje")]
        [Tooltip("Puntos por enemigo = su vida máxima × esto (redondeado a decenas).")]
        public float pointsPerEnemyHealth = 3f;
        [Min(0)] public int minEnemyPoints = 50;
        [Min(0)] public int maxEnemyPoints = 5000;
        [Tooltip("Puntos por encontrar un secreto (solo la primera vez).")]
        [Min(0)] public int secretPoints = 1000;
        [Tooltip("Bono por terminar el nivel.")]
        [Min(0)] public int levelClearBonus = 1500;
        [Tooltip("Bono por cada vida que te quede al terminar.")]
        [Min(0)] public int bonusPerLife = 500;

        [Header("Canales de eventos (assets)")]
        public IntEventChannel scoreChanged;
        public IntEventChannel livesChanged;
        public GameEventChannel gameOver;
        public Vector2EventChannel pointsPopup;

        // Valores de la partida: NO se guardan en el asset (si no, el asset quedaría modificado al salir de Play).
        [NonSerialized] private int score;
        [NonSerialized] private int lives;
        [NonSerialized] private int nextExtraLife;
        [NonSerialized] private int lastPoints;

        public int Score => score;
        public int Lives => lives;
        public bool IsGameOver => lives <= 0;
        /// <summary>Los últimos puntos sumados (el "+100" que se muestra donde pasó).</summary>
        public int LastPoints => lastPoints;

        /// <summary>Puntos que vale un enemigo con esa vida máxima (los jefes valen más porque tienen más vida).</summary>
        public int PointsForEnemy(float maxHealth)
        {
            int pts = Mathf.RoundToInt(maxHealth * pointsPerEnemyHealth / 10f) * 10;
            return Mathf.Clamp(pts, minEnemyPoints, maxEnemyPoints);
        }

        /// <summary>Al entrar a un nivel (o reintentarlo): puntaje en 0 y vidas completas.</summary>
        public void BeginLevel()
        {
            score = 0;
            lives = startingLives;
            nextExtraLife = extraLifeEvery;
            if (scoreChanged != null) scoreChanged.Raise(score);
            if (livesChanged != null) livesChanged.Raise(lives);
        }

        public void AddScore(int points)
        {
            if (points <= 0) return;
            score += points;
            if (scoreChanged != null) scoreChanged.Raise(score);
            while (extraLifeEvery > 0 && score >= nextExtraLife)
            {
                nextExtraLife += extraLifeEvery;
                if (lives < maxLives)
                {
                    lives++;
                    if (livesChanged != null) livesChanged.Raise(lives);
                }
            }
        }

        /// <summary>Suma puntos y avisa dónde (para el "+100" que sale en pantalla).</summary>
        public void AddScoreAt(int points, Vector2 where)
        {
            lastPoints = points;
            AddScore(points);
            if (points > 0 && pointsPopup != null) pointsPopup.Raise(where);
        }

        /// <summary>Pierde una vida. Devuelve true si todavía quedan (si no, avisa Game Over).</summary>
        public bool LoseLife()
        {
            lives = Mathf.Max(0, lives - 1);
            if (livesChanged != null) livesChanged.Raise(lives);
            if (lives > 0) return true;
            if (gameOver != null) gameOver.Raise();
            return false;
        }

        /// <summary>
        /// Vuelves a tener al menos las vidas de inicio (al vencer a un minijefe en un nivel muy largo, como Arterias
        /// y venas). Si tenías más, no se te quitan. Devuelve true si te dio alguna.
        /// </summary>
        public bool RefillLives()
        {
            if (lives >= startingLives) return false;
            lives = startingLives;
            if (livesChanged != null) livesChanged.Raise(lives);
            return true;
        }

        /// <summary>Bono al terminar el nivel: fijo + por cada vida que te quedó. Devuelve cuánto fue.</summary>
        public int AwardLevelClear()
        {
            int bonus = levelClearBonus + Mathf.Max(0, lives) * bonusPerLife;
            AddScore(bonus);
            return bonus;
        }

        private void OnEnable()
        {
            score = 0;
            lives = startingLives;
            nextExtraLife = extraLifeEvery;
        }
    }
}
