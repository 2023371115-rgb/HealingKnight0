using HealingKnight.Core.Flow;
using HealingKnight.Core.Progression;
using HealingKnight.Gameplay.Audio;
using HealingKnight.Gameplay.Effects;
using HealingKnight.Gameplay.Player;
using UnityEngine;

namespace HealingKnight.Gameplay.Level
{
    /// <summary>
    /// Objeto que DESBLOQUEA un nivel secreto: el diente del Estómago (Boca), la amígdala de la Tráquea, el nervio
    /// óptico del Cerebro (Ojo) y el riñoncito de Arterias y venas (Riñón). Al tocarlo:
    ///  1) brinca, gira y se encoge entre chispas (animación de recolección);
    ///  2) registra el secreto en el guardado: el nivel aparece al momento en el mapa del cuerpo;
    ///  3) el HUD muestra "¡NUEVO NIVEL SECRETO DESBLOQUEADO!" con la imagen del mundo y
    ///     "Disponible en el menú de selección de niveles";
    ///  4) el juego sigue en el mismo lugar: ya NO te lleva al nivel.
    /// Si el secreto ya está en el guardado, el objeto no aparece (no se puede recoger dos veces ni repetir el aviso),
    /// aunque vuelvas al nivel o cargues la partida.
    /// </summary>
    public class SecretTooth : MonoBehaviour
    {
        [SerializeField] private string secretId = "digestivo_boca";
        [Tooltip("Nivel que desbloquea (su nombre y su imagen salen en el aviso).")]
        [SerializeField] private LevelData targetLevel;
        [Tooltip("Imagen para el aviso. Vacío = la del nivel (LevelData.preview); si tampoco hay, el aviso dibuja una figura.")]
        [SerializeField] private Sprite preview;
        [Tooltip("Lo que dice NODO al recogerlo (además de la tarjeta).")]
        [SerializeField, TextArea] private string firstMessage = "¡ME ENCONTRASTE! Ya puedes visitar la boca... ¡ahí vivo yo!";
        [Tooltip("Por si el secreto ya estaba registrado de otra forma.")]
        [SerializeField, TextArea] private string againMessage = "Este nivel secreto ya estaba en el mapa.";
        [SerializeField] private float radius = 1.1f;
        [Tooltip("Lo que dura la animación de recolección (el juego no se detiene).")]
        [SerializeField] private float collectTime = 1.1f;
        [SerializeField] private Transform visual;

        private Vector3 basePosition;
        private Vector3 baseScale = Vector3.one;
        private bool triggered;
        private float timer;

        private void Awake()
        {
            basePosition = transform.position;
            if (visual != null) baseScale = visual.localScale;
        }

        private void Start()
        {
            // Ya recogido (en esta partida o en una cargada): no vuelve a aparecer.
            if (GameSession.Save != null && GameSession.Save.HasSecret(secretId)) gameObject.SetActive(false);
        }

        private void Update()
        {
            float t = Time.time;
            if (!triggered)
            {
                // Flota y se mece, como si estuviera de buenas.
                transform.position = basePosition + new Vector3(0f, Mathf.Sin(t * 2f) * 0.12f, 0f);
                if (visual != null) visual.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 1.4f) * 8f);

                PlayerController player = PlayerController.Current;
                if (player != null && player.Health.IsAlive && Vector2.Distance(player.Motor.Center, transform.position) <= radius) Collect();
                return;
            }

            // Recolección: brinca, gira cada vez más rápido y se encoge hasta desaparecer entre chispas.
            timer += Time.deltaTime;
            float k = Mathf.Clamp01(timer / Mathf.Max(0.2f, collectTime));
            float hop = Mathf.Sin(Mathf.Min(1f, k * 1.6f) * Mathf.PI) * 1.1f;
            transform.position = basePosition + new Vector3(0f, hop + k * 0.6f, 0f);
            if (visual != null)
            {
                visual.localRotation = Quaternion.Euler(0f, 0f, k * k * 900f);
                float grow = k < 0.35f ? Mathf.Lerp(1f, 1.45f, k / 0.35f) : Mathf.Lerp(1.45f, 0f, (k - 0.35f) / 0.65f);
                visual.localScale = baseScale * grow;
            }
            if (Random.value < 0.35f)
                ParticleFX.Play(ParticleFX.Kind.Sparkle, (Vector2)transform.position + Random.insideUnitCircle * 0.6f, new Color(1f, 0.92f, 0.5f), 2);
            if (k >= 1f)
            {
                ParticleFX.Play(ParticleFX.Kind.Sparkle, transform.position, new Color(1f, 0.95f, 0.6f), 22);
                gameObject.SetActive(false);
            }
        }

        private void Collect()
        {
            triggered = true;
            timer = 0f;
            bool isNew = GameSession.FindSecret(secretId);   // guarda al momento: el mapa ya lo muestra

            LevelData level = targetLevel != null ? targetLevel : FindLevelBySecret(secretId);
            Sprite picture = preview != null ? preview : level != null ? level.preview : null;
            string name = level != null ? level.displayName : "Nivel secreto";

            ParticleFX.Play(ParticleFX.Kind.Sparkle, transform.position, new Color(1f, 0.92f, 0.5f), 16);
            Sfx.Effect("Diente_Secreto");
            Sfx.Effect("Secuencia_Correcta", 0.7f);
            if (isNew)
            {
                GameplayEvents.RaiseSecretUnlocked(name, picture);
                if (!string.IsNullOrEmpty(firstMessage)) GameplayEvents.RaiseMessage(firstMessage);
            }
            else if (!string.IsNullOrEmpty(againMessage)) GameplayEvents.RaiseMessage(againMessage);
        }

        /// <summary>El nivel oculto que se abre con este secreto (busca en el catálogo).</summary>
        public static LevelData FindLevelBySecret(string id)
        {
            GameCatalog catalog = GameSession.Catalog;
            if (catalog == null || string.IsNullOrEmpty(id)) return null;
            foreach (SystemData system in catalog.systems)
            {
                if (system == null) continue;
                foreach (LevelData level in system.levels)
                    if (level != null && level.hidden && level.secretId == id) return level;
            }
            return null;
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.95f, 0.6f, 0.8f);
            Gizmos.DrawWireSphere(transform.position, radius);
        }
    }
}
