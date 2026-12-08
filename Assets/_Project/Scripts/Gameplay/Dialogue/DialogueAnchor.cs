using UnityEngine;

namespace HealingKnight.Gameplay.Dialogue
{
    /// <summary>
    /// De dónde salen los globos de un personaje: 'height' unidades arriba de este objeto. Sin esto, el globo va arriba
    /// de lo más alto de su dibujo (el Homúnculo lo usa porque crece en cada fase).
    /// </summary>
    public class DialogueAnchor : MonoBehaviour
    {
        public float height = 3f;
    }
}
