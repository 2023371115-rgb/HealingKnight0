using HealingKnight.Gameplay.Audio;
using HealingKnight.Gameplay.Player;
using UnityEngine;

namespace HealingKnight.Gameplay.Level
{
    /// <summary>
    /// SUERO ORAL (sales de rehidratación): el tratamiento real contra la diarrea del rotavirus, porque repone el agua
    /// y las sales que se pierden. En el juego es un sobre/botella que flota y te cura al tocarlo (una sola vez).
    /// </summary>
    public class HealPickup : MonoBehaviour
    {
        [SerializeField] private float amount = 35f;
        [Tooltip("Bombas extra (el apéndice: tejido de defensa).")]
        [SerializeField] private int bombs = 0;
        [SerializeField] private float radius = 0.8f;
        [SerializeField, TextArea] private string message = "NODO: Suero oral. Repone el agua y las sales que se pierden con la diarrea. +Vida";
        [SerializeField] private Transform visual;
        [Tooltip("Falso = está pegado a algo (el apéndice es parte del colon): no flota, solo late.")]
        [SerializeField] private bool floats = true;
        [Tooltip("Premio de élite o minijefe: la parte que no puedas aprovechar (vida llena, bombas al máximo) se cambia por puntos.")]
        [SerializeField] private bool convertExcess;

        /// <summary>Puntos por cada punto de vida que no cabe y por cada bomba que no cabe.</summary>
        private const int PointsPerHealth = 10, PointsPerBomb = 150;

        private Vector3 basePosition;
        private bool taken;

        public void Configure(Transform art, float heal, int extraBombs = 0, string text = null)
        {
            visual = art;
            amount = heal;
            bombs = extraBombs;
            if (!string.IsNullOrEmpty(text)) message = text;
        }

        private void Awake() => basePosition = transform.position;

        /// <summary>Lo que no se pueda aprovechar se cambia por puntos (solo premios de élites y minijefes).</summary>
        public void SetConvertExcess(bool on) => convertExcess = on;

        private void Update()
        {
            if (taken) return;
            float t = Time.time;
            if (floats)
            {
                transform.position = basePosition + new Vector3(0f, Mathf.Sin(t * 2.2f) * 0.12f, 0f);
                if (visual != null) visual.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 1.5f) * 8f);
            }
            else if (visual != null)
            {
                float beat = Mathf.Max(0f, Mathf.Sin(t * 3f)) * 0.06f;   // late un poco: está vivo
                visual.localScale = new Vector3(1f + beat, 1f - beat * 0.5f, 1f);
            }

            PlayerController player = PlayerController.Current;
            if (player == null || !player.Health.IsAlive) return;
            if (Vector2.Distance(player.Position + Vector2.up * 0.9f, transform.position) > radius + 0.6f) return;

            taken = true;
            // Lo que no cabe se calcula ANTES de curar (por espacio libre, no por lo curado: así la Giardia
            // pegada, que te cura la mitad, no se puede "esquivar" cambiando la cura por puntos).
            float wastedHealth = Mathf.Max(0f, amount - (player.Health.Max - player.Health.Current));
            player.Health.Heal(amount);
            int wastedBombs = 0;
            if (bombs > 0)
            {
                PlayerBombs b = player.GetComponent<PlayerBombs>();
                if (b != null)
                {
                    wastedBombs = Mathf.Max(0, bombs - Mathf.Max(0, b.Max - b.Count));
                    b.Add(bombs);
                    if (wastedBombs < bombs)
                        Effects.ParticleFX.Play(Effects.ParticleFX.Kind.Sparkle, (Vector2)transform.position, new Color(1f, 0.6f, 0.2f), 10);
                }
            }
            string text = message;
            if (convertExcess)
            {
                int points = Mathf.RoundToInt(wastedHealth * PointsPerHealth / 10f) * 10 + wastedBombs * PointsPerBomb;
                var stats = HealingKnight.Core.Flow.GameSession.Stats;
                if (points > 0 && stats != null)
                {
                    stats.AddScoreAt(points, transform.position);
                    string full = wastedHealth > 0.5f && wastedBombs > 0 ? "vida y bombas al máximo" : wastedHealth > 0.5f ? "vida llena" : "bombas al máximo";
                    text += $" ({full}: +{points} puntos)";
                }
            }
            GameplayEvents.RaiseMessage(text);
            Sfx.Effect("Recoger_Vida", 0.9f);
            gameObject.SetActive(false);
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.4f, 0.8f, 1f, 0.8f);
            Gizmos.DrawWireSphere(transform.position, radius);
        }
    }
}
