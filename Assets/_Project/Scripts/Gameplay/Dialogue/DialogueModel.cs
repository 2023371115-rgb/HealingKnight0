using System;

namespace HealingKnight.Gameplay.Dialogue
{
    // =====================================================================================================
    // Formato de los guiones (Dialogos/Resources/Dialogos/*.json). Cada archivo puede traer cualquier parte:
    //   { "voces": [...], "personajes": [...], "conversaciones": [...] }
    // Los nombres de los campos van en español para que se puedan editar sin abrir el código.
    // =====================================================================================================

    /// <summary>Un archivo de guiones (todas las listas son opcionales).</summary>
    [Serializable]
    public class DialogueFile
    {
        public VoiceProfile[] voces;
        public SpeakerProfile[] personajes;
        public Conversation[] conversaciones;
    }

    /// <summary>
    /// PERFIL VOCAL: con qué sonido "habla" un personaje. No son voces humanas: el motor sintetiza un banco de 5
    /// sonidos cortos con estos datos y los va tocando con las letras (o usa grabaciones si existen en
    /// Audio/Resources/Voces/&lt;id&gt;_1..5).
    /// </summary>
    [Serializable]
    public class VoiceProfile
    {
        public string id;
        /// <summary>Frecuencia base en Hz (grave = número bajo).</summary>
        public float frecuencia = 300f;
        /// <summary>Duración de cada sonido en milisegundos.</summary>
        public float duracion = 60f;
        /// <summary>
        /// Fuente sonora: senoidal, electronica, robot, triangular, elastica, resonante, cuadrada, dentada, ruido,
        /// burbuja, rugido, dragon, mineral, derrumbe, capas, fm, eco, metal, chasquido, electrica, latido, estatica,
        /// balbuceo, distorsion.
        /// </summary>
        public string fuente = "senoidal";
        /// <summary>Cambio de tono al azar en cada sonido (0.1 = ±10 %).</summary>
        public float variacion = 0.08f;
        public float volumen = 0.8f;
        /// <summary>Suena una vez cada N letras (1 = cada letra).</summary>
        public int cadaLetras = 2;
    }

    /// <summary>Quién habla: nombre, voz, ritmo del texto y a qué jefe del juego corresponde.</summary>
    [Serializable]
    public class SpeakerProfile
    {
        public string id;
        public string nombre;
        /// <summary>Subtítulo bajo el nombre ("El glotón").</summary>
        public string apodo;
        public string voz;
        /// <summary>Letras por segundo.</summary>
        public float velocidad = 30f;
        /// <summary>Efecto de letras por defecto: ninguno, vibrar, temblor, onda, rebote, pulso, distorsion, golpe.</summary>
        public string efecto = "ninguno";
        /// <summary>Color de su etiqueta y de su globo (#RRGGBB).</summary>
        public string color = "#FFFFFF";
        /// <summary>Nombres de sus EnemyData (separados por coma): así el motor lo reconoce cuando empieza su pelea.</summary>
        public string enemigo;
        /// <summary>Vida (0-1) a la que dice su línea de "fase2" y de "final" (0 = no la dice sola).</summary>
        public float fase2;
        public float fase3;
    }

    /// <summary>
    /// Una CONVERSACIÓN: lo que pasa cuando a un personaje le sucede un 'evento' (presentacion, fase2, final,
    /// derrota, regresa, los de cada jefe y los reactivos como bomba o escudo).
    /// </summary>
    [Serializable]
    public class Conversation
    {
        public string id;
        public string personaje;
        public string evento;
        /// <summary>Solo en escenas cuyo nombre contenga este texto (la lombriz habla distinto en cada intestino).</summary>
        public string escena;
        /// <summary>true = cuadro de diálogo que PAUSA el juego; false = globo encima del personaje sin pausar.</summary>
        public bool pausa;
        /// <summary>Se guarda como vista y no se repite completa (ver 'alRepetir').</summary>
        public bool unaVez;
        /// <summary>Ya vista: "ultima" = solo la última línea del personaje en globo; "nada" = no sale.</summary>
        public string alRepetir = "ultima";
        /// <summary>Segundos antes de poder salir otra vez (para eventos que se repiten).</summary>
        public float espera = 8f;
        /// <summary>Máximo de veces por pelea (0 = sin límite).</summary>
        public int maxPorPelea = 2;
        public DialogueLine[] lineas;
    }

    /// <summary>Una línea: quién, qué dice, con qué cara y cómo se ve el texto.</summary>
    [Serializable]
    public class DialogueLine
    {
        public string quien;
        public string texto;
        /// <summary>
        /// neutral, sonriente, enojado, sorprendido, herido, derrotado (las 6 caras que se dibujan) y también feliz, burlon,
        /// orgulloso, furioso, asustado, confundido, dolor, triste o inocente (usan la cara más parecida).
        /// </summary>
        public string emocion;
        public string efecto;
        public float velocidad;
        /// <summary>Otra voz solo para esta línea (el Homúnculo cambia de voz en cada fase).</summary>
        public string voz;
        /// <summary>Otro retrato solo para esta línea, sin la emoción: "homunculo_f3" → Retratos/homunculo_f3_enojado.</summary>
        public string retrato;
        /// <summary>Sin texto: solo hace este número de sonidos (el cálculo gigante no habla).</summary>
        public int sonidos;
    }
}
