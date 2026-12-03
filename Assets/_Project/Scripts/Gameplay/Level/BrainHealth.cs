using System;
using System.Collections;
using HealingKnight.Core.Flow;
using HealingKnight.Gameplay.Player;
using UnityEngine;

namespace HealingKnight.Gameplay.Level
{
    /// <summary>
    /// Salud del cerebro (GDD 5.14): segunda barra, independiente de la del jugador.
    /// No se recupera sola (solo calmando neuronas rojas) y morir no la restaura.
    /// Proyectil enemigo que pega en una neurona sana: −3. Neurona roja: la va gastando poco a poco.
    /// Si llega a 0: cuesta una VIDA y regresas al último punto de guardado con el cerebro recuperado
    /// (antes se reiniciaba todo el nivel).
    /// </summary>
    public class BrainHealth : MonoBehaviour
    {
        [SerializeField] private float max = 100f;
        [SerializeField, TextArea] private string defeatMessage =
            "NODO: ¡La salud del cerebro llegó a 0! Perdimos una vida... regresamos al último punto de guardado.";
        [SerializeField] private float restartDelay = 1.5f;
        [Tooltip("Con cuánta salud vuelve el cerebro al reaparecer (0..1).")]
        [SerializeField, Range(0.2f, 1f)] private float recoverTo = 1f;

        private float current;
        private bool depleted;

        public static BrainHealth Current { get; private set; }
        public float Value => current;
        public float Max => max;
        public float Health01 => max > 0f ? current / max : 0f;

        public event Action<float, float> Changed; // (actual, máxima)
        public event Action Depleted;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Current = null;

        private void Awake()
        {
            Current = this;
            current = max;
        }

        private void OnDestroy()
        {
            if (Current == this) Current = null;
        }

        /// <summary>Sanar una neurona hiperexcitada devuelve un poco (te perdona un error).</summary>
        public void Heal(float amount)
        {
            if (depleted || amount <= 0f) return;
            current = Mathf.Min(max, current + amount);
            Changed?.Invoke(current, max);
        }

        public void Damage(float amount)
        {
            if (depleted || amount <= 0f) return;
            current = Mathf.Max(0f, current - amount);
            Changed?.Invoke(current, max);
            if (current <= 0f) StartCoroutine(NegativeEnding());
        }

        private IEnumerator NegativeEnding()
        {
            depleted = true;
            Depleted?.Invoke();
            if (!string.IsNullOrEmpty(defeatMessage)) GameplayEvents.RaiseMessage(defeatMessage);

            yield return new WaitForSeconds(restartDelay);
            PlayerController player = PlayerController.Current;
            if (player == null) { GameSession.ReloadCurrentScene(); yield break; }
            // Cuenta como una muerte: el LevelManager quita una vida y te regresa al punto de guardado (o Game Over).
            player.Respawned -= OnPlayerRespawned;
            player.Respawned += OnPlayerRespawned;
            if (player.Health.IsAlive) player.Health.Kill();
        }

        private void OnPlayerRespawned(Vector2 _)
        {
            PlayerController player = PlayerController.Current;
            if (player != null) player.Respawned -= OnPlayerRespawned;
            depleted = false;
            current = max * recoverTo;
            Changed?.Invoke(current, max);
            GameplayEvents.RaiseMessage("NODO: Cerebro recuperado. Cuida las neuronas: los disparos enemigos las dañan.");
        }
    }
}
