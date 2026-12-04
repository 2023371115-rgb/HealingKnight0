using HealingKnight.Gameplay.Movement;
using UnityEngine;

namespace HealingKnight.Gameplay.Player
{
    /// <summary>
    /// Anima al caballero por piezas (muñeco articulado), sin dibujos extra:
    ///  - Caminar: los muslos se balancean en sentido contrario y la rodilla se dobla cuando la pierna regresa;
    ///    el cuerpo baja un poquito en cada paso.
    ///  - Saltar (subiendo): pierna de enfrente recogida, la de atrás estirada hacia atrás.
    ///  - Caer: piernas un poco abiertas y rodillas flojas.
    ///  - Quieto: respira (el torso sube y baja muy poco).
    ///  - Dash: piernas abiertas como zancada larga y el torso inclinado hacia adelante.
    /// Los ángulos son en grados; positivo = hacia adelante (hacia donde mira).
    ///
    /// BLEND TREE: quieto, caminar, subir y caer se MEZCLAN con el Animator del caballero ("Caballero.controller",
    /// lo crea "Regenerar proyecto base"): un Blend Tree 2D con los parámetros "Velocidad" (rapidez horizontal) y
    /// "VelocidadY" (subiendo o cayendo). Cada clip del árbol solo pone el "peso" de su pose (pesoQuieto, pesoCaminar,
    /// pesoSubir, pesoCaer) y este script dibuja la mezcla de las cuatro poses según esos pesos, así las transiciones
    /// son suaves según la velocidad y la dirección. Sin Animator, los pesos se calculan aquí (igual que antes).
    /// </summary>
    public class PlayerRigAnimator : MonoBehaviour
    {
        [Header("Piezas (las arma PrefabSetup)")]
        [SerializeField] private Transform upper;      // torso + brazo (sube y baja al caminar)
        [SerializeField] private Transform backThigh;
        [SerializeField] private Transform backKnee;
        [SerializeField] private Transform frontThigh;
        [SerializeField] private Transform frontKnee;

        [Header("Caminar")]
        [Tooltip("Cuánto se abren las piernas al caminar.")]
        [SerializeField] private float strideAngle = 22f;
        [Tooltip("Cuánto se dobla la rodilla al regresar la pierna.")]
        [SerializeField] private float kneeBend = 40f;
        [Tooltip("Pasos por unidad recorrida (más = pasos más cortos y rápidos).")]
        [SerializeField] private float stepsPerUnit = 0.9f;
        [SerializeField] private float stepBob = 0.035f;

        [Header("Aire")]
        [SerializeField] private Vector2 jumpFront = new Vector2(35f, -70f);   // (muslo, rodilla)
        [SerializeField] private Vector2 jumpBack = new Vector2(-18f, -30f);
        [SerializeField] private Vector2 fallFront = new Vector2(14f, -22f);
        [SerializeField] private Vector2 fallBack = new Vector2(-12f, -14f);

        [Header("Dash")]
        [SerializeField] private Vector2 dashFront = new Vector2(48f, -55f);
        [SerializeField] private Vector2 dashBack = new Vector2(-52f, -18f);
        [Tooltip("Inclinación del torso hacia adelante durante el dash (grados).")]
        [SerializeField] private float dashLean = 16f;

        [Tooltip("Qué tan rápido pasa de una pose a otra.")]
        [SerializeField] private float blend = 16f;

        [Header("Pesos de pose (los anima el Blend Tree)")]
        [SerializeField] private float pesoQuieto = 1f;
        [SerializeField] private float pesoCaminar;
        [SerializeField] private float pesoSubir;
        [SerializeField] private float pesoCaer;

        public const string SpeedParam = "Velocidad";
        public const string VerticalParam = "VelocidadY";
        private static readonly int SpeedHash = Animator.StringToHash(SpeedParam);
        private static readonly int VerticalHash = Animator.StringToHash(VerticalParam);
        private Animator animator;

        private PlayerController controller;
        private CharacterMotor2D motor;
        private float phase;
        private float bt, bk, ft, fk, bob, lean;
        private Vector3 upperBase;

        private void Awake()
        {
            controller = GetComponent<PlayerController>();
            motor = GetComponent<CharacterMotor2D>();
            animator = GetComponent<Animator>();
            if (animator != null && animator.runtimeAnimatorController == null) animator = null;
            if (upper != null) upperBase = upper.localPosition;
        }

