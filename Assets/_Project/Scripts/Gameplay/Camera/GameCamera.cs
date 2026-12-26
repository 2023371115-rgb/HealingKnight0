using HealingKnight.Gameplay.Movement;
using HealingKnight.Gameplay.Player;
using UnityEngine;
#if HK_CINEMACHINE
using Unity.Cinemachine;
#endif

namespace HealingKnight.Gameplay.CameraSystem
{
    /// <summary>
    /// Cámara de run and gun: sigue al jugador en X, mantiene una altura base y solo sube
    /// cuando el jugador trepa plataformas altas. Respeta los límites del nivel y de la arena activa.
    ///
    /// CON CINEMACHINE (paquete com.unity.cinemachine; lo arma "Regenerar proyecto base"): esta clase ya no mueve la
    /// cámara; mueve el "Objetivo de cámara" que sigue la CinemachineCamera (Hard Lock), y Cinemachine pone la cámara:
    ///  - CinemachineConfiner2D: la encierra en los límites del nivel (no se ve fuera del cuerpo),
    ///  - CinemachineImpulseSource + ImpulseListener: el temblor de los golpes y explosiones (Shake).
    /// El cerebro (CinemachineBrain) se actualiza a mano justo después (ManualUpdate) para que no haya tirones.
    /// En los niveles de vuelo (Override) la cámara se maneja directo como antes.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class GameCamera : MonoBehaviour
    {
        [SerializeField] private float followSmoothing = 6f;
        [Tooltip("Cuánto se adelanta la cámara hacia donde mira el jugador.")]
        [SerializeField] private float lookAhead = 1.5f;
        [Tooltip("Altura base de la cámara (centro de la pantalla).")]
        [SerializeField] private float fixedY = 2.5f;
        [Tooltip("La cámara sube si el jugador está más arriba que esto respecto a la altura base.")]
        [SerializeField] private float riseThreshold = 1.5f;
        [SerializeField] private float verticalSmoothing = 3f;

        private Camera cam;
        private float baseSize;
        private float shakeTimer;
        private float shakeStrength;

        /// <summary>
        /// Si algo maneja la cámara (vuelo con avance automático: FlightRoute), la cámara va justo donde diga
        /// y solo le agrega el temblor. null = sigue al jugador como siempre.
        /// </summary>
        public static System.Func<Vector2> Override;
        /// <summary>Giro de la cámara en grados mientras hay Override (el vuelo hacia arriba gira la cámara -90°).</summary>
        public static System.Func<float> RollOverride;

        /// <summary>
        /// Lo pide el surf del impulso (AxonSurf) mientras lo vas montando: ExtraLookAhead = cuánto más se adelanta la
        /// cámara (para ver venir los obstáculos) y HoldY = una altura fija donde se ven las 3 fibras (solo sube si
        /// saltas muy alto). 0 / null = normal.
        /// </summary>
        public static float ExtraLookAhead;
        public static float? HoldY;
        /// <summary>Medio alto de la vista mientras alguien lo pida (la carrera de la Médula se aleja para que quepan las 4 fibras). null = el de siempre.</summary>
        public static float? HoldSize;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { Override = null; RollOverride = null; ExtraLookAhead = 0f; HoldY = null; HoldSize = null; }

#if HK_CINEMACHINE
        private CinemachineBrain brain;
        private CinemachineCamera vcam;
        private CinemachineImpulseSource impulse;
        private Transform target;
#endif
        /// <summary>true si Cinemachine está manejando la cámara.</summary>
        public bool UsesCinemachine { get; private set; }

        private void Awake()
        {
            cam = GetComponent<Camera>();
            cam.orthographic = true;
            baseSize = cam.orthographicSize;
#if HK_CINEMACHINE
            brain = GetComponent<CinemachineBrain>();
            impulse = GetComponent<CinemachineImpulseSource>();
            vcam = FindAnyObjectByType<CinemachineCamera>();
            if (brain != null && vcam != null)
            {
                target = vcam.Follow;
                if (target == null)
                {
                    target = new GameObject("Objetivo de cámara").transform;
                    vcam.Follow = target;
                }
                target.position = transform.position;
                brain.UpdateMethod = CinemachineBrain.UpdateMethods.ManualUpdate;
                brain.BlendUpdateMethod = CinemachineBrain.BrainUpdateMethods.LateUpdate;
                LensSettings lens = vcam.Lens;
                lens.OrthographicSize = cam.orthographicSize;
                vcam.Lens = lens;
                UsesCinemachine = true;
            }
#endif
        }

        /// <summary>Acerca o aleja la vista poco a poco (solo si alguien pidió HoldSize o se está regresando a la normal).</summary>
        private void Zoom(float dt)
        {
            float goal = HoldSize ?? baseSize, now = cam.orthographicSize;
            if (baseSize <= 0f || Mathf.Abs(now - goal) < 0.001f) return;
            float size = Mathf.MoveTowards(Mathf.Lerp(now, goal, 1f - Mathf.Exp(-3f * dt)), goal, 0.05f * dt);
#if HK_CINEMACHINE
            if (UsesCinemachine)
            {
                LensSettings lens = vcam.Lens;
                lens.OrthographicSize = size;
                vcam.Lens = lens;
            }
#endif
            cam.orthographicSize = size;
        }

        /// <summary>Pone la cámara (o, con Cinemachine, su objetivo) en esa posición.</summary>
        private void Apply(Vector3 pos)
        {
#if HK_CINEMACHINE
            if (UsesCinemachine)
            {
                if (!brain.enabled) brain.enabled = true;
                target.position = pos;
                brain.ManualUpdate();
                return;
            }
#endif
            transform.position = pos;
        }

        /// <summary>Dónde está la cámara "sin temblor" (con Cinemachine, el objetivo).</summary>
        private Vector3 Current
        {
            get
            {
#if HK_CINEMACHINE
                if (UsesCinemachine) return target.position;
#endif
                return transform.position;
            }
        }

        private void LateUpdate()
        {
            if (Override != null)
            {
#if HK_CINEMACHINE
                if (UsesCinemachine && brain.enabled) brain.enabled = false;   // el vuelo maneja la cámara directo
#endif
                Vector2 forced = Override();
                Vector3 p = new Vector3(forced.x, forced.y, transform.position.z);
                if (shakeTimer > 0f)
                {
                    shakeTimer -= Time.deltaTime;
                    p += (Vector3)(Random.insideUnitCircle * shakeStrength);
                }
                transform.position = p;
                transform.rotation = Quaternion.Euler(0f, 0f, RollOverride != null ? RollOverride() : 0f);
                return;
            }
            transform.rotation = Quaternion.identity;   // (por si venía girada del vuelo)
            Zoom(Time.deltaTime);

            PlayerController player = PlayerController.Current;
            Vector3 now = Current;
            float targetX = now.x;
            float targetY = fixedY;
            if (player != null)
            {
                targetX = player.Position.x + player.Motor.Facing * (lookAhead + ExtraLookAhead);
                if (HoldY.HasValue)
                    targetY = Mathf.Max(HoldY.Value, player.Position.y - 2.2f);
                else if (player.Position.y > fixedY - 2.5f + riseThreshold)
                    targetY = player.Position.y + 2.5f - riseThreshold;
            }

            float halfWidth = cam.orthographicSize * cam.aspect;
            float min = WalkableArea.MinX + halfWidth;
            float max = WalkableArea.MaxX - halfWidth;
            targetX = min <= max ? Mathf.Clamp(targetX, min, max) : (WalkableArea.MinX + WalkableArea.MaxX) * 0.5f;

            float x = Mathf.Lerp(now.x, targetX, 1f - Mathf.Exp(-followSmoothing * Time.deltaTime));
            float y = Mathf.Lerp(now.y, targetY, 1f - Mathf.Exp(-verticalSmoothing * Time.deltaTime));
            Vector3 pos = new Vector3(x, y, transform.position.z);

            // Con Cinemachine el temblor lo pone el Impulse Listener; sin él, aquí mismo.
            if (shakeTimer > 0f && !UsesCinemachine)
            {
                shakeTimer -= Time.deltaTime;
                pos += (Vector3)(Random.insideUnitCircle * shakeStrength);
            }

            Apply(pos);
        }

        public void Shake(float strength = 0.15f, float duration = 0.15f)
        {
#if HK_CINEMACHINE
            if (UsesCinemachine && impulse != null && Override == null)
            {
                impulse.ImpulseDefinition.ImpulseDuration = Mathf.Max(0.1f, duration);
                impulse.GenerateImpulseWithVelocity((Vector3)(Random.insideUnitCircle.normalized * strength * 1.5f));
                return;
            }
#endif
            shakeStrength = strength;
            shakeTimer = duration;
        }

        /// <summary>Coloca la cámara de golpe (al cargar o reaparecer).</summary>
        public void SnapTo(float x)
        {
            Vector3 pos = new Vector3(x, fixedY, transform.position.z);
#if HK_CINEMACHINE
            if (UsesCinemachine)
            {
                target.position = pos;
                vcam.OnTargetObjectWarped(target, pos - transform.position);
                brain.ManualUpdate();
                return;
            }
#endif
            transform.position = pos;
        }
    }
}
