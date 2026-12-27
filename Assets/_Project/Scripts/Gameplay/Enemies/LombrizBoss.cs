using HealingKnight.Gameplay.Audio;
using System.Collections.Generic;
using HealingKnight.Core.Damage;
using HealingKnight.Gameplay.Combat;
using HealingKnight.Gameplay.Level;
using HealingKnight.Gameplay.Hazards;
using HealingKnight.Gameplay.Movement;
using HealingKnight.Gameplay.Player;
using UnityEngine;
using HealingKnight.Gameplay.Dialogue;

namespace HealingKnight.Gameplay.Enemies
{
    /// <summary>
    /// Jefe lombriz en vista lateral (estilo jefe de Metal Slug).
    /// Ciclo: bajo tierra → aviso (montículo que tiembla) → ataque → expuesta → bajo tierra.
    /// Ataques:
    ///  - Embestida: sale de un lado y cruza la arena a ras de piso. Se esquiva SALTANDO (o con la burbuja).
    ///  - Arco: salta del suelo en un arco alto sobre ti y vuelve a entrar. Se esquiva corriendo.
    /// Solo recibe daño mientras la cabeza está fuera. Fases por vida: más rápida y, desde la fase 2, invoca parásitos.
    /// Huida: si 'fleeAtHealth01' > 0, al llegar a ese % de vida se escapa (Intestino delgado) en lugar de morir.
    /// La raíz del objeto ES la cabeza; el cuerpo son segmentos que siguen su rastro.
    /// El suelo es la Y donde se coloca al empezar.
    /// </summary>
    [RequireComponent(typeof(EnemyHealth))]
    public class LombrizBoss : MonoBehaviour, IBossPortrait
    {
        private Sprite portrait;
        /// <summary>Cara para la barra de vida y los diálogos: con el arte nuevo, su retrato.</summary>
        public Sprite Portrait => v2 ? (portrait != null ? portrait : portrait = Resources.Load<Sprite>("LombrizFinalV2/Retrato")) : null;
        private enum State { Intro, Underground, Telegraph, Moving, Exposed, Fleeing, Dead }
        private enum Attack { Lunge, Arc, TailSweep, Bite }

        private static readonly Attack[] EarlyPattern = { Attack.Lunge, Attack.Arc, Attack.Bite };
        private static readonly Attack[] MiddlePattern = { Attack.Lunge, Attack.TailSweep, Attack.Arc, Attack.Bite };
        private const float TailReach = 8.8f;
        private const float TailDuration = 0.72f;
        private const float BiteDuration = 0.44f;

        /// <summary>Carpeta de sus sonidos (Audio/Resources/SFX): tierra que se rompe y una garganta enorme. La usa también al huir (WormChase).</summary>
        public const string Bank = "Jefe_Lombriz";
        private BossSfx sfx;
        private int soundPhase = 1;

        [Header("Identidad")]
        [SerializeField] private string bossName = "LOMBRIZ";
        [SerializeField, TextArea] private string introMessage = "¡Un foco de infección! Elimínalo con Antiparasitario.";
        [SerializeField, TextArea] private string defeatMessage = "Foco eliminado.";

        [Header("Huida (0 = pelea hasta morir)")]
        [Range(0f, 0.95f)] [SerializeField] private float fleeAtHealth01 = 0f;
        [SerializeField, TextArea] private string fleeMessage = "NODO: ¡Escapa! Síguela.";

        [Header("Encuentro final")]
        [SerializeField] private bool redesignedEncounter;

        [Header("Cuerpo")]
        [Tooltip("Sprites de la cabeza (se voltean y giran con el movimiento).")]
        [SerializeField] private Transform visual;
        [SerializeField] private Transform segmentsRoot;
        [SerializeField] private Sprite segmentSprite;
        [SerializeField] private Color segmentColor = new Color(0.95f, 0.6f, 0.6f);
        [SerializeField] private int segmentCount = 12;
        [SerializeField] private float segmentSpacing = 0.5f;
        [SerializeField] private float headSize = 1.4f;
        [SerializeField] private float tailSize = 0.45f;
        [SerializeField] private SpriteRenderer moundRenderer;

        [Header("Ritmo")]
        [SerializeField] private float undergroundTime = 1.4f;
        [SerializeField] private float telegraphTime = 1.0f;
        [SerializeField] private float exposedTime = 1.6f;

        [Header("Embestida (se salta)")]
        [SerializeField] private float lungeSpeed = 9f;
        [Tooltip("Altura del centro de la cabeza sobre el piso durante la embestida.")]
        [SerializeField] private float lungeHeight = 0.5f;
        [Tooltip("En la embestida solo dañan la cabeza y estos primeros segmentos (la cola va pegada al piso).")]
        [SerializeField] private int lungeHarmfulSegments = 4;

        [Header("Arco (se esquiva corriendo)")]
        [SerializeField] private float arcWidth = 9.5f;
        [SerializeField] private float arcHeight = 6f;
        [SerializeField] private float arcDuration = 1.65f;

        [Header("Tamaño, ácido y taladros")]
        [Tooltip("Qué tan grande es (cabeza, anillos, montículos y golpes).")]
        [SerializeField] private float sizeScale = 1.3f;
        [Tooltip("Gotas de ácido que escupe al quedar asomada (más en cada fase).")]
        [SerializeField] private int acidDrops = 2;
        [SerializeField] private float acidDamage = 12f;
        [Tooltip("Bajo tierra, la cola asoma y dispara taladros (probabilidad por fase 1/2/3).")]
        [SerializeField] private Vector3 drillChance = new Vector3(0.3f, 0.6f, 0.85f);
        [SerializeField] private float drillDamage = 10f;

        [Header("Daño")]
        [SerializeField] private float contactDamage = 20f;
        [SerializeField] private float contactKnockback = 7f;

        [Header("Fases (por % de vida)")]
        [SerializeField] private float phase2At = 0.6f;
        [SerializeField] private float phase3At = 0.3f;

        [Header("Invocar (fase 2 en adelante)")]
        [SerializeField] private EnemyHealth minionPrefab;
        [SerializeField] private EnemyData minionData;
        [SerializeField] private int minionsPerSummon = 2;
        [SerializeField] private int maxMinionsAlive = 3;

        // Qué tan abajo se esconde (más grande = más hondo, para que no se asome).
        private float Below => -1.4f * sizeScale;

        private EnemyHealth health;
        private Hurtbox hurtbox;

