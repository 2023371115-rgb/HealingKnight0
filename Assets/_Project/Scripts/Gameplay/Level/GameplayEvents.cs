using System;
using UnityEngine;

namespace HealingKnight.Gameplay.Level
{
    /// <summary>
    /// Avisos globales del nivel. La interfaz (HUD) y el audio se suscriben aquí
    /// sin que el gameplay tenga que conocerlos.
    /// </summary>
    public static class GameplayEvents
    {
        public static event Action<ArenaZone> ArenaStarted;
        public static event Action<ArenaZone, int, int> WaveStarted;   // arena, oleada (1..n), total
        public static event Action<ArenaZone> ArenaCleared;
        public static event Action LevelCompleted;
        public static event Action PlayerDefeated;
        public static event Action<Practice, string> PracticeHint;
        public static event Action<string> Message;                     // textos breves de NODO / tutorial
        public static event Action<string, Enemies.EnemyHealth> BossStarted; // nombre, vida del jefe
        public static event Action BossEnded;
        /// <summary>El jefe cambió de nombre en su barra (las fases del Homúnculo, su resistencia).</summary>
        public static event Action<string> BossNameChanged;
        /// <summary>
        /// Se desbloqueó un nivel secreto (nombre del nivel e imagen del mundo; la imagen puede ser null).
        /// El HUD muestra la tarjeta "¡NUEVO NIVEL SECRETO DESBLOQUEADO!"; el juego no se detiene.
        /// </summary>
        public static event Action<string, Sprite> SecretUnlocked;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            ArenaStarted = null;
            WaveStarted = null;
            ArenaCleared = null;
            LevelCompleted = null;
            PlayerDefeated = null;
            Message = null;
            PracticeHint = null;
            BossStarted = null;
            BossEnded = null;
            BossNameChanged = null;
            SecretUnlocked = null;
        }

        public static void RaiseArenaStarted(ArenaZone arena) => ArenaStarted?.Invoke(arena);
        public static void RaiseWaveStarted(ArenaZone arena, int wave, int total) => WaveStarted?.Invoke(arena, wave, total);
        public static void RaiseArenaCleared(ArenaZone arena) => ArenaCleared?.Invoke(arena);
        public static void RaiseLevelCompleted() => LevelCompleted?.Invoke();
        public static void RaisePlayerDefeated() => PlayerDefeated?.Invoke();
        public static void RaisePractice(Practice action, string text) => PracticeHint?.Invoke(action, text);
        public static void RaiseMessage(string text) => Message?.Invoke(text);
        public static void RaiseBossStarted(string name, Enemies.EnemyHealth health) => BossStarted?.Invoke(name, health);
        public static void RaiseBossEnded() => BossEnded?.Invoke();
        public static void RaiseBossNameChanged(string name) => BossNameChanged?.Invoke(name);
        public static void RaiseSecretUnlocked(string levelName, Sprite picture) => SecretUnlocked?.Invoke(levelName, picture);
    }
}
