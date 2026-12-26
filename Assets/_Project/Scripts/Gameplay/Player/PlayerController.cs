using System;
using HealingKnight.Core.Combat2D;
using HealingKnight.Core.Damage;
using HealingKnight.Gameplay.Combat;
using HealingKnight.Gameplay.Movement;
using UnityEngine;
using HealingKnight.Gameplay.Level;

namespace HealingKnight.Gameplay.Player
{
    /// <summary>
    /// Cerebro de Healing Knight (controles de Cuphead): correr a velocidad constante, salto de altura fija,
    /// encogerse, apuntar en 8 direcciones, FIJAR (quieto apuntando a donde quieras), DASH, disparar,
    /// cuchillazo automático, bomba de medicamento (EX) y escudo burbuja. Cada habilidad vive en su componente.
    /// </summary>
    [RequireComponent(typeof(CharacterMotor2D), typeof(PlayerInputReader))]
    public class PlayerController : MonoBehaviour
    {
        public enum State { Normal, Hurt, Dead }

        [SerializeField] private PlayerConfig config;
        [Tooltip("El cuerpo que se encoge al presionar abajo (incluye brazo y escudo).")]
        [SerializeField] private Transform bodyVisual;

        private CharacterMotor2D motor;
        private PlayerInputReader input;
        private PlayerShooter shooter;
        private PlayerBombs bombs;
        private PlayerShield shield;
        private PlayerHealth health;
        private Hurtbox hurtbox;

        private State state = State.Normal;
        private float stateTimer;
        private bool crouching;
        private int airJumpsUsed;
        private float slowFallLeft;
        private bool slowFalling;
        private bool locked;
        private bool bounceAirborne;
        private float bounceTime;
        private float slowMultiplier = 1f;
        private float slowUntil;
        private Vector2 aim = Vector2.right;
        private Vector2 lastSafePosition;
        private Vector3 bodyVisualBaseScale = Vector3.one;
        private bool dashing;
        private float dashTimer;
        private float dashReadyAt;
        private int dashDir = 1;
        private int airDashesUsed;

        /// <summary>El jugador actual (el juego es para un jugador).</summary>
        public static PlayerController Current { get; private set; }
        public static event Action<PlayerController> Spawned;

        /// <summary>Al saltar. true = salto en el aire (para animación, sonido o partículas).</summary>
        public event Action<bool> Jumped;

        /// <summary>Al rebotar en un alvéolo inflado.</summary>
        public event Action Bounced;

        /// <summary>Al empezar un dash (sonido y rastro).</summary>
        public event Action Dashed;

        /// <summary>Al reaparecer (después de morir). El vuelo lo usa para regresar la pantalla al punto de guardado.</summary>
        public event Action<Vector2> Respawned;

        /// <summary>
        /// Modo NAVE (niveles de vuelo del sistema circulatorio). Mientras esté activo, ShipFlight mueve al jugador
        /// en 8 direcciones sin gravedad y aquí solo se dispara (siempre hacia adelante), se cambia de medicamento y se
        /// lanzan bombas. null o inactivo = el caballero de siempre.
        /// </summary>
        public HealingKnight.Gameplay.Flight.ShipFlight Flight { get; set; }
        public bool IsFlying => Flight != null && Flight.Active;

        public PlayerConfig Config => config;
        public CharacterMotor2D Motor => motor;
        public PlayerInputReader Input => input;
        public PlayerShooter Shooter => shooter;
        public PlayerBombs Bombs => bombs;
        public PlayerShield Shield => shield;
        public PlayerHealth Health => health;
        public State CurrentState => state;
        public bool IsCrouching => crouching;
        /// <summary>Haciendo dash (no dispara ni cae).</summary>
        public bool IsDashing => dashing;
        public bool DashReady => IsFlying ? Flight.DashReady : !dashing && CanDash(shield != null && shield.IsActive);

        /// <summary>
        /// Tamaño actual del caballero (1 = normal). Al presionar abajo se ENCOGE (lore: el nanocaballero cambia de tamaño)
        /// en vez de aplastarse; pasa suave de un tamaño al otro. El brazo, el escudo y el disparo se encogen con él.
        /// </summary>
        public float Size => size;
        private float size = 1f;

        /// <summary>Altura del hombro ahora mismo (de ahí salen las cápsulas).</summary>
        public float MuzzleHeight => config.muzzleHeight * size;
        /// <summary>Planeando con caída lenta.</summary>
        public bool IsSlowFalling => slowFalling;
        /// <summary>Fijado en su lugar (botón de Cuphead).</summary>
        public bool IsLocked => locked;