        private State state = State.Intro;
        private Attack attack;
        private float timer;
        private float floorY;
        private float height;            // altura de la cabeza respecto al piso
        private float startX, endX;
        private int direction = 1;
        private float progress;          // 0..1 del recorrido; sigue un poco más para enterrar la cola
        private float pathDuration;
        private bool hitThisAttack, arcLanded;
        private int chainedLunges;
        private Vector2 lastHeadPosition;
        private int patternPhase, patternIndex;
        private bool chainNext;
        private float decoyX;
        private SpriteRenderer newHead, decoyMound;
        private LombrizSegmento[] segmentBodies;   // todo el cuerpo se puede golpear, no solo la cabeza
        private BoxCollider2D[] lomos;             // tablones de un solo sentido: te puedes subir encima
        private bool headExposed;
        private int riding = -1;                   // en qué anillo va parado el jugador (-1 = en ninguno)
        private int gateFrame = -1;
        private readonly List<Vector3> gateHits = new List<Vector3>();
        private Transform attackMarkers;
        private MassWave massWave;

        public bool BlocksMassWave => redesignedEncounter && attack == Attack.TailSweep &&
            (state == State.Telegraph || state == State.Moving);
        private Sprite[] headPoses, bodyPoses, moundPoses;

        // ---- Arte nuevo (Resources/LombrizFinalV2): cabeza animada, anillos que giran con el cuerpo y cola. ----
        [Header("Arte nuevo (LombrizFinalV2)")]
        [Tooltip("Giro fijo de la cabeza. El dibujo ya viene recortado (solo la cabeza), así que normalmente va en 0.")]
        [SerializeField] private float headTilt;
        private bool v2;
        private Sprite[] v2Idle, v2Bite, v2Acid, v2Tired, v2Death, v2Tail, v2Charge;
        private Sprite v2Ring, v2Scar, v2Weak, v2Gone;
        private float[] segSize;
        private float acidAnim, deathAge;
        private bool spatThisExposure;
        private bool cracking;   // la grieta animada hace el aviso: el montículo real ya no se dibuja (el señuelo sí)

        private readonly List<Vector2> trail = new List<Vector2>();
        private SpriteRenderer[] headRenderers;
        private Transform[] segments;
        private SpriteRenderer[] segmentRenderers;
        private readonly List<EnemyHealth> minions = new List<EnemyHealth>();
        private Vector3 visualBaseScale = Vector3.one;

        private int Phase
        {
            get
            {
                float h = health.Health01;
                if (h <= phase3At) return 3;
                if (h <= phase2At) return 2;
                return 1;
            }
        }

        private float SpeedMultiplier => Phase == 3 ? 1.5f : Phase == 2 ? 1.25f : 1f;
        private Vector2 Head => transform.position;

        private void Awake()
        {
            health = GetComponent<EnemyHealth>();
            // Un disparo puede tocar la cabeza y dos anillos a la vez: solo cuenta el primero.
            health.Accepts = FirstHitOfAttack;
            sfx = BossSfx.For(this, Bank);
            hurtbox = GetComponent<Hurtbox>();
            if (visual != null)
            {
                headRenderers = visual.GetComponentsInChildren<SpriteRenderer>(true);
                visualBaseScale = new Vector3(Mathf.Abs(visual.localScale.x), visual.localScale.y, visual.localScale.z) * sizeScale;
                visual.localScale = visualBaseScale;
            }
            else headRenderers = new SpriteRenderer[0];
            segmentSpacing *= sizeScale;
            BuildSegments();
        }

        private void OnEnable() => health.Died += OnDied;
        private void OnDisable() => health.Died -= OnDied;

        private void OnDestroy()
        {
            if (state != State.Dead) GameplayEvents.RaiseBossEnded();
            foreach (EnemyHealth m in minions)
                if (m != null) Destroy(m.gameObject);
        }

        private void Start()
        {
            floorY = transform.position.y;
            if (redesignedEncounter)
            {
                LoadRedesignedArt();
                massWave = FindAnyObjectByType<MassWave>();
            }
            health.HealthFloor01 = fleeAtHealth01;
            if (moundRenderer != null) moundRenderer.transform.localScale *= sizeScale;
            if (hurtbox != null && newHead == null)
            {
                Rect box = hurtbox.WorldRect;
                hurtbox.SetBox((box.center - (Vector2)transform.position) * sizeScale, box.size * sizeScale);
            }
            SetExposed(false);
            health.Invulnerable = true;   // enterrada: hasta que asome la cabeza o algún anillo (ver UpdateCuerpo)
            SetHeadPosition(transform.position.x, Below);
            if (moundRenderer != null) moundRenderer.enabled = false;

            GameplayEvents.RaiseBossStarted(bossName, health);
            if (!string.IsNullOrEmpty(introMessage)) GameplayEvents.RaiseMessage(introMessage);

            state = State.Intro;
            timer = 1.2f;
            sfx.Play("Entra");
        }

        // ---------------------------------------------------------------- ciclo

        private void Update()
        {
            if (state == State.Dead)
            {
                // Muerte con el arte nuevo: último rugido y se deshace desde la cola.
                if (v2) { deathAge += Time.deltaTime; UpdateRedesignedArt(); }
                return;
            }
            float dt = Time.deltaTime;
            // Dónde está parado el jugador ANTES de que el cuerpo se mueva, para llevarlo con él.
            riding = LomoDelJugador(out Vector2 lomoAntes);
            if (acidAnim > 0f)
            {
                acidAnim -= dt;
                // El ácido sale justo cuando abre la boca (cuadro 4 de la animación).
                if (!spatThisExposure && acidAnim <= 0.45f) SpitAcid();
            }

            if (fleeAtHealth01 > 0f && state != State.Fleeing && health.Health01 <= fleeAtHealth01 + 0.0001f)
                BeginFlee();
            else if (Phase > soundPhase) { soundPhase = Phase; sfx.Play("Enfurece", 1f, Phase == 3 ? 0.9f : 1f); }

            switch (state)
            {
                case State.Intro:
                case State.Underground:
                    timer -= dt;
                    if (timer <= 0f) BeginTelegraph();
                    break;

                case State.Telegraph:
                    timer -= dt;
                    UpdateMound(true);
                    if (redesignedEncounter && attack == Attack.TailSweep) UpdateSweepBody(0f, warning: true);
                    if (timer <= 0f) BeginMove();
                    break;

                case State.Moving:
                case State.Fleeing:
                    UpdateMove(dt);
                    break;

                case State.Exposed:
                    timer -= dt;
                    // Asomada y "aturdida": se balancea, momento para castigarla.
                    SetHeadPosition(transform.position.x, 0.9f * sizeScale + Mathf.Sin(Time.time * 6f) * 0.12f);
                    RecordTrail();
                    if (timer <= 0f) Burrow();
                    break;
            }

            if (!redesignedEncounter || attack != Attack.TailSweep || (state != State.Telegraph && state != State.Moving))
                UpdateSegments();
            if (newHead != null) UpdateRedesignedArt();
            UpdateCuerpo();

            // Si vas parado en su lomo, te lleva con él (sin tirones si el cuerpo se reacomoda de golpe).
            if (riding >= 0 && lomos[riding] != null && lomos[riding].gameObject.activeSelf)
            {
                PlayerController player = PlayerController.Current;
                Vector2 delta = (Vector2)lomos[riding].transform.position - lomoAntes;
                if (player != null && player.Motor != null && delta.sqrMagnitude < 0.36f)
                    player.Motor.Body.position += delta;
            }
        }

