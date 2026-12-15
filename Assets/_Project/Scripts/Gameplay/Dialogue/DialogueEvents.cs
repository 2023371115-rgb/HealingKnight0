using System;
using HealingKnight.Gameplay.Enemies;
using UnityEngine;

namespace HealingKnight.Gameplay.Dialogue
{
    /// <summary>
    /// Lo que usan los jefes para HABLAR. Una línea en el código del jefe en el momento justo:
    ///   DialogueEvents.Raise(health, "rodar");                    // el Bezoar empieza a rodar
    ///   DialogueEvents.Raise("homunculo", "fase2", transform, Seguir);  // conversación que pausa y luego sigue
    /// Qué se dice, cómo suena y si pausa el juego vive en los JSON (Dialogos/Resources/Dialogos). Si el evento no
    /// tiene conversación, no pasa nada (y 'onDone' se llama enseguida).
    /// La presentación, las fases por vida, la derrota y los diálogos reactivos (bomba, escudo, medicamento
    /// equivocado...) salen solos: no hay que llamarlos.
    /// </summary>
    public static class DialogueEvents
    {
        /// <summary>El cuadro de diálogo (lo registra la interfaz).</summary>
        public static event Action<SpokenLine> MobileComment;
        public static void SayOnHud(SpokenLine line) => MobileComment?.Invoke(line);
        public static IDialoguePresenter Presenter { get; set; }

        /// <summary>¿Hay un cuadro de diálogo abierto (el juego está en pausa por él)?</summary>
        public static bool IsBlocking => Presenter != null && Presenter.IsOpen;

        /// <summary>
        /// Hasta qué cuadro el caballero ignora los botones (el que cerró el cuadro de diálogo no debe hacerlo saltar
        /// ni disparar).
        /// </summary>
        public static int QuietInputUntilFrame { get; set; } = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Presenter = null;
            MobileComment = null;
            QuietInputUntilFrame = -1;
        }

        /// <summary>A un jefe le pasa algo: dice lo que tenga para ese evento (globo encima de él).</summary>
        public static bool Raise(EnemyHealth boss, string evento) => DialogueDirector.Ensure().RaiseForBoss(boss, evento, false, Vector2.zero);

        /// <summary>Igual, pero el globo se queda en un punto (donde estaba algo que ya se fue).</summary>
        public static bool Raise(EnemyHealth boss, string evento, Vector2 at) => DialogueDirector.Ensure().RaiseForBoss(boss, evento, true, at);

        /// <summary>Igual, pero el globo sigue a otra cosa (una cabeza de la cadena de rabia, por ejemplo).</summary>
        public static bool Raise(EnemyHealth boss, string evento, Transform follow) =>
            DialogueDirector.Ensure().RaiseForBoss(boss, evento, false, Vector2.zero, follow);

        /// <summary>Por el nombre del personaje (el Homúnculo, que maneja sus propias fases).</summary>
        public static bool Raise(string speaker, string evento, Transform anchor = null, Action onDone = null) =>
            DialogueDirector.Ensure().RaiseSpeaker(speaker, evento, anchor, false, Vector2.zero, onDone);

        /// <summary>Empieza una pelea con un personaje que no tiene EnemyData asociado (para los diálogos reactivos).</summary>
        public static void BeginFight(string speaker, EnemyHealth health, Transform anchor) =>
            DialogueDirector.Ensure().BeginFight(DialogueLibrary.Speaker(speaker), health, anchor, false);

        /// <summary>Desde ahora ese personaje habla con otra voz y otros retratos (el Homúnculo en cada fase).</summary>
        public static void SetLook(string speaker, string voiceId, string portraitId) => DialogueDirector.SetLook(speaker, voiceId, portraitId);

        /// <summary>Hace unos sonidos de la voz de un personaje, sin texto.</summary>
        public static void Babble(string voiceId, int count) => DialogueDirector.Ensure().Babble(DialogueLibrary.Voice(voiceId), count);
    }
}