        /// <summary>¿Paralizado (aliento criotóxico)? No lee controles; la gravedad y las colisiones siguen.</summary>
        public bool IsParalyzed => paralyzedTimer > 0f && state != State.Dead;
        private float paralyzedTimer;

        /// <summary>
        /// Bloquea las acciones voluntarias (moverse, saltar, dash, disparar, escudo) unos segundos. No congela el
        /// Rigidbody: cae y choca normal. Devuelve false si no se puede (muerto, en la nave o ya paralizado).
        /// </summary>
        public bool Paralyze(float seconds)
        {
            if (state == State.Dead || IsFlying || seconds <= 0f || IsParalyzed) return false;
            EndDash();
            SetCrouch(false);
            shield?.SetWantsBlock(false);
            motor.SetHorizontalVelocity(0f);
            paralyzedTimer = seconds;
            return true;
        }

        /// <summary>Devuelve el control enseguida (terminó la parálisis o se fue el jefe que la causó).</summary>
        public void ReleaseParalysis() => paralyzedTimer = 0f;
        /// <summary>Segundos de caída lenta que quedan (0..slowFallDuration).</summary>
        public float SlowFallLeft => slowFallLeft;
        public Vector2 Aim => aim;
        public Vector2 Position => motor.Position;

        /// <summary>Colgado del hilo dental: el hilo maneja el movimiento (no corre ni salta normal).</summary>
        public bool Swinging { get; set; }
        /// <summary>Cargando algo (antígeno): va lento y no dispara ni lanza bombas.</summary>
        public bool Carrying { get; set; }
        /// <summary>Surfeando el impulso nervioso (AxonSurf): abajo cambia de fibra en vez de encogerte y no hay dash.</summary>
        public bool Surfing { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Current = null;
            Spawned = null;
        }

        private void Awake()
        {
            motor = GetComponent<CharacterMotor2D>();
            input = GetComponent<PlayerInputReader>();
            shooter = GetComponent<PlayerShooter>();
            bombs = GetComponent<PlayerBombs>();
            shield = GetComponent<PlayerShield>();
            health = GetComponent<PlayerHealth>();
            hurtbox = GetComponent<Hurtbox>();
            if (bodyVisual != null) bodyVisualBaseScale = bodyVisual.localScale;
            if (GetComponent<PlayerAudio>() == null) gameObject.AddComponent<PlayerAudio>(); // salto, daño, escudo, bombas, dash
            if (GetComponent<PlayerDashTrail>() == null) gameObject.AddComponent<PlayerDashTrail>();

            if (config == null) Debug.LogError("[PlayerController] Falta asignar PlayerConfig.", this);
        }

        private void OnEnable() => Current = this;

        private void OnDisable()
        {
            if (Current == this) Current = null;
        }

        private void Start()
        {
            lastSafePosition = motor.Position;
            // En Start todos los componentes del jugador ya hicieron su Awake.
            Spawned?.Invoke(this);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || config == null) return;

            // La caída lenta se decide cada cuadro en UpdateNormal; fuera de él la gravedad es normal.
            motor.FallGravityScale = 1f;
            motor.FallSpeedLimit = 0f;
            slowFalling = false;
            if (motor.IsGrounded) slowFallLeft = config.slowFallDuration;

            if (dashing && (state != State.Normal || Swinging)) EndDash();

            if (IsFlying)
            {
                // Nave: sin gravedad, sin caídas al vacío; el golpe no aturde (solo parpadea).
                if (state == State.Hurt)
                {
                    stateTimer -= dt;
                    if (stateTimer <= 0f) state = State.Normal;
                }
                Flight.Tick(dt);
                if (state != State.Dead) UpdateFlightAttack();
                UpdateSize(dt);
                return;
            }

            if (paralyzedTimer > 0f)
            {
                paralyzedTimer -= dt;   // con Time.deltaTime: la pausa también la detiene
                if (state == State.Normal)
                {
                    motor.SetHorizontalVelocity(0f);
                    UpdateSize(dt);
                    CheckFall();
                    return;
                }
            }

            switch (state)
            {
                case State.Normal: UpdateNormal(); break;
                case State.Hurt:
                    stateTimer -= dt;
                    if (stateTimer <= 0f) state = State.Normal;
                    break;
                case State.Dead:
                    motor.SetHorizontalVelocity(0f);
                    break;
            }