        private void BeginTelegraph()
        {
            PlayerController player = PlayerController.Current;
            float playerX = player != null ? player.Position.x : (WalkableArea.MinX + WalkableArea.MaxX) * 0.5f;

            float minX = WalkableArea.MinX + 0.6f;
            float maxX = WalkableArea.MaxX - 0.6f;

            if (redesignedEncounter)
            {
                ChooseFinalAttack();
                // El coletazo necesita dejar libre la ruta del suelo.
                if (attack == Attack.TailSweep && massWave != null && massWave.IsWaveRunning)
                {
                    patternIndex--;
                    timer = 0.18f;
                    return;
                }
            }
            else if (chainedLunges > 0)
            {
                attack = Attack.Lunge;
                chainedLunges--;
            }
            else
            {
                attack = Random.value < (Phase == 1 ? 0.6f : 0.5f) ? Attack.Lunge : Attack.Arc;
                if (attack == Attack.Lunge && Phase == 3) chainedLunges = 1; // en fase 3 encadena dos embestidas
            }

            if (attack == Attack.Lunge)
            {
                // Sale del lado contrario al jugador y cruza toda la arena.
                bool fromRight = playerX < (minX + maxX) * 0.5f;
                startX = fromRight ? maxX : minX;
                endX = fromRight ? minX : maxX;
                pathDuration = Mathf.Abs(endX - startX) / (lungeSpeed * SpeedMultiplier);
            }
            else if (attack == Attack.Arc)
            {
                // Salta en arco pasando justo por encima del jugador.
                int side = Random.value < 0.5f ? 1 : -1;
                startX = Mathf.Clamp(playerX - side * arcWidth * 0.5f, minX, maxX);
                endX = Mathf.Clamp(playerX + side * arcWidth * 0.5f, minX, maxX);
                if (Mathf.Abs(endX - startX) < 2f)
                    endX = Mathf.Clamp(startX + (startX < (minX + maxX) * 0.5f ? arcWidth : -arcWidth), minX, maxX);
                pathDuration = arcDuration / SpeedMultiplier;
            }

            else if (attack == Attack.TailSweep)
            {
                float middle = (minX + maxX) * 0.5f;
                startX = Mathf.Clamp(middle + (playerX < middle ? 3.2f : -3.2f), minX, maxX);
                endX = Mathf.Clamp(startX + (playerX < middle ? -TailReach : TailReach), minX, maxX);
                pathDuration = TailDuration;
            }
            else
            {
                startX = Mathf.Clamp(playerX, minX + 0.5f, maxX - 0.5f);
                endX = startX;
                float middle = (minX + maxX) * 0.5f;
                decoyX = startX < middle ? Mathf.Min(maxX, middle + 4.6f) : Mathf.Max(minX, middle - 4.6f);
                pathDuration = BiteDuration;
            }

            direction = endX >= startX ? 1 : -1;
            SetHeadPosition(startX, Below);
            Face(direction);
            trail.Clear();

            state = State.Telegraph;
            hitThisAttack = false;
            timer = redesignedEncounter
                ? attack == Attack.Bite ? 1.05f : attack == Attack.TailSweep ? 0.95f : 0.85f
                : telegraphTime / Mathf.Lerp(1f, SpeedMultiplier, 0.5f);
            sfx.Charge(attack == Attack.TailSweep ? "CargaCola" : "Tiembla", timer);   // la tierra cruje cada vez más fuerte hasta que sale

            // El piso se agrieta donde va a salir (la mordida, la embestida y el salto; si hay cuadros de la grieta).
            cracking = attack != Attack.TailSweep && WormArt.Crack(new Vector2(startX, floorY), 2.2f * sizeScale, timer, timer + 1f);

            if (!redesignedEncounter) return;
            if (attack == Attack.TailSweep)
            {
                SetHeadPosition(startX, 0.65f);
                Face(-direction);
                if (visual != null) visual.localRotation = Quaternion.Euler(0f, 0f, direction * -18f);
            }
            else if (visual != null) visual.localRotation = Quaternion.identity;
            BuildAttackMarkers();
        }

        private void BeginMove()
        {
            ClearWarnings();
            state = State.Moving;
            if (attack == Attack.Lunge) DialogueEvents.Raise(health, "embestida");
            sfx.Play(attack switch
            {
                Attack.TailSweep => "Coletazo",
                Attack.Bite => "Muerde",
                Attack.Arc => "Salta",
                _ => "Embiste"
            }, new Vector2(startX, floorY));
            progress = 0f;
            hitThisAttack = false;
            arcLanded = false;
            // El salto del leviatán: retumba al salir.
            if (attack == Attack.Arc) Shake(0.25f * sizeScale, 0.3f);
            // Revienta el piso al salir.
            if (attack != Attack.TailSweep) WormArt.Burst(new Vector2(startX, floorY), 2.4f * sizeScale);
        }

        private static void Shake(float strength, float duration)
        {
            Camera cam = Camera.main;
            if (cam != null && cam.TryGetComponent(out HealingKnight.Gameplay.CameraSystem.GameCamera gameCamera)) gameCamera.Shake(strength, duration);
        }

        private void UpdateMove(float dt)
        {
            if (redesignedEncounter && state == State.Moving)
            {
                if (attack == Attack.TailSweep) { UpdateTailSweep(dt); return; }
                if (attack == Attack.Bite) { UpdateBite(dt); return; }
            }
            bool flat = attack == Attack.Lunge || state == State.Fleeing;

            // Avanza más allá de 1 para que la cola termine de entrar al suelo.
            float speed = Mathf.Max(1f, Mathf.Abs(endX - startX) / Mathf.Max(0.01f, pathDuration));
            float extra = segmentCount * segmentSpacing / speed / Mathf.Max(0.01f, pathDuration);
            progress += dt / Mathf.Max(0.01f, pathDuration);

            float t = progress;
            float x = Mathf.LerpUnclamped(startX, endX, t);
            float peak = flat ? lungeHeight : arcHeight;
            float h;
            if (t > 1f) h = Below - (t - 1f) * 3f;
            else if (flat)
            {
                // Sale rápido, cruza a ras de piso y se vuelve a meter al final.
                float rise = Mathf.Clamp01(Mathf.Min(t, 1f - t) / 0.1f);
                h = Mathf.Lerp(Below, peak, Mathf.Sin(rise * Mathf.PI * 0.5f)) + Mathf.Sin(Time.time * 10f) * 0.06f;
            }
            else h = (peak - Below) * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t)) + Below;

