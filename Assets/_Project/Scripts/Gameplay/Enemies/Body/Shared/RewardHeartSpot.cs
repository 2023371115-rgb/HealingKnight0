using UnityEngine;

namespace HealingKnight.Gameplay.Enemies
{
    /// <summary>
    /// Un CORAZÓN DE VERDAD colocado en el nivel (el mismo dibujo que el premio de los élites), para que puedas
    /// compararlo con los disfraces del S. pyogenes imitador. Se arma al empezar y este componente se quita.
    /// </summary>
    public class RewardHeartSpot : MonoBehaviour
    {
        [SerializeField] private float heal = 15f;
        [SerializeField, TextArea] private string message = "Corazón de verdad: brilla con destellos y flota parejo.";

        public void Configure(float healAmount, string pickupMessage)
        {
            heal = healAmount;
            message = pickupMessage;
        }

        private void Start()
        {
            GameObject heart = EliteEnemy.SpawnReward(transform.position, heal, 0, message);
            heart.transform.SetParent(transform.parent, true);
            Destroy(this);
        }
    }
}