            UpdateSize(dt);
            CheckFall();
        }

        private void UpdateSize(float dt)
        {
            float target = IsFlying ? (Flight.Shrunk ? Flight.ShrinkFactor : 1f) : crouching ? config.crouchHeightFactor : 1f;
            size = Mathf.MoveTowards(size, target, config.shrinkSpeed * dt);
            if (bodyVisual != null) bodyVisual.localScale = bodyVisualBaseScale * size;
        }

        private void UpdateNormal()
        {
            Vector2 move = input.Move;
            bool shielding = shield != null && shield.IsActive;

            // Dash (Cuphead): recto, rápido y sin caer. En el suelo cuando quieras; en el aire uno por salto.
            if (motor.IsGrounded && !dashing) airDashesUsed = 0;
            if (dashing) { UpdateDash(); return; }
            if (input.DashPressed && CanDash(shielding)) { StartDash(move); return; }

            locked = input.LockHeld && !shielding;

            // Encogerse (abajo: solo en el suelo y sin fijar; fijado, abajo apunta en diagonal abajo).
            SetCrouch(motor.IsGrounded && move.y < -0.5f && !shielding && !locked && !Surfing);

            // Hacia dónde mira (surfeando, siempre hacia adelante: ← solo frena la tabla).
            if (Surfing) motor.SetFacing(1);
            else if (Mathf.Abs(move.x) > 0.3f) motor.SetFacing(move.x > 0f ? 1 : -1);

            // Correr: velocidad constante, sin inercia (como Metal Slug). Fijado no se mueve.
            float speed = crouching ? config.crouchSpeed : config.runSpeed;
            if (shielding) speed *= config.shieldMoveSpeedMultiplier;
            if (locked) speed = motor.IsGrounded ? 0f : config.lockedAirSpeed;
            if (Time.time < slowUntil) speed *= slowMultiplier;
            else slowMultiplier = 1f;
            if (Carrying) speed *= 0.6f;
            if (Swinging)
            {
                // Colgado del hilo: solo apunta y dispara (el hilo mueve al jugador).
                UpdateAimAndAttack(move);
                return;
            }
            float target = Mathf.Abs(move.x) > 0.3f ? Mathf.Sign(move.x) * speed : 0f;
            float vx = motor.IsGrounded ? target : Mathf.Lerp(motor.Velocity.x, target, config.airControl);
            motor.SetHorizontalVelocity(vx);

            // Rebote de alvéolo: mientras dura el vuelo no hay salto (ni normal ni en el aire).
            if (bounceAirborne && motor.IsGrounded && Time.time > bounceTime + 0.15f) bounceAirborne = false;

            // Salto de altura fija + doble salto en el aire.
            if (motor.IsGrounded && !bounceAirborne) airJumpsUsed = 0;
            if (input.JumpPressed && !shielding && !bounceAirborne)
            {
                if (motor.IsGrounded)
                {
                    SetCrouch(false);
                    motor.Jump(config.jumpHeight, config.timeToApex);
                    Jumped?.Invoke(false);
                }
                else if (airJumpsUsed < config.airJumps)
                {
                    airJumpsUsed++;
                    motor.Jump(config.airJumpHeight, config.airJumpTimeToApex);
                    Jumped?.Invoke(true);
                }
            }

            // Caída lenta: mantener saltar mientras caes (se recarga al pisar el suelo).
            if (!motor.IsGrounded && motor.Velocity.y < 0f && input.JumpHeld && !shielding && slowFallLeft > 0f)
            {
                slowFalling = true;
                slowFallLeft -= Time.deltaTime;
                motor.FallGravityScale = config.slowFallGravityScale;
                motor.FallSpeedLimit = config.slowFallMaxSpeed;
            }

            UpdateAimAndAttack(move);
        }
        private void UpdateAimAndAttack(Vector2 move)
        {
            bool shielding = shield != null && shield.IsActive;
            // Apuntar.
            //  - Mouse / stick derecho: libre en cualquier ángulo y miras hacia donde apuntas
            //    (puedes correr hacia atrás disparando).
            //  - Flechas / stick izq.: 8 direcciones como Cuphead (arriba, diagonal corriendo, abajo en el aire;
            //    con FIJAR te quedas quieto y apuntas a cualquiera de las 8, también diagonal abajo en el suelo).
            switch (input.AimSource)
            {
                case AimSource.Mouse:
                {
                    UnityEngine.Camera cam = UnityEngine.Camera.main;
                    Vector2 shoulder = Position + new Vector2(0f, MuzzleHeight);
                    if (cam != null)
                    {
                        Vector3 sp = input.PointerScreenPosition;
                        sp.z = -cam.transform.position.z;
                        aim = AimMath.Toward(shoulder, cam.ScreenToWorldPoint(sp), motor.Facing);
                    }
                    break;
                }
                case AimSource.Stick:
                    aim = input.AimStick;
                    break;
                default:
                    if (crouching) aim = new Vector2(motor.Facing, 0f);
                    else if (locked) aim = AimMath.ResolveLocked(move, motor.Facing, motor.IsGrounded);
                    // En la tabla las flechas son para frenar, acelerar y cambiar de fibra: los disparos van siempre al
                    // frente (antes, al frenar salían hacia atrás y al cambiar de fibra hacia arriba). Con FIJAR apuntas libre.
                    else if (Surfing) aim = Vector2.right;
                    else aim = AimMath.Resolve(move, motor.Facing, motor.IsGrounded);
                    break;
            }
            if (input.AimSource != AimSource.Directional && Mathf.Abs(aim.x) > 0.05f)
                motor.SetFacing(aim.x > 0f ? 1 : -1);

            // Medicamentos.
            if (shooter != null)
            {
                if (input.MedicationStep != 0) shooter.CycleMedication(input.MedicationStep);
                if (input.DirectMedicationIndex >= 0) shooter.SelectMedication(input.DirectMedicationIndex);
            }

            // Escudo.
            if (shield != null) shield.SetWantsBlock(input.ShieldHeld);

            if (shielding || Carrying) { if (motor.IsGrounded) lastSafePosition = motor.Position; return; }

            // Disparo (o cuchillazo automático si hay un enemigo pegado).
            if (shooter != null && (input.ShootPressed || input.ShootHeld))
            {
                shooter.TryAttack(aim, crouching, input.ShootPressed);

                // Disparar hacia abajo en el aire frena la caída (como un pequeño retroceso).
                if (!motor.IsGrounded && aim.y < -0.5f && !slowFalling)
                    motor.FallSpeedLimit = config.downShotMaxFallSpeed;
            }

            // Bomba de medicamento.
            if (bombs != null && input.BombPressed) bombs.TryThrow();

            if (motor.IsGrounded) lastSafePosition = motor.Position;
        }


