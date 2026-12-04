using System;
using UnityEngine;

namespace HealingKnight.Core.Events
{
    /// <summary>Canal de evento con un número (ScriptableObject): puntaje nuevo, vidas que quedan...</summary>
    [CreateAssetMenu(menuName = "Healing Knight/Eventos/Evento con número", fileName = "EventoNumero")]
    public class IntEventChannel : ScriptableObject
    {
        [TextArea] public string descripcion;

        public event Action<int> Raised;

        public void Raise(int value) => Raised?.Invoke(value);

        private void OnEnable() => Raised = null;
    }
}