            if (state != State.Fleeing) x = Mathf.Clamp(x, WalkableArea.MinX - 3f, WalkableArea.MaxX + 3f);

            SetHeadPosition(x, h);
            RecordTrail();
            if (flat && t < 1f) sfx.Hold("Arrastra", 0.75f, SpeedMultiplier);
            // ...y al volver a clavarse en el piso, otro golpe fuerte.
            if (!arcLanded && attack == Attack.Arc && state == State.Moving && t >= 1f)
            {
                arcLanded = true;
                sfx.Play("Clava", new Vector2(x, floorY));
                Shake(0.4f * sizeScale, 0.4f);
                Effects.ParticleFX.Hit(new Vector2(x, floorY), new Color(0.85f, 0.55f, 0.45f));
                WormArt.Pop("Impacto", new Vector2(x, floorY), 2.4f * sizeScale, 0.5f, 26, 0.6f);
            }

            SetExposed(h > -0.2f && state == State.Moving);
            if (state == State.Moving && !hitThisAttack) TryHitPlayer(flat);

            if (progress >= 1f + extra)
            {
                if (state == State.Fleeing)
                {
                    FinishFlee();
                    return;
                }

                if (redesignedEncounter)
                {
                    CompleteFinalAttack();
                    return;
                }

                if (attack == Attack.Lunge && chainedLunges == 0) EmergeExposed();
                else
                {
                    if (attack == Attack.Arc && Phase >= 2) SummonMinions();
                    Burrow();
                }
            }
        }

        private void ChooseFinalAttack()
        {
            int phase = Phase;
            if (patternPhase != phase)
            {
                patternPhase = phase;
                patternIndex = 0;
            }

            if (phase == 3)
            {
                // Dos secuencias cortas. La apertura llega después de esquivar el segundo ataque.
                int step = patternIndex++ % 4;
                attack = step switch
                {
                    0 => Attack.Lunge,
                    1 => Attack.TailSweep,
                    2 => Attack.Arc,
                    _ => Attack.Bite
                };
                chainNext = step % 2 == 0;
                return;
            }

            Attack[] pattern = phase == 1 ? EarlyPattern : MiddlePattern;
            attack = pattern[patternIndex++ % pattern.Length];
            chainNext = false;
        }

        private void CompleteFinalAttack()
        {
            if (chainNext)
            {
                Burrow();
                timer = 0.42f;
                return;
            }

            // El arco del encuentro final conserva los parásitos, con el límite original.
            if (attack == Attack.Arc && Phase >= 2) SummonMinions();
            EmergeExposed();
        }

        private void UpdateTailSweep(float dt)
        {
            progress += dt / pathDuration;
            float k = Mathf.Clamp01(progress);
            UpdateSweepBody(Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(k / 0.75f)), warning: false);
            if (k >= 1f)
            {
                // La cabeza, no la punta de la cola, queda vulnerable.
                endX = startX;
                CompleteFinalAttack();
                UpdateSegments();
            }
        }

        private void UpdateSweepBody(float extension, bool warning)
        {
            PlayerController player = PlayerController.Current;
            Hurtbox target = player != null && player.Health.IsAlive ? player.GetComponent<Hurtbox>() : null;
            SetExposed(false);
            if (newHead == null)
                foreach (SpriteRenderer renderer in headRenderers) renderer.enabled = true;

            float reach = Mathf.Abs(endX - startX);
            for (int i = 0; i < segments.Length; i++)
            {
                float u = (i + 1f) / segments.Length;
                float spread = Mathf.Lerp(2.15f, reach, extension);
                float curl = (1f - extension) * Mathf.Sin(u * Mathf.PI) * 0.7f;
                float x = startX + direction * (spread * u + curl);
                float y = floorY + 0.66f + 2.75f * Mathf.Pow(Mathf.Sin(u * Mathf.PI * 0.5f), 0.60f) + (1f - extension) * u * 0.72f;
                segments[i].position = new Vector3(x, y, transform.position.z);
                segmentRenderers[i].enabled = true;
                if (!warning && !hitThisAttack && target != null && u >= 0.33f)
                    CheckHit(target, segments[i].position, Mathf.Max(0.34f, segSize[i] * 0.48f));
            }
        }

        private void UpdateBite(float dt)
        {
            progress += dt / pathDuration;
            float k = Mathf.Clamp01(progress);
            float rise = Mathf.Clamp01(k / 0.52f);
            float press = Mathf.InverseLerp(0.67f, 1f, k);
            float h = Mathf.Lerp(Mathf.Lerp(Below, 3.7f, rise), 0.72f, press);
            SetHeadPosition(startX, h);
            RecordTrail();
            if (!hitThisAttack && h > -0.2f)
            {
                PlayerController player = PlayerController.Current;
                Hurtbox target = player != null && player.Health.IsAlive ? player.GetComponent<Hurtbox>() : null;
                if (target != null) CheckHit(target, Head, headSize * sizeScale * 0.6f);
            }
            if (k >= 1f) CompleteFinalAttack();
        }

        private void BuildAttackMarkers()
        {
            if (attack == Attack.Bite) return;
            attackMarkers = new GameObject("Trayectoria de la lombriz").transform;
            attackMarkers.SetParent(transform, true);
            attackMarkers.position = Vector3.zero;
            if (attack == Attack.Arc)
            {
                for (int i = 0; i < 9; i++)
                {
                    float k = (i + 0.5f) / 9f;
                    float y = floorY + Mathf.Max(0.18f, (arcHeight - Below) * Mathf.Sin(k * Mathf.PI) + Below);
                    CodeSprites.Add(attackMarkers, CodeSprites.Circle, new Color(1f, 0.62f, 0.28f, 0.64f), 24,
                        new Vector2(Mathf.Lerp(startX, endX, k), y), new Vector2(0.29f, 0.29f));
                }
                return;
            }

            float bandY = floorY + (attack == Attack.TailSweep ? 3.25f : 0.22f);
            Color color = attack == Attack.TailSweep ? new Color(1f, 0.4f, 0.65f, 0.48f) : new Color(1f, 0.63f, 0.23f, 0.55f);
            float markedStart = attack == Attack.TailSweep ? Mathf.Lerp(startX, endX, 0.3f) : startX;
            float width = Mathf.Abs(endX - markedStart);
            CodeSprites.Add(attackMarkers, CodeSprites.Square, color, 23,
                new Vector2((markedStart + endX) * 0.5f, bandY), new Vector2(width, 0.14f));
            for (int i = 1; i <= 3; i++)
                CodeSprites.Add(attackMarkers, CodeSprites.Circle, color, 24,
                    new Vector2(Mathf.Lerp(markedStart, endX, i / 4f), bandY), new Vector2(0.26f, 0.26f));
        }

        private void ClearWarnings()
        {
            UpdateMound(false);
            if (attackMarkers == null) return;
            Destroy(attackMarkers.gameObject);
            attackMarkers = null;
        }

        private void EmergeExposed()
        {
            state = State.Exposed;
            timer = redesignedEncounter && (attack == Attack.Bite || attack == Attack.TailSweep) ? exposedTime + 0.35f : exposedTime;
            sfx.Play("Cansada", 0.9f);
            SetHeadPosition(Mathf.Clamp(endX, WalkableArea.MinX + 0.6f, WalkableArea.MaxX - 0.6f), 0.9f * sizeScale);
            Face(-direction);
            if (visual != null) visual.localRotation = Quaternion.identity;
            trail.Clear();
            SetExposed(true);
            // Asomada, te escupe ácido (más gotas en cada fase): castigarla tiene su riesgo.
            spatThisExposure = false;
            if (acidDrops > 0) acidAnim = 0.9f;
        }

        private void SpitAcid()
        {
            spatThisExposure = true;
            if (state != State.Exposed || PlayerController.Current == null) return;
            WormShot.SpitAt(Head + Vector2.up * (headSize * sizeScale * 0.3f), acidDrops + Phase - 1, acidDamage, floorY);
        }

        private void Burrow()
        {
            acidAnim = 0f;
            // Donde se mete queda un hoyo un rato.
            if (v2) WormArt.Pop("Hoyo", new Vector2(transform.position.x, floorY - 0.15f), 2.2f * sizeScale, 2.2f, 15);
            SetExposed(false);
            sfx.Play("Entierra", new Vector2(transform.position.x, floorY), 0.85f);
            SetHeadPosition(transform.position.x, Below);
            state = State.Underground;
            timer = undergroundTime / SpeedMultiplier;
            // Bajo tierra, la cola asoma cerca de ti y dispara taladros (más seguido en cada fase).
            PlayerController player = PlayerController.Current;
            float chance = Phase == 3 ? drillChance.z : Phase == 2 ? drillChance.y : drillChance.x;
            if (player != null && player.Health.IsAlive && Random.value < chance)
            {
                float side = Random.value < 0.5f ? -1f : 1f;
                float x = Mathf.Clamp(player.Position.x + side * Random.Range(2.5f, 4.5f), WalkableArea.MinX + 1f, WalkableArea.MaxX - 1f);
                WormShot.TailVolley(x, floorY, Phase + 2, drillDamage);
                timer += 1.1f;
            }
        }

        private void SetHeadPosition(float x, float h)
        {
            height = h;
            Vector2 previous = lastHeadPosition;
            transform.position = new Vector3(x, floorY + h, transform.position.z);
            lastHeadPosition = transform.position;

            // La cabeza mira hacia donde se mueve (sube y baja en el arco).
            if (visual != null && (state == State.Moving || state == State.Fleeing) &&
                (!redesignedEncounter || attack == Attack.Arc || attack == Attack.Lunge))
            {
                Vector2 delta = lastHeadPosition - previous;
                if (delta.sqrMagnitude > 0.0001f)
                {
                    float angle = Mathf.Atan2(delta.y, Mathf.Abs(delta.x)) * Mathf.Rad2Deg;
                    visual.localRotation = Quaternion.Euler(0f, 0f, angle * direction);
                }
            }
        }

        private void Face(int dir)
        {
            if (visual == null || dir == 0) return;
            visual.localScale = new Vector3(visualBaseScale.x * dir, visualBaseScale.y, visualBaseScale.z);
        }

        // ---------------------------------------------------------------- daño

        private void TryHitPlayer(bool flat)
        {
            PlayerController player = PlayerController.Current;
            if (player == null || !player.Health.IsAlive) return;

            Hurtbox target = player.GetComponent<Hurtbox>();
            if (target == null) return;

            if (height > -0.3f && CheckHit(target, Head, headSize * sizeScale * 0.45f)) return;

            int harmful = flat ? Mathf.Min(lungeHarmfulSegments, segments.Length) : segments.Length;
            for (int i = 0; i < harmful; i++)
            {
                if (!segmentRenderers[i].enabled) continue;
                // El anillo en el que vas parado no te lastima: si no, no habría forma de subirse.
                if (i == riding || i == riding - 1 || i == riding + 1) continue;
                Vector2 p = segments[i].position;
                if (p.y < floorY - 0.3f) continue;
                if (CheckHit(target, p, segSize[i] * 0.45f)) return;
            }
        }

        private bool CheckHit(Hurtbox target, Vector2 center, float radius)
        {
            if (!target.OverlapsCircle(center, radius)) return false;

            DamageInfo info = DamageInfo.Create(contactDamage, DamageKind.Contact, Team.Enemy, center);
            info.knockback = contactKnockback;
            if (target.Damageable.ApplyDamage(info).outcome == HitOutcome.Damaged) sfx.Play("Golpea", target.Center);
            hitThisAttack = true;
            return true;
        }

        /// <summary>Solo la CABEZA. Que se le pueda pegar o no lo decide UpdateCuerpo (cualquier parte afuera vale).</summary>
        private void SetExposed(bool exposed)
        {
            headExposed = exposed;
            if (hurtbox != null && hurtbox.enabled != exposed) hurtbox.enabled = exposed;
        }

        // ---------------------------------------------------------------- huida y muerte

        private void BeginFlee()
        {
            state = State.Fleeing;
            sfx.CancelAll();
            sfx.Play("Huye");
            SetExposed(false);
            ClearWarnings();
            if (!string.IsNullOrEmpty(fleeMessage)) GameplayEvents.RaiseMessage(fleeMessage);

            // Se escapa por la derecha (hacia el siguiente tramo del intestino).
            attack = Attack.Lunge;
            startX = transform.position.x;
            endX = WalkableArea.MaxX + 6f;
            direction = 1;
            Face(1);
            pathDuration = Mathf.Abs(endX - startX) / (lungeSpeed * 1.4f);
            progress = 0.15f;
        }

        private void FinishFlee()
        {
            state = State.Dead;
            foreach (EnemyHealth m in minions)
                if (m != null) Destroy(m.gameObject);
            minions.Clear();
            health.Retreat();
            GameplayEvents.RaiseBossEnded();
            Destroy(gameObject, 0.1f);
        }

        private void OnDied(EnemyHealth _)
        {
            state = State.Dead;
            ClearWarnings();
            if (newHead != null) UpdateRedesignedArt();
            foreach (EnemyHealth m in minions)
                if (m != null) Destroy(m.gameObject);
            minions.Clear();
            GameplayEvents.RaiseBossEnded();
            if (!string.IsNullOrEmpty(defeatMessage)) GameplayEvents.RaiseMessage(defeatMessage);
        }

        // ---------------------------------------------------------------- invocar

        private void SummonMinions()
        {
            if (minionPrefab == null) return;
            minions.RemoveAll(m => m == null || !m.IsAlive);
            DialogueEvents.Raise(health, "invoca");
            sfx.Play("Llama", 0.8f);

            int toSpawn = Mathf.Min(minionsPerSummon, maxMinionsAlive - minions.Count);
            for (int i = 0; i < toSpawn; i++)
            {
                float x = Mathf.Clamp(transform.position.x + Random.Range(-1.5f, 1.5f), WalkableArea.MinX + 0.5f, WalkableArea.MaxX - 0.5f);
                EnemyHealth m = Instantiate(minionPrefab, new Vector3(x, floorY + 0.3f, 0f), Quaternion.identity);
                if (minionData != null)
                {
                    m.Configure(minionData, null);
                    EnemyBrain brain = m.GetComponent<EnemyBrain>();
                    if (brain != null) brain.Configure(minionData);
                }
                minions.Add(m);
            }
        }

        // ---------------------------------------------------------------- cuerpo y aviso

        private void BuildSegments()
        {
            if (segmentsRoot == null)
            {
                segmentsRoot = new GameObject("Segments").transform;
                segmentsRoot.SetParent(transform, false);
            }

            segments = new Transform[segmentCount];
            segmentRenderers = new SpriteRenderer[segmentCount];
            segmentBodies = new LombrizSegmento[segmentCount];
            lomos = new BoxCollider2D[segmentCount];
            segSize = new float[segmentCount];
            for (int i = 0; i < segmentCount; i++)
            {
                var go = new GameObject("Segment_" + i);
                go.transform.SetParent(segmentsRoot, false);
                float k = segmentCount > 1 ? (float)i / (segmentCount - 1) : 0f;
                float size = Mathf.Lerp(headSize * 0.85f, tailSize, k) * sizeScale;
                segSize[i] = size;
                go.transform.localScale = new Vector3(size, size, 1f);

                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = segmentSprite;
                // Anillos alternados para que se lea como lombriz.
                sr.color = i % 2 == 0 ? segmentColor : Color.Lerp(segmentColor, Color.black, 0.12f);
                sr.sortingOrder = -1 - i;
                sr.enabled = false;

                segments[i] = go.transform;
                segmentRenderers[i] = sr;

                // Todo el cuerpo se puede golpear: cada anillo manda el daño a la misma vida del jefe.
                var cuerpo = go.AddComponent<LombrizSegmento>();
                cuerpo.Init(health);
                cuerpo.Resize(size);
                segmentBodies[i] = cuerpo;

                // Tablón de un solo sentido sobre el anillo: te puedes subir a su lomo (como en la Tenia).
                var lomo = new GameObject("Lomo " + i) { layer = PhysicsLayers.Ground };
                lomo.transform.SetParent(transform, false);
                var tabla = lomo.AddComponent<BoxCollider2D>();
                tabla.usedByEffector = true;
                var efecto = lomo.AddComponent<PlatformEffector2D>();
                efecto.useOneWay = true;
                efecto.surfaceArc = 150f;
                lomo.AddComponent<ShotPassThrough>();   // te paras encima, pero los disparos lo atraviesan
                lomo.SetActive(false);
                lomos[i] = tabla;
            }
        }

        /// <summary>Un disparo puede tocar la cabeza y varios anillos el mismo cuadro: solo cuenta el primero.</summary>
        private bool FirstHitOfAttack(DamageInfo hit)
        {
            if (hit.sourceTeam != Team.Player) return true;
            if (gateFrame != Time.frameCount) { gateFrame = Time.frameCount; gateHits.Clear(); }
            var key = new Vector3(hit.sourcePosition.x, hit.sourcePosition.y, (int)hit.kind + (hit.fromBomb ? 100 : 0));
            for (int i = 0; i < gateHits.Count; i++)
                if ((gateHits[i] - key).sqrMagnitude < 0.000001f) return false;
            gateHits.Add(key);
            return true;
        }

        /// <summary>
        /// Prende las zonas golpeables y los tablones de los anillos que están fuera de la tierra.
        /// Te puedes subir cuando está asomada, cuando sale en arco y en la EMBESTIDA (ahí su lomo cruza la arena
        /// a ras de piso: los anillos de atrás no lastiman, así que son el tren al que te subes). En el latigazo
        /// de cola no, que va demasiado rápido.
        /// </summary>
        private void UpdateCuerpo()
        {
            if (segments == null || segmentBodies == null) { health.Invulnerable = !headExposed; return; }
            bool quieta = state == State.Exposed;
            bool cruzando = state == State.Moving && (attack == Attack.Arc || attack == Attack.Lunge);
            bool embiste = state == State.Moving && attack == Attack.Lunge;
            bool algoFuera = false;

            for (int i = 0; i < segments.Length; i++)
            {
                Vector2 p = segments[i].position;
                bool fuera = segmentRenderers[i].enabled && p.y > floorY - 0.25f && state != State.Dead;
                algoFuera |= fuera;

                LombrizSegmento cuerpo = segmentBodies[i];
                if (cuerpo != null && cuerpo.Box != null && cuerpo.Box.enabled != fuera) cuerpo.Box.enabled = fuera;

                BoxCollider2D lomo = lomos[i];
                if (lomo == null) continue;
                Vector2 adelante = i == 0 ? Head : (Vector2)segments[i - 1].position;
                Vector2 d = adelante - p;
                // Solo donde el lomo va más o menos plano: en una subida vertical no hay dónde pararse.
                bool plano = d.sqrMagnitude > 1e-5f && Mathf.Abs(d.normalized.y) < 0.6f;
                // En la embestida solo los anillos que NO lastiman (los de adelante te arrollan).
                bool seguro = !embiste || i >= lungeHarmfulSegments;
                bool prendido = fuera && plano && seguro && (quieta || cruzando);
                if (lomo.gameObject.activeSelf != prendido) lomo.gameObject.SetActive(prendido);
                if (!prendido) continue;
                lomo.size = new Vector2(segSize[i] * 0.8f, 0.25f);
                lomo.transform.SetPositionAndRotation(p + Vector2.up * (segSize[i] * 0.45f), Quaternion.identity);
            }

            // Se le puede pegar mientras cualquier parte esté afuera (antes solo contaba la cabeza).
            health.Invulnerable = !(headExposed || algoFuera);
        }

        /// <summary>¿En qué anillo va parado el jugador? (y dónde estaba ese lomo antes de moverse este cuadro).</summary>
        private int LomoDelJugador(out Vector2 donde)
        {
            donde = default;
            if (lomos == null) return -1;
            PlayerController player = PlayerController.Current;
            if (player == null || player.Motor == null || player.Motor.Velocity.y > 0.5f) return -1;
            Vector2 pies = player.Position;
            for (int i = 0; i < lomos.Length; i++)
            {
                BoxCollider2D lomo = lomos[i];
                if (lomo == null || !lomo.gameObject.activeSelf) continue;
                Vector2 arriba = lomo.transform.position;
                float dy = pies.y - arriba.y;
                if (Mathf.Abs(pies.x - arriba.x) <= lomo.size.x * 0.5f + 0.1f && dy > -0.3f && dy < 0.35f)
                {
                    donde = arriba;
                    return i;
                }
            }
            return -1;
        }

        private void RecordTrail()
        {
            Vector2 head = Head;
            if (trail.Count == 0 || (head - trail[0]).sqrMagnitude > 0.0004f) trail.Insert(0, head);

            int max = segmentCount * 12 + 20;
            if (trail.Count > max) trail.RemoveRange(max, trail.Count - max);
        }

        private void UpdateSegments()
        {
            if (segments == null) return;

            bool hidden = state == State.Underground || state == State.Telegraph || state == State.Intro;

            // La cabeza solo se ve cuando está fuera del suelo.
            bool headVisible = height > -0.25f && !hidden;
            for (int i = 0; i < headRenderers.Length; i++)
                if (headRenderers[i] != null) headRenderers[i].enabled = headVisible && newHead == null;

            int index = 0;
            float walked = 0f;
            for (int i = 0; i < segments.Length; i++)
            {
                Vector2 point;
                bool found = TrailPointAt((i + 1) * segmentSpacing, ref index, ref walked, out point);

                bool visible = found && point.y > floorY - 0.25f && !hidden;
                segmentRenderers[i].enabled = visible;
                if (!found) continue;

                // Ondulación ligera para que se vea orgánica.
                float wave = Mathf.Sin(Time.time * 8f - i * 0.7f) * 0.06f;
                segments[i].position = new Vector3(point.x, point.y + wave, transform.position.z);
            }
        }

        private bool TrailPointAt(float distance, ref int index, ref float walked, out Vector2 point)
        {
            point = Vector2.zero;
            if (trail.Count < 2) return false;

            while (index < trail.Count - 1)
            {
                Vector2 a = trail[index];
                Vector2 b = trail[index + 1];
                float seg = Vector2.Distance(a, b);
                if (walked + seg >= distance)
                {
                    float k = seg > 0.0001f ? (distance - walked) / seg : 0f;
                    point = Vector2.Lerp(a, b, k);
                    return true;
                }
                walked += seg;
                index++;
            }
            return false;
        }

        private bool LoadV2()
        {
            if (visual == null) return false;
            v2Idle = WormArt.Frames("Cabeza_Idle");
            v2Bite = WormArt.Frames("Cabeza_Mordida");
            v2Acid = WormArt.Frames("Cabeza_Acido");
            v2Tired = WormArt.Frames("Cabeza_Agotada");
            v2Death = WormArt.Frames("Cabeza_Muerte");
            v2Tail = WormArt.Frames("Cola");
            v2Charge = WormArt.Frames("Cabeza_Embestida");   // opcional: si no está, usa el rugido
            v2Ring = WormArt.One("Cuerpo_Normal");
            v2Scar = WormArt.One("Cuerpo_Danado");
            v2Weak = WormArt.One("Cuerpo_Debil");
            v2Gone = WormArt.One("Cuerpo_Deshecho");
            Sprite mound = WormArt.One("Monticulo");
            Sprite cracked = WormArt.One("Monticulo_Agrietado");
            if (v2Idle == null || v2Bite == null || v2Acid == null || v2Tired == null || v2Death == null || v2Tail == null ||
                v2Ring == null || v2Scar == null || v2Weak == null || v2Gone == null || mound == null || cracked == null) return false;

            foreach (SpriteRenderer sr in headRenderers)
                if (sr != null) sr.enabled = false;
            // El dibujo ya viene recortado a la pura cabeza (antes traía un cuello que se encimaba con los anillos
            // y la hacía ver desproporcionada). x1.25 la deja un poco más gruesa que el cuerpo, como la referencia.
            float width = headSize * 1.25f;
            newHead = CodeSprites.AddArt(visual, v2Idle[0], width, 0, Vector2.zero, "Cabeza (arte nuevo)");
            newHead.transform.localRotation = Quaternion.Euler(0f, 0f, headTilt);
            newHead.transform.localPosition = Vector3.zero;
            health.SetFlashRenderers(newHead);
            health.DeathAnimTime = 2.4f;
            if (hurtbox != null) hurtbox.SetBox(Vector2.zero, new Vector2(headSize * 1.2f, headSize * 1.05f) * sizeScale);
            moundPoses = new[] { mound, cracked };
            if (moundRenderer != null && moundRenderer.sprite != null)
            {
                float scale = moundRenderer.sprite.bounds.size.x / mound.bounds.size.x;
                moundRenderer.transform.localScale *= scale;
                moundRenderer.sprite = mound;
            }
            // Anillos: el dibujo mide lo mismo que el grosor que tenía cada pedazo.
            for (int i = 0; i < segments.Length; i++)
            {
                Sprite sprite = i == segments.Length - 1 ? v2Tail[0] : v2Ring;
                segmentRenderers[i].sprite = sprite;
                segmentRenderers[i].color = Color.white;
                // La cola es un rizo largo: a x1.5 su parte gruesa quedaba más delgada que el anillo de junto.
                float k = segSize[i] * (i == segments.Length - 1 ? 2.45f : 1.1f) / sprite.bounds.size.y;
                segments[i].localScale = new Vector3(k, k, 1f);
            }
            v2 = true;
            return true;
        }

        private void LoadRedesignedArt()
        {
            if (LoadV2()) return;
            headPoses = LoadPoses("Cabeza");
            bodyPoses = LoadPoses("Cuerpo");
            moundPoses = LoadPoses("Monticulos");
            if (visual == null || headPoses.Length != 4 || bodyPoses.Length != 4 || moundPoses.Length != 2) return;

            foreach (SpriteRenderer sr in headRenderers)
                if (sr != null) sr.enabled = false;
            newHead = CodeSprites.AddArt(visual, headPoses[0], headSize * 1.65f, 0, Vector2.zero, "Cabeza del combate final");
            health.SetFlashRenderers(newHead);
            if (hurtbox != null) hurtbox.SetBox(Vector2.zero, new Vector2(headSize * 1.2f, headSize * 1.05f) * sizeScale);
            if (moundRenderer != null && moundRenderer.sprite != null)
            {
                float scale = moundRenderer.sprite.bounds.size.x / moundPoses[0].bounds.size.x;
                moundRenderer.transform.localScale *= scale;
            }
        }

        private static Sprite[] LoadPoses(string sheet)
        {
            Sprite[] result = Resources.LoadAll<Sprite>("LombrizFinal/" + sheet);
            System.Array.Sort(result, (a, b) => string.CompareOrdinal(a.name, b.name));
            return result;
        }

        private void UpdateRedesignedArt()
        {
            if (v2) { UpdateV2Art(); return; }
            bool inSweep = attack == Attack.TailSweep && (state == State.Telegraph || state == State.Moving);
            bool visible = inSweep || (height > -0.25f && (state == State.Moving || state == State.Exposed || state == State.Dead));
            newHead.enabled = visible;
            int pose = state switch
            {
                State.Dead or State.Exposed => 3,
                _ when inSweep => 2,
                State.Moving when attack == Attack.Bite => 1,
                State.Moving when attack == Attack.Lunge && progress < 0.32f => 1,
                _ => 0
            };
            newHead.sprite = headPoses[pose];

            // Los anillos marcados se acumulan con el daño y se mantienen en todas las maniobras.
            int scratched = Mathf.FloorToInt((1f - health.Health01) * Mathf.Max(1, segments.Length - 1));
            for (int i = 0; i < segmentRenderers.Length; i++)
            {
                SpriteRenderer segment = segmentRenderers[i];
                bool tail = i == segmentRenderers.Length - 1;
                segment.sprite = tail ? bodyPoses[inSweep && state == State.Telegraph ? 2 : 3]
                    : bodyPoses[i < scratched ? 1 : 0];
                segment.color = i % 2 == 0 ? Color.white : new Color(0.96f, 0.88f, 0.9f);
                if (tail)
                {
                    segment.flipX = inSweep ? direction < 0 : direction > 0;
                    float length = tailSize * sizeScale * (inSweep ? (state == State.Telegraph ? 1.65f : 2.4f) : 1.25f);
                    segments[i].localScale = new Vector3(length, tailSize * sizeScale * 1.35f, 1f);
                }
            }
        }

        private void UpdateV2Art()
        {
            bool inSweep = attack == Attack.TailSweep && (state == State.Telegraph || state == State.Moving);
            bool dead = state == State.Dead;
            bool visible = dead ? deathAge < 2.4f : inSweep || (height > -0.25f && (state == State.Moving || state == State.Exposed));
            newHead.enabled = visible;
            float t = Time.time;
            Sprite face;
            // Todas avanzan por fracción: sirven igual con 6 que con 12 cuadros.
            if (dead) face = WormArt.At(v2Death, deathAge / 2.4f);
            else if (acidAnim > 0f) face = WormArt.At(v2Acid, 1f - acidAnim / 0.9f);
            else if (state == State.Exposed)                                                        // agotada: jadea y se recupera al final
                face = timer > 0.6f ? WormArt.Loop(v2Tired, 0f, v2Tired.Length >= 12 ? 0.67f : 0.5f, 5f * v2Tired.Length / 6f, t)
                                    : WormArt.At(v2Tired, 1f - timer / 0.6f * (v2Tired.Length >= 12 ? 0.33f : 0.5f));
            else if (inSweep) face = WormArt.Loop(v2Idle, 0.5f, 0.67f, 6f, t);                     // rugido al azotar
            else if (state == State.Moving && attack == Attack.Bite) face = WormArt.At(v2Bite, progress);
            else if (state == State.Moving)                                                         // embestida: boca abierta
                face = v2Charge != null ? WormArt.Loop(v2Charge, 0f, 1f, 10f * v2Charge.Length / 6f, t)
                                        : WormArt.Loop(v2Idle, 0.34f, 0.84f, 10f * v2Idle.Length / 6f, t);
            else face = WormArt.Loop(v2Idle, 0f, 1f, 4f * v2Idle.Length / 6f, t);
            newHead.sprite = face;

            int last = segments.Length - 1;
            int scratched = Mathf.FloorToInt((1f - health.Health01) * Mathf.Max(1, last));
            // Al morir, los anillos se deshacen desde la cola (8 por segundo; después de que termina el rugido).
            int gone = dead ? Mathf.FloorToInt(Mathf.Max(0f, deathAge - 0.6f) * 8f) : 0;
            for (int i = 0; i < segments.Length; i++)
            {
                SpriteRenderer segment = segmentRenderers[i];
                int fromTail = last - i;
                if (dead && fromTail < gone)
                {
                    segment.sprite = v2Gone;
                    if (fromTail < gone - 1) segment.enabled = false;
                }
                else if (i == last)
                    segment.sprite = inSweep
                        ? (state == State.Telegraph ? WormArt.At(v2Tail, 0.17f + Mathf.Clamp01(1f - timer) * 0.16f) : WormArt.At(v2Tail, 0.34f + progress * 0.32f))
                        : v2Tail[0];
                else if (Phase >= 2 && i % 4 == 2) segment.sprite = v2Weak;                         // nódulos (fase 2+)
                else segment.sprite = i < scratched ? v2Scar : v2Ring;

                // Cada anillo mira hacia el de adelante (o la cabeza): así el cuerpo se ve continuo y no de cuentas.
                Vector2 ahead = i == 0 ? Head : (Vector2)segments[i - 1].position;
                Vector2 d = ahead - (Vector2)segments[i].position;
                if (d.sqrMagnitude < 1e-5f) continue;
                float angle = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
                bool left = Mathf.Abs(angle) > 90f;
                segment.flipY = left;   // la panza siempre abajo
                segments[i].rotation = Quaternion.Euler(0f, 0f, angle);
            }
        }

        private void UpdateMound(bool show)
        {
            bool sweep = redesignedEncounter && attack == Attack.TailSweep;
            bool bite = redesignedEncounter && attack == Attack.Bite;
            if (decoyMound != null) decoyMound.enabled = false;
            if (moundRenderer == null) return;
            moundRenderer.enabled = show && !sweep && !cracking;
            if (!show || sweep) return;

            // Se agrieta el montículo real antes de que la cabeza salga. El señuelo se aplana.
            float shake = Mathf.Sin(Time.time * 40f) * 0.05f;
            moundRenderer.transform.position = new Vector3(startX + shake, floorY, moundRenderer.transform.position.z);
            if (newHead != null) moundRenderer.sprite = moundPoses[timer < 0.44f ? 1 : 0];

            if (!bite) return;
            if (decoyMound == null)
            {
                Sprite sprite = newHead != null ? moundPoses[0] : moundRenderer.sprite;
                if (sprite == null) sprite = CodeSprites.Circle;
                decoyMound = CodeSprites.AddArt(transform, sprite, 1.75f * sizeScale, moundRenderer.sortingOrder, Vector2.zero, "Montículo señuelo");
            }
            decoyMound.enabled = true;
            decoyMound.transform.position = new Vector2(decoyX, floorY);
            float fade = Mathf.Clamp01(timer / 0.42f);
            Vector3 scale = decoyMound.transform.localScale;
            decoyMound.transform.localScale = new Vector3(scale.x, scale.x * Mathf.Lerp(0.20f, 1f, fade), scale.z);
        }
    }
}