        /// <summary>Disparo de la nave: siempre hacia adelante (como el avioncito de Cuphead).</summary>
        private void UpdateFlightAttack()
        {
            aim = Vector2.right;
            motor.SetFacing(1);
            bool shielding = shield != null && shield.IsActive;
            if (shooter != null)
            {
                if (input.MedicationStep != 0) shooter.CycleMedication(input.MedicationStep);
                if (input.DirectMedicationIndex >= 0) shooter.SelectMedication(input.DirectMedicationIndex);
            }
            if (shield != null) shield.SetWantsBlock(input.ShieldHeld);
            if (shielding || Flight.IsDashing) return;
            if (shooter != null && (input.ShootPressed || input.ShootHeld)) shooter.TryShoot(aim, false);
            if (bombs != null && input.BombPressed) bombs.TryThrow();
        }

        private bool CanDash(bool shielding)
        {
            if (shielding || Carrying || Swinging || Surfing || Time.time < dashReadyAt || config.dashDuration <= 0f) return false;
            return motor.IsGrounded || airDashesUsed < config.airDashes;
        }

        private void StartDash(Vector2 move)
        {
            dashing = true;
            dashTimer = config.dashDuration;
            dashDir = Mathf.Abs(move.x) > 0.3f ? (move.x > 0f ? 1 : -1) : motor.Facing;
            motor.SetFacing(dashDir);
            if (!motor.IsGrounded) airDashesUsed++;
            SetCrouch(false);
            locked = false;
            slowFalling = false;
            motor.SuspendGravity = true;
            motor.SetVelocity(new Vector2(dashDir * config.dashDistance / config.dashDuration, 0f));
            PracticeHistory.Used(Practice.Dash);
            Dashed?.Invoke();
        }

        private void UpdateDash()
        {
            dashTimer -= Time.deltaTime;
            motor.SetVelocity(new Vector2(dashDir * config.dashDistance / config.dashDuration, 0f));
            if (motor.IsGrounded) lastSafePosition = motor.Position;
            if (dashTimer <= 0f) EndDash();
        }

