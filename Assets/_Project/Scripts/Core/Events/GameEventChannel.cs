using System;
using UnityEngine;

namespace HealingKnight.Core.Events
{
    /// <summary>
    /// Canal de evento SIN datos guardado como asset (ScriptableObject). Quien avisa y quien escucha solo comparten
    /// el asset: no se conocen ni tienen que estar en la misma escena (ej. "Game Over", "Nivel completado").
    /// </summary>
    [CreateAssetMenu(menuName = "Healing Knight/Eventos/Evento simple", fileName = "Evento")]
    public class GameEventChannel : ScriptableObject
    {
        [TextArea] public string descripcion;

        public event Action Raised;

        public void Raise() => Raised?.Invoke();

        // Con "Enter Play Mode Options" sin recarga de dominio el asset sigue vivo entre ejecuciones:
        // se limpian los suscriptores viejos al cargarse.
        private void OnEnable() => Raised = null;
    }
}
