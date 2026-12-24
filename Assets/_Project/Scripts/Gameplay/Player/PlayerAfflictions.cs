using System;
using HealingKnight.Gameplay.Enemies.Rules;
using UnityEngine;

namespace HealingKnight.Gameplay.Player
{
    /// <summary>Efectos temporales que algunos enemigos le ponen a Knight.</summary>
    public enum Affliction
    {
        /// <summary>El HUD se esconde (herpes de la memoria).</summary>
        HudHidden,
        /// <summary>Izquierda y derecha al revés (herpes de la memoria).</summary>
        ControlsInverted,
        /// <summary>Lo que te cura te cura menos (dengue).</summary>
        ReducedRecovery,
        /// <summary>Toxina circulando: te frena (difteria).</summary>
        Toxin
    }

    /// <summary>
    /// EFECTOS TEMPORALES sobre Knight (HUD oculto, controles invertidos, recuperación reducida, toxina). Cada uno
    /// dura un tiempo y se acaba solo; además se quitan cuando muere el enemigo que los causó (Clear(fuente)) y todos
    /// al reaparecer Knight (ClearAll). El HUD, la lectura de controles y PlayerHealth leen de aquí.
    /// </summary>
    public static class PlayerAfflictions
    {
        private static AfflictionTimers<Affliction> timers = new AfflictionTimers<Affliction>();
        private static Runner runner;
        private static float recoveryScale = 1f;

        public static event Action<Affliction> Started;
        public static event Action<Affliction> Ended;

        public static bool ControlsInverted => timers.Active(Affliction.ControlsInverted);
        public static bool HudHidden => timers.Active(Affliction.HudHidden);
        public static bool Active(Affliction a) => timers.Active(a);
        public static float Remaining(Affliction a) => timers.Remaining(a);
        /// <summary>× lo que te curan mientras dure ReducedRecovery.</summary>
        public static float RecoveryScale => timers.Active(Affliction.ReducedRecovery) ? recoveryScale : 1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            timers = new AfflictionTimers<Affliction>();
            Hook();
            runner = null;
            recoveryScale = 1f;
            Started = null;
            Ended = null;
        }

        static PlayerAfflictions() => Hook();

        private static void Hook()
        {
            timers.Started += a => Started?.Invoke(a);
            timers.Ended += OnEnded;
        }

        private static void OnEnded(Affliction a)
        {
            if (a == Affliction.ReducedRecovery)
            {
                PlayerController p = PlayerController.Current;
                if (p != null && p.Health != null) p.Health.HealScale = 1f;
                recoveryScale = 1f;
            }
            Ended?.Invoke(a);
        }

        /// <summary>Aplica (o extiende) un efecto de esa fuente.</summary>
        public static void Apply(Affliction a, float seconds, object source)
        {
            if (seconds <= 0f) return;
            EnsureRunner();
            timers.Apply(a, seconds, source);
        }

        /// <summary>Recuperación reducida a 'scale' (0..1) por unos segundos.</summary>
        public static void ReduceRecovery(float scale, float seconds, object source)
        {
            recoveryScale = Mathf.Min(timers.Active(Affliction.ReducedRecovery) ? recoveryScale : 1f, Mathf.Clamp01(scale));
            Apply(Affliction.ReducedRecovery, seconds, source);
        }

        /// <summary>Quita lo que causó esa fuente (el enemigo murió o se fue).</summary>
        public static void Clear(object source)
        {
            if (source == null) return;
            timers.Clear(source);
        }

        /// <summary>Quita un efecto venga de quien venga (una intervención que lo corrige).</summary>
        public static void Clear(Affliction a) => timers.Clear(a);

        /// <summary>Quita todo (Knight reaparece o se cambia de escena).</summary>
        public static void ClearAll() => timers.ClearAll();

        public static void Tick(float dt)
        {
            timers.Tick(dt);
            if (!timers.Active(Affliction.ReducedRecovery)) return;
            PlayerController p = PlayerController.Current;
            if (p != null && p.Health != null) p.Health.HealScale = recoveryScale;
        }

        private static void EnsureRunner()
        {
            if (runner != null) return;
            var go = new GameObject("EfectosDelJugador");
            go.hideFlags = HideFlags.HideInHierarchy;
            runner = go.AddComponent<Runner>();
        }

        /// <summary>Avanza los efectos cada cuadro; si la escena se descarga, quita todo (nada se queda pegado).</summary>
        private sealed class Runner : MonoBehaviour
        {
            private void Update() => Tick(Time.deltaTime);

            private void OnDestroy()
            {
                if (runner == this) runner = null;
                ClearAll();
            }
        }
    }
}
