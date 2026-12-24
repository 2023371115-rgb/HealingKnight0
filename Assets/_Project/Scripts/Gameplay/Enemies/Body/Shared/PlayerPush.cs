using HealingKnight.Gameplay.Player;
using UnityEngine;

namespace HealingKnight.Gameplay.Enemies
{
    /// <summary>
    /// EMPUJÓN sin daño (onda de histamina, estornudo, contracción involuntaria, arrastre de fimbrias): mueve a Knight
    /// unos instantes moviendo su cuerpo, igual que las corrientes del riñón (no pelea con sus controles).
    /// Se agrega solo al jugador la primera vez y se queda quieto cuando no hay empujón.
    /// </summary>
    [DefaultExecutionOrder(75)]
    public class PlayerPush : MonoBehaviour
    {
        private Vector2 velocity;
        private float left, total;
        private PlayerController player;

        public bool Active => left > 0f;

        /// <summary>Empuja al jugador con 'velocity' (unidades/s) que se apaga en 'seconds'.</summary>
        public static void Apply(PlayerController target, Vector2 velocity, float seconds)
        {
            if (target == null || target.Motor == null || seconds <= 0f) return;
            PlayerPush push = target.GetComponent<PlayerPush>();
            if (push == null) push = target.gameObject.AddComponent<PlayerPush>();
            push.player = target;
            // El empujón más fuerte manda; si ya había uno se suman las direcciones.
            push.velocity = push.left > 0f ? push.velocity + velocity : velocity;
            push.left = push.total = Mathf.Max(push.left, seconds);
        }

        /// <summary>Para el arrastre (fimbria cortada, el jugador hizo dash).</summary>
        public static void Stop(PlayerController target)
        {
            if (target == null) return;
            PlayerPush push = target.GetComponent<PlayerPush>();
            if (push != null) push.left = 0f;
        }

        private void FixedUpdate()
        {
            if (left <= 0f) return;
            if (player == null) player = GetComponent<PlayerController>();
            if (player == null || player.Motor == null || player.IsFlying || !player.Health.IsAlive) { left = 0f; return; }
            float k = total > 0f ? left / total : 0f;
            player.Motor.Body.position += velocity * k * Time.fixedDeltaTime;
            left -= Time.fixedDeltaTime;
        }
    }
}
