using System;
using System.Collections.Generic;
using UnityEngine;

namespace HealingKnight.Gameplay.Dialogue
{
    /// <summary>Una línea lista para mostrarse: ya con su personaje, voz, retrato, efecto y velocidad.</summary>
    public class SpokenLine
    {
        public string speakerId;
        public string name;
        public string subtitle;
        public Color color = Color.white;
        public VoiceProfile voice;
        /// <summary>Puede venir vacío: entonces solo hace 'sounds' sonidos (el cálculo gigante).</summary>
        public string text;
        public string emotion;
        public TextFx.Mode effect;
        /// <summary>Letras por segundo (ya con la velocidad elegida en opciones).</summary>
        public float speed = 30f;
        public int sounds;
        public Sprite portrait;
        /// <summary>Segundo dibujo para cuando habla (boca abierta). Opcional: Retratos/&lt;personaje&gt;_&lt;emoción&gt;_habla.</summary>
        public Sprite portraitTalk;
        public bool isNodo;
        /// <summary>Si el retrato es el dibujo del jefe en la pelea (y no un retrato hecho a propósito).</summary>
        public bool portraitFromBoss;
    }

    /// <summary>Una conversación en curso para el cuadro de diálogo (lo que pausa el juego).</summary>
    public class DialogueRun
    {
        public Conversation conversation;
        public readonly List<SpokenLine> lines = new List<SpokenLine>();
        public bool pause = true;
        public Action onDone;
        private bool finished;

        /// <summary>Lo llama el cuadro al cerrar (aunque se haya saltado). Solo una vez.</summary>
        public void Finish()
        {
            if (finished) return;
            finished = true;
            onDone?.Invoke();
        }
    }

    /// <summary>Quien dibuja el cuadro de diálogo (lo pone la interfaz: UI/DialogueBox).</summary>
    public interface IDialoguePresenter
    {
        bool IsOpen { get; }
        void Present(DialogueRun run);
    }
}