        private void Update()
        {
            if (animator == null || motor == null) return;
            // Los parámetros del Blend Tree, con amortiguado (dampTime) para que la mezcla cambie suave.
            Vector2 v = motor.Velocity;
            float vy = motor.IsGrounded ? 0f : Mathf.Clamp(v.y >= 0f ? Mathf.Max(v.y, 3f) : Mathf.Min(v.y, -3f), -6f, 6f);
            animator.SetFloat(SpeedHash, Mathf.Abs(v.x), 0.08f, Time.deltaTime);
            animator.SetFloat(VerticalHash, vy, 0.06f, Time.deltaTime);
        }

        /// <summary>Sin Animator: los pesos que daría el Blend Tree, calculados a mano.</summary>
        private void CodeWeights(Vector2 v)
        {
            pesoQuieto = pesoCaminar = pesoSubir = pesoCaer = 0f;
            if (!motor.IsGrounded)
            {
                if (v.y > 0.5f) pesoSubir = 1f; else pesoCaer = 1f;
            }
            else if (Mathf.Abs(v.x) > 0.3f) pesoCaminar = 1f;
            else pesoQuieto = 1f;
        }

        private void LateUpdate()
        {
            if (motor == null || frontThigh == null) return;
            float dt = Time.deltaTime;
            Vector2 v = motor.Velocity;

            float tBt, tBk, tFt, tFk, tBob, tLean = 0f;
            bool dead = controller != null && controller.Health != null && !controller.Health.IsAlive;

            if (dead)
            {
                tBt = tBk = tFt = tFk = 0f; tBob = 0f;
            }
            else if (controller != null && controller.IsFlying)
            {
                // Sentado en la nave: muslos hacia adelante y rodillas dobladas (las piernas quedan dentro del casco).
                tFt = 82f; tFk = -96f; tBt = 74f; tBk = -90f; tBob = 0f;
            }
            else if (controller != null && controller.IsDashing)
            {
                tFt = dashFront.x; tFk = dashFront.y; tBt = dashBack.x; tBk = dashBack.y; tBob = -0.04f;
                tLean = -dashLean;   // negativo = hacia adelante (el dibujo se voltea con el personaje)
            }
            else
            {
                // Mezcla de las cuatro poses con los pesos del Blend Tree (o calculados aquí si no hay Animator).
                if (animator == null) CodeWeights(v);
                float wI = Mathf.Max(0f, pesoQuieto), wW = Mathf.Max(0f, pesoCaminar), wR = Mathf.Max(0f, pesoSubir), wF = Mathf.Max(0f, pesoCaer);
                float total = wI + wW + wR + wF;
                if (total < 0.001f) { wI = 1f; total = 1f; }
                wI /= total; wW /= total; wR /= total; wF /= total;

                // Caminar: avanza el ciclo según la distancia recorrida (así los pies no "patinan").
                if (motor.IsGrounded && Mathf.Abs(v.x) > 0.05f) phase += Mathf.Abs(v.x) * dt * stepsPerUnit * Mathf.PI * 2f;
                else if (wW < 0.05f) phase = 0f;
                float s = Mathf.Sin(phase);
                float c = Mathf.Cos(phase);
                float breath = Mathf.Sin(Time.time * 2.2f) * 0.008f;   // respira

                tFt = wW * strideAngle * s + wR * jumpFront.x + wF * fallFront.x;
                tFk = wW * -kneeBend * Mathf.Max(0f, -c) + wR * jumpFront.y + wF * fallFront.y;   // la rodilla se dobla al regresar
                tBt = wW * -strideAngle * s + wR * jumpBack.x + wF * fallBack.x;
                tBk = wW * -kneeBend * Mathf.Max(0f, c) + wR * jumpBack.y + wF * fallBack.y;
                tBob = wW * -stepBob * Mathf.Abs(c) + wI * breath;                                    // baja cuando las piernas se cruzan
            }

            float k = 1f - Mathf.Exp(-blend * dt);
            bt = Mathf.Lerp(bt, tBt, k); bk = Mathf.Lerp(bk, tBk, k);
            ft = Mathf.Lerp(ft, tFt, k); fk = Mathf.Lerp(fk, tFk, k);
            bob = Mathf.Lerp(bob, tBob, k);
            lean = Mathf.Lerp(lean, tLean, 1f - Mathf.Exp(-blend * 1.5f * dt));

            backThigh.localRotation = Quaternion.Euler(0f, 0f, bt);
            frontThigh.localRotation = Quaternion.Euler(0f, 0f, ft);
            if (backKnee != null) backKnee.localRotation = Quaternion.Euler(0f, 0f, bk);
            if (frontKnee != null) frontKnee.localRotation = Quaternion.Euler(0f, 0f, fk);
            if (upper != null)
            {
                upper.localPosition = upperBase + new Vector3(0f, bob, 0f);
                upper.localRotation = Quaternion.Euler(0f, 0f, lean);
            }
        }
    }
}
