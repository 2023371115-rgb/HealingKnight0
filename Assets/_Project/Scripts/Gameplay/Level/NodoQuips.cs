using System.Collections;
using HealingKnight.Gameplay.Enemies;
using HealingKnight.Gameplay.Player;
using UnityEngine;

namespace HealingKnight.Gameplay.Level
{
    /// <summary>
    /// La PERSONALIDAD de NODO: comentarios propios cuando aparece cada jefe y cuando te quedas con poca vida.
    /// (Lo explicativo lo dicen los letreros y los jefes; aquí NODO opina.) Va uno en cada nivel.
    /// </summary>
    public class NodoQuips : MonoBehaviour
    {
        [SerializeField] private float lowHealth = 0.3f;
        [SerializeField] private float lowHealthCooldown = 45f;

        private PlayerController hooked;
        private float nextLowHealth;
        private int lastLowLine = -1;

        private static readonly string[] LowHealthLines =
        {
            "NODO: Caballero, estás parpadeando en rojo. No es buena señal.",
            "NODO: Tu integridad está bajando. Busca suero, oxígeno o una placa de Peyer.",
            "NODO: Si te pegan otra vez voy a tener que llenar mucho papeleo. ¡Cuídate!",
            "NODO: Recuerda el escudo: levantarlo a tiempo también es atacar.",
        };

        private void OnEnable() => GameplayEvents.BossStarted += OnBossStarted;

        private void OnDisable()
        {
            GameplayEvents.BossStarted -= OnBossStarted;
            Hook(null);
        }

        private void Update()
        {
            // El jugador puede aparecer después que este objeto (lo crea el LevelManager): se engancha cuando exista.
            if (hooked == null && PlayerController.Current != null) Hook(PlayerController.Current);
        }

        private void Hook(PlayerController player)
        {
            if (hooked != null) hooked.Health.HealthChanged -= OnHealthChanged;
            hooked = player;
            if (hooked != null) hooked.Health.HealthChanged += OnHealthChanged;
        }

        private void OnHealthChanged(float current, float max)
        {
            if (max <= 0f || current <= 0f || current / max > lowHealth || Time.time < nextLowHealth) return;
            nextLowHealth = Time.time + lowHealthCooldown;
            int i;
            do { i = Random.Range(0, LowHealthLines.Length); } while (i == lastLowLine && LowHealthLines.Length > 1);
            lastLowLine = i;
            GameplayEvents.RaiseMessage(LowHealthLines[i]);
        }

        private void OnBossStarted(string bossName, EnemyHealth health)
        {
            string line = LineFor(bossName);
            if (!string.IsNullOrEmpty(line)) StartCoroutine(SayLater(line, 2.5f));
        }

        private static IEnumerator SayLater(string line, float delay)
        {
            yield return new WaitForSeconds(delay);
            GameplayEvents.RaiseMessage(line);
        }

        /// <summary>El comentario de NODO para cada jefe (por su nombre).</summary>
        private static string LineFor(string bossName)
        {
            string n = string.IsNullOrEmpty(bossName) ? "" : bossName.ToUpperInvariant();
            if (n.Contains("HOMÚNCULO") || n.Contains("HOMUNCULO"))
                return "NODO: Es el último, Caballero. Todo lo que aprendiste en el viaje... lo vas a necesitar aquí.";
            if (n.Contains("BEZOAR")) return "NODO: ¿Eso es... una bola de comida? Alguien no masticó bien. Muy mal, Paciente 001.";
            if (n.Contains("TENIA")) return "NODO: Una tenia. Mide metros y vive de lo que comes. Qué inquilina tan grosera.";
            // La persecución del intestino delgado se llama "Lombriz"; la pelea final del grueso, "LOMBRIZ".
            if (bossName == "Lombriz") return "NODO: ¡La lombriz! Juega a las escondidas en el intestino. Pégale cuando saque la cabeza.";
            if (n.Contains("LOMBRIZ")) return "NODO: Otra vez la lombriz. Esta vez no hay válvula por dónde escaparse.";
            if (n.Contains("SARRO")) return "NODO: El Sarro: placa que nadie cepilló en meses. Vamos a raspar.";
            if (n.Contains("TOS")) return "NODO: La Reina de la tos ferina. Tose en ráfagas de tres: cuenta y salta.";
            if (n.Contains("TUBERCULOSIS")) return "NODO: Una nave blindada con cera. La tuberculosis no juega limpio... nosotros tampoco.";
            if (n.Contains("ABSCESO")) return "NODO: Un absceso. Huele tan mal como se ve. No respires... (es broma, sí respira).";
            if (n.Contains("RABIA")) return "NODO: La rabia viaja por los nervios como un tren. ¡Pártela en pedazos!";
            if (n.Contains("TOXOPLASMA")) return "NODO: Shhh... El toxoplasma se esconde. Si no te ve, lo sorprendes.";
            if (n.Contains("EPSTEIN")) return "NODO: Epstein-Barr se mete a nuestros propios linfocitos. Cuídalos: son de los nuestros.";
            if (n.Contains("CRUZI")) return "NODO: Caballero, tengo buenas y malas noticias. Encontré el origen de la arritmia. La mala: tiene alas, escupe fuego y viene directo hacia nosotros.";
            if (n.Contains("ATEROMA")) return "NODO: Una placa de colesterol del tamaño de un edificio. Menos papas fritas, Paciente 001.";
            if (n.Contains("PLASMODIUM")) return "NODO: El Plasmodium se esconde en un glóbulo rojo. Busca el anillito morado.";
            if (n.Contains("TROMBO")) return "NODO: ¡Va directo al cerebro! Si llega, es una embolia. ¡No lo pierdas de vista!";
            if (n.Contains("PROTEUS")) return "NODO: Una colonia pegada a la pared. Si dejas de dispararle, se regenera. ¡Sin pausas!";
            if (n.Contains("CÁLCULO") || n.Contains("CALCULO")) return "NODO: Una piedra en el riñón. Dicen que duelen muchísimo... hoy le toca a ella.";
            return null;
        }
    }
}
