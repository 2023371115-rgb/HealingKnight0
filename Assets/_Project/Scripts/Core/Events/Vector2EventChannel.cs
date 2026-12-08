using System;
using UnityEngine;

namespace HealingKnight.Core.Events
{
    /// <summary>Canal de evento con una posición (ScriptableObject): dónde explotó algo, dónde murió un enemigo...</summary>
    [CreateAssetMenu(menuName = "Healing Knight/Eventos/Evento con posición", fileName = "EventoPosicion")]
    public class Vector2EventChannel : ScriptableObject
    {
        [TextArea] public string descripcion;

        public event Action<Vector2> Raised;

        public void Raise(Vector2 value) => Raised?.Invoke(value);

        private void OnEnable() => Raised = null;
    }
}