        private void EndDash()
        {
            if (!dashing) return;
            dashing = false;
            motor.SuspendGravity = false;
            dashReadyAt = Time.time + config.dashCooldown;
            // Como en Cuphead: al terminar se frena en seco (si sigues presionando, vuelve a correr).
            motor.SetVelocity(new Vector2(0f, Mathf.Min(0f, motor.Velocity.y)));
        }

        private void SetCrouch(bool value)
        {
            if (crouching == value) return;
            crouching = value;
            motor.SetColliderHeight(value ? config.standingColliderHeight * config.crouchHeightFactor : config.standingColliderHeight);
            if (hurtbox != null) hurtbox.SetHeightFactor(value ? config.crouchHeightFactor : 1f);
            // El dibujo se encoge poco a poco en UpdateSize.
        }

        private void CheckFall()
        {
            if (state == State.Dead || motor.Position.y > WalkableArea.KillY) return;

            // Caída al vacío: daño y regreso al último suelo seguro.
            DamageInfo info = DamageInfo.Create(config.fallDamage, DamageKind.Environment, Team.Neutral, motor.Position);
            info.blockable = false;
            health?.ApplyDamage(info);
            if (state != State.Dead) motor.Teleport(lastSafePosition + Vector2.up * 0.5f);
        }

        /// <summary>
        /// Rebote de alvéolo inflado: altura fija (siempre la misma, no depende de la caída ni del botón).
        /// El alvéolo bloquea el salto durante el rebote. Las haustras permiten usar el salto aéreo.
        /// </summary>
        public void Bounce(float height, float velocity, bool allowAirJump = false)
        {
            if (state == State.Dead) return;
            float horizontal = motor.Velocity.x;
            EndDash();
            SetCrouch(false);
            motor.Jump(height, 2f * height / velocity);
            bounceAirborne = !allowAirJump;
            if (allowAirJump)
            {
                // Una haustra cuenta como aterrizaje, incluso si el impulso ocurre en el mismo paso físico.
                airJumpsUsed = 0;
                airDashesUsed = 0;
                motor.SetHorizontalVelocity(horizontal);
            }
            bounceTime = Time.time;
            Bounced?.Invoke();
        }

        /// <summary>Frena al jugador un momento (mucosidad: 0.5 = mitad de velocidad).</summary>
        public void ApplySlow(float multiplier, float duration)
        {
            // Premio del riñón (DEPURACIÓN): lo que te alenta te dura la mitad.
            if (HealingKnight.Core.Flow.GameSession.Save != null && HealingKnight.Core.Flow.GameSession.Save.HasSecret("premio_depuracion"))
                duration *= 0.5f;
            if (Time.time >= slowUntil || multiplier < slowMultiplier) slowMultiplier = multiplier;
            slowUntil = Mathf.Max(slowUntil, Time.time + duration);
        }

        /// <summary>Lo llama PlayerHealth al recibir un golpe.</summary>
        public void OnHurt(float knockbackDirection, float knockbackForce)
        {
            if (state == State.Dead) return;
            if (IsFlying)
            {
                // En la nave el golpe solo empuja un poco hacia atrás (no te saca de control).
                state = State.Hurt;
                stateTimer = 0.12f;
                Flight.OnHurt(knockbackDirection);
                return;
            }
            EndDash();
            state = State.Hurt;
            stateTimer = config.hurtStunTime;
            SetCrouch(false);
            motor.SetVelocity(new Vector2(knockbackDirection * knockbackForce, Mathf.Min(4f, knockbackForce)));
        }

        public void OnDied()
        {
            paralyzedTimer = 0f;
            EndDash();
            state = State.Dead;
            SetCrouch(false);
            motor.SetHorizontalVelocity(0f);
            shield?.SetWantsBlock(false);
        }

        public void Respawn(Vector2 position)
        {
            PlayerAfflictions.ClearAll();   // nada de HUD oculto ni controles al revés al reaparecer
            paralyzedTimer = 0f;
            EndDash();
            Surfing = false;
            if (shooter != null) shooter.Carrier = Vector2.zero;
            motor.Teleport(position);
            motor.SetFacing(1);
            lastSafePosition = position;
            state = State.Normal;
            health?.ResetHealth();
            shield?.ResetEnergy();
            bombs?.Refill(); // como en Metal Slug: vida nueva, bombas completas
            Respawned?.Invoke(position);
        }
    }
}
