using UnityEngine;

namespace HealingKnight.Core.Combat
{
    /// <summary>Qué hace la bomba (o el misil de la nave) de un medicamento al reventar. Ver BombPayload.</summary>
    public enum BombStyle
    {
        Normal,
        /// <summary>Antibiótico (amplio espectro): se abre en 4 bombitas que caen alrededor.</summary>
        Racimo,
        /// <summary>Antiviral (REBOTA): una bolita brinca a los enemigos de al lado.</summary>
        Cadena,
        /// <summary>Antiparasitario (PERFORA): atraviesa a los primeros enemigos que toca antes de reventar.</summary>
        Perfora,
        /// <summary>Antihistamínico (ONDA ANCHA): onda grande que avienta lejos y borra balas.</summary>
        Onda,
        /// <summary>Antiinflamatorio (EXPLOTA): después del estallido revienta tres veces más alrededor.</summary>
        Explosiones,
        /// <summary>Mucolítico (CHORRO): deja un charco de gel que daña a lo que se quede adentro.</summary>
        Charco,
        /// <summary>Anticonvulsivo (ATURDE): calma (aturde) a todos los que alcanza y deja el campo neuroprotector.</summary>
        Calma,
        /// <summary>Anticoagulante (LARGO ALCANCE): suelta dos corrientes que corren lejos por el piso.</summary>
        Corriente
    }

    /// <summary>
    /// Un medicamento (tipo de cápsula). Cada asset es una cápsula distinta:
    /// Antibiótico, Antiviral, Antiinflamatorio, Antihistamínico y las regionales
    /// (Antiparasitario, Mucolítico...).
    /// </summary>
    [CreateAssetMenu(menuName = "Healing Knight/Medicamento", fileName = "Medicamento")]
    public class MedicationData : ScriptableObject
    {
        [Tooltip("Nombre que se muestra en el HUD.")]
        public string displayName = "Medicamento";

        [Tooltip("Color de la cápsula y del brazo-pistola.")]
        public Color color = Color.white;

        [Tooltip("Ícono para el HUD (opcional).")]
        public Sprite icon;

        [Tooltip("Sprite de la cápsula en vuelo (opcional; si está vacío se usa el del prefab).")]
        public Sprite capsuleSprite;

        [Tooltip("Marca las cápsulas que solo existen en un sistema (p. ej. Antiparasitario en el Digestivo).")]
        public bool isRegional;

        [Tooltip("Anticonvulsivo: no daña a las neuronas sanas (las cápsulas las atraviesan) y su bomba deja un campo neuroprotector.")]
        public bool calmsNeurons;

        [TextArea] public string description;

        [Header("Cómo dispara (cada cápsula tiene su estilo de pelea)")]
        [Tooltip("Palabra corta que sale en el HUD junto al nombre (ej. PERFORA).")]
        public string trait = "";
        [Tooltip("× el tiempo entre disparos (0.5 = dispara el doble de rápido).")]
        public float fireIntervalMultiplier = 1f;
        public float speedMultiplier = 1f;
        public float rangeMultiplier = 1f;
        public float damageMultiplier = 1f;
        [Tooltip("× el tamaño de la cápsula (más grande = más fácil atinarle).")]
        public float radiusMultiplier = 1f;
        public float knockbackMultiplier = 1f;
        [Tooltip("Cuántos enemigos EXTRA atraviesa (perfora).")]
        public int pierce;
        [Tooltip("Cuántas veces REBOTA hacia otro enemigo cercano después de pegar.")]
        public int chain;
        [Tooltip("Al pegar, también daña a los que estén alrededor (radio en unidades; 0 = no).")]
        public float splashRadius;
        [Tooltip("Qué parte del daño reciben los de alrededor.")]
        public float splashFactor = 0.5f;
        [Tooltip("Segundos que ATURDE a los enemigos comunes (los jefes no se aturden).")]
        public float stunTime;

        [Header("Bomba y misil (cada medicamento revienta distinto)")]
        [Tooltip("Qué hace al reventar: RACIMO se abre en bombitas, CADENA rebota a otros enemigos, PERFORA atraviesa, " +
                 "ONDA empuja lejos, EXPLOSIONES revienta varias veces, CHARCO deja un gel que daña, CALMA aturde, " +
                 "CORRIENTE suelta dos ondas por el piso.")]
        public BombStyle bombStyle = BombStyle.Normal;
        [Tooltip("Dibujo de la bomba (opcional). Vacío: se busca Resources/Armas/Bomba_<nombre del asset>; si no hay, " +
                 "Armas/Bomba pintada del color del medicamento.")]
        public Sprite bombSprite;
        [Tooltip("Dibujo del misil de la nave, apuntando a la DERECHA (opcional). Vacío: Resources/Armas/Misil_<nombre del asset>.")]
        public Sprite missileSprite;

        [Header("Sonido")]
        [Tooltip("Al disparar esta cápsula (corto, menos de 0.2 s).")]
        public AudioClip fireSound;
        [Tooltip("Cuando la cápsula hace daño (efectiva o parcial). Si es ineficaz suena el rebote general.")]
        public AudioClip hitSound;
    }
}
