using System;
using System.Collections;
using System.Collections.Generic;
using HealingKnight.Core.Combat;
using HealingKnight.Core.Damage;
using HealingKnight.Gameplay.Audio;
using HealingKnight.Gameplay.Combat;
using HealingKnight.Gameplay.Effects;
using HealingKnight.Gameplay.Enemies;
using HealingKnight.Gameplay.Flight;
using HealingKnight.Gameplay.Hazards;
using HealingKnight.Gameplay.Level;
using HealingKnight.Gameplay.Movement;
using HealingKnight.Gameplay.Player;
using UnityEngine;
using Random = UnityEngine.Random;
using HealingKnight.Gameplay.Dialogue;

namespace HealingKnight.Gameplay.Final
{
    /// <summary>
    /// JEFE FINAL: el HOMÚNCULO, "Paciente 000". Un tumor hecho con las células del propio paciente (en el juego; el
    /// cáncer real son muchas enfermedades distintas). No quiere destruir: quiere SOBREVIVIR, y por eso crece, muta, se
    /// roba la sangre y al final se rompe solo. Pelea en 4 FASES (una barra de vida; cada fase es una cuarta parte):
    ///  1. PROLIFERACIÓN: MITOSIS (suelta clones que regresan a curarlo; después su núcleo queda ABIERTO 3 s: doble
    ///     daño), TENTÁCULOS que pican desde el piso y un ESCUPITAJO de células que rebotan.
    ///  2. MUTACIÓN: RESISTE el medicamento con el que más daño le hiciste (solo le hace 1/4; se recalcula cada 30 s),
    ///     se mece de lado a lado, escupe BOLAS MUTADAS (como las de CRUZI, moradas), mitosis rápida y tentáculos que BARREN.
    ///  3. ANGIOGÉNESIS: 4 VASOS a las paredes que lo CURAN mientras estén conectados (córtalos en su nodo; vuelven a
    ///     crecer), te chupan vida si los tocas, TOS en ráfagas de 3 (como la Reina: altas = agáchate, bajas = salta) y un
    ///     tentáculo-vaso que te ATRAPA.
    ///  4. COLAPSO CELULAR: el núcleo queda expuesto (todo golpe cuenta completo), se mueve sin patrón, el piso se llena de
    ///     NECROSIS, caen pedazos, golpea el piso (PULSO como CRUZI) y suelta 4 ORBES de fórmula. Con los 4 y su vida en
    ///     cero se usa la FÓRMULA OMEGA (<see cref="OmegaBeam"/>).
    /// Al llegar al final de las fases 1-3 se encoge y manda METÁSTASIS: el director (<see cref="HomunculusFight"/>) abre
    /// dos portales a salas de otros órganos y, al limpiarlas, el jefe se TRANSFORMA en la fase siguiente.
    /// PUNTO DÉBIL: el NÚCLEO morado (un blanco aparte, arriba del cuerpo: <see cref="HomunculusCore"/>). En el cuerpo el
    /// daño baja a la mitad. Súbete a las plataformas para quedar a su altura.
    /// </summary>
    [RequireComponent(typeof(EnemyHealth))]
    public class HomunculusBoss : MonoBehaviour
    {
        private enum State { Hidden, Rising, Fighting, Metastasis, Transforming, OmegaReady, Dead }

        public const string BaseName = "HOMÚNCULO";
        private static readonly string[] PhaseNames = { "PROLIFERACIÓN", "MUTACIÓN", "ANGIOGÉNESIS", "COLAPSO CELULAR" };
        private static readonly float[] PhaseTop = { 1f, 0.75f, 0.5f, 0.25f };
        private static readonly float[] PhaseFloor = { 0.75f, 0.5f, 0.25f, 0.012f };
        // Dónde está el núcleo respecto a los pies (medido en los dibujos a 52 px por unidad).
        private static readonly Vector2[] CoreOffset = { new Vector2(0f, 4.2f), new Vector2(0.1f, 5.25f), new Vector2(0.15f, 4.2f), new Vector2(0.1f, 2f) };
        private static readonly Vector2[] BodyOffset = { new Vector2(0f, 1.8f), new Vector2(0f, 2.3f), new Vector2(0f, 1.8f), new Vector2(0f, 2.3f) };
        private static readonly Vector2[] BodySize = { new Vector2(4.6f, 3.6f), new Vector2(3.8f, 4.6f), new Vector2(4.6f, 3.6f), new Vector2(5f, 4.6f) };
        private static readonly float[] HeadTop = { 4.9f, 6.1f, 4.9f, 5.2f };
        private static readonly Vector2 CoreBox = new Vector2(1.3f, 1.2f);
        private const float ResistFactor = 0.25f;
        private const float BodyFactor = 0.5f;
        private const float CloneHeal = 0.03f;

        [Header("Dibujo (lo pone PrefabSetup con Art/Jefes/Homunculo)")]
        [SerializeField] private Transform visual;
        [SerializeField] private SpriteRenderer art;
        [SerializeField] private Sprite[] idle1, idle2, idle3, idle4;
        [SerializeField] private Sprite[] attack1, attack2, attack3, attack4;
        [SerializeField] private Sprite[] change1, change2, change3;
        [Tooltip("Por transformación: x = escala al empezar, y = escala al terminar, z/w = cuánto se recorre el dibujo al final.")]
        // Medido en Art/Jefes/Homunculo: el primer cuadro de cada cambio calza con la fase de antes y el último con la de después.
        [SerializeField] private Vector4[] changeFit =
        {
            new Vector4(0.996f, 0.997f, 0.71f, 0.23f),
            new Vector4(1.139f, 0.922f, 0.16f, -0.21f),
            new Vector4(0.933f, 1.045f, -0.085f, 0.096f)
        };
        [SerializeField] private Sprite[] death;
        [SerializeField] private Sprite[] tentacle1, tentacle2, tentacle3, tentacle4;

        [Header("Lo que suelta")]
        [SerializeField] private EnemyHealth clonePrefab;
        [SerializeField] private EnemyData vesselNodeData;

        [Header("Daños")]
        [SerializeField] private float contactDamage = 12f;
        [SerializeField] private float tentacleDamage = 11f;
        [SerializeField] private float spitDamage = 8f;
        [SerializeField] private float fireballDamage = 10f;
        [SerializeField] private float coughDamage = 10f;
        [SerializeField] private float slamDamage = 10f;

        public event Action<int> ThresholdReached;   // terminó la fase n (1-3): toca metástasis
        public event Action<int> PhaseStarted;       // empezó la fase n (para guardar el punto de regreso)

        private static readonly Color Mutant = new Color(0.72f, 0.3f, 1f);

        /// <summary>Carpeta de sus sonidos (Audio/Resources/SFX): carne que crece y una voz que cambia en cada fase.</summary>
        public const string Bank = "Jefe_Homunculo";
        /// <summary>Su voz por fase: balbuceo, mutante, varias a la vez y rota.</summary>
        private static readonly string[] Murmur = { "VozA", "VozB", "VozC", "VozD" }, Roar = { "RugeA", "RugeB", "RugeC", "RugeD" };

        private EnemyHealth health;
        private BossSfx sfx;
        private DialogueAnchor voiceAnchor;
        /// <summary>Su personaje en los guiones (Dialogos/Resources/Dialogos/homunculo.json).</summary>
        public const string Speaker = "homunculo";
        private State state = State.Hidden;
        private int phase = 1;
        private float floorY, homeX, arenaMin, arenaMax, t;
        private float coreOpen, contactCooldown, nextResistCheck, coreFlash, resistPopCooldown;
        private float nextMitosis, nextSpit, nextFireballs, nextSweep, nextGrab, nextNecroTentacle;
        private float necrosisTimer, chunkTimer, orbTimer;
        private bool coreHit, toldCore, toldMitosis, toldResist, toldVessel, toldDrain, toldCough, toldOrbs, toldFloor, toldOpen;
        private Coroutine fight;
        private Hurtbox bodyBox, coreBoxHurt;
        private Transform coreRoot;
        private SpriteRenderer coreGlow, resistIcon, resistHalf, resistX1, resistX2;
        private MedicationData resisted;
        private readonly Dictionary<MedicationData, float> dealt = new Dictionary<MedicationData, float>();
        private readonly List<TumorVessel> vessels = new List<TumorVessel>();
        private OmegaOrb orb;
        private OmegaMeter meter;
        private int orbsCollected;

        // Animación de cuadros.
        private Sprite[] clip;
        private float clipFps = 8f, clipStart;
        private bool clipLoop = true;
        private int loopFrom;
        private Vector4 fit = new Vector4(1f, 1f, 0f, 0f);
        private bool fitting;

        public EnemyHealth Health => health;
        public int Phase => phase;
        public bool IsDefeated => state == State.Dead;
        public bool AcceptsClones => state == State.Fighting;
        public float AbsorbRadius => BodySize[phase - 1].x * 0.5f;
        public bool CoreTargetable => health != null && health.IsAlive && !health.Invulnerable && state == State.Fighting && phase < 4;
        public Vector2 CorePosition => (Vector2)transform.position + CoreOffset[Mathf.Clamp(phase, 1, 4) - 1];
        public int OrbsCollected => orbsCollected;
        private float Max => health.Data != null ? health.Data.maxHealth : 1f;

        // ================================================================== armado

        private void Awake()
        {
            health = GetComponent<EnemyHealth>();
            sfx = BossSfx.For(this, Bank);
            bodyBox = GetComponent<Hurtbox>();
            voiceAnchor = gameObject.AddComponent<DialogueAnchor>();   // sus globos salen arriba de la cabeza de cada fase
            health.DamageScale = ScaleDamage;
            health.Hit += OnHit;
            health.Died += OnDied;
            if (art != null) health.SetFlashRenderers(art);
            if (visual == null) visual = transform;

            // El núcleo: blanco aparte (va primero que el cuerpo en la lista de golpes por estar arriba de él).
            coreRoot = new GameObject("Nucleo").transform;
            coreRoot.SetParent(transform, false);
            coreRoot.gameObject.layer = gameObject.layer;
            coreRoot.gameObject.AddComponent<HomunculusCore>().Bind(this);
            coreBoxHurt = coreRoot.gameObject.AddComponent<Hurtbox>();
            coreBoxHurt.SetBox(Vector2.zero, CoreBox);
            coreGlow = CodeSprites.Add(coreRoot, CodeSprites.Glow, new Color(FinalFX.Nucleus.r, FinalFX.Nucleus.g, FinalFX.Nucleus.b, 0f), 5, Vector2.zero, Vector2.one * 2.2f, "BrilloNucleo");

            // Ícono de resistencia: una cápsula del medicamento con una X roja encima de su cabeza.
            Transform icon = new GameObject("IconoResistencia").transform;
            icon.SetParent(transform, false);
            resistIcon = CodeSprites.Add(icon, CodeSprites.Circle, Color.white, 9, new Vector2(-0.22f, 0f), new Vector2(0.62f, 0.5f), "CapsulaA");
            resistHalf = CodeSprites.Add(icon, CodeSprites.Circle, Color.white, 9, new Vector2(0.22f, 0f), new Vector2(0.62f, 0.5f), "CapsulaB");
            resistX1 = CodeSprites.Add(icon, CodeSprites.Square, new Color(1f, 0.15f, 0.2f), 10, Vector2.zero, new Vector2(1.05f, 0.14f), "X");
            resistX1.transform.localRotation = Quaternion.Euler(0f, 0f, 35f);
            resistX2 = CodeSprites.Add(icon, CodeSprites.Square, new Color(1f, 0.15f, 0.2f), 10, Vector2.zero, new Vector2(1.05f, 0.14f), "X");
            resistX2.transform.localRotation = Quaternion.Euler(0f, 0f, -35f);
            icon.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (health != null)
            {
                health.Hit -= OnHit;
                health.Died -= OnDied;
            }
            if (state != State.Dead && state != State.Hidden) GameplayEvents.RaiseBossEnded();
            ClearHazards();
            foreach (TumorVessel v in vessels) if (v != null) Destroy(v.gameObject);
            if (orb != null) Destroy(orb.gameObject);
            if (meter != null) Destroy(meter.gameObject);
        }

        /// <summary>
        /// Empieza la pelea en la arena [minX, maxX]. 'startPhase' 1 = con la presentación completa; 2-4 = reintento
        /// (aparece ya crecido en esa fase). 'atMetastasis' = reintento que regresa justo cuando mandó la metástasis
        /// de esa fase (aparece encogido y abre otra vez los portales que falten).
        /// </summary>
        public void Begin(float minX, float maxX, int startPhase, bool atMetastasis = false)
        {
            arenaMin = minX;
            arenaMax = maxX;
            floorY = transform.position.y;
            homeX = transform.position.x;
            phase = Mathf.Clamp(startPhase, 1, 4);
            AdaptiveMusic.SetBossPhase(phase);   // la canción de esta fase (sonará al empezar la pelea)
            if (phase >= 4) atMetastasis = false;
            health.SetHealth01(atMetastasis ? PhaseFloor[phase - 1] : PhaseTop[phase - 1]);
            health.HealthFloor01 = PhaseFloor[phase - 1];
            ApplyPhaseBody();
            PlayIdle();
            StartCoroutine(Rise(phase == 1 && !atMetastasis, atMetastasis));
        }

        private IEnumerator Rise(bool fullIntro, bool straightToMetastasis)
        {
            state = State.Rising;
            health.Invulnerable = true;
            float grow = fullIntro ? 2.4f : 1f;
            float k = 0f;
            sfx.Charge("Crece", grow);
            while (k < 1f)
            {
                k += Time.deltaTime / grow;
                float s = Mathf.Lerp(0.12f, 1f, Mathf.SmoothStep(0f, 1f, k)) * (1f + Mathf.Sin(k * 28f) * 0.05f * (1f - k));
                visual.localScale = new Vector3(s, s, 1f);
                if (Random.value < 0.35f)
                    ParticleFX.Play(ParticleFX.Kind.Burst, (Vector2)transform.position + new Vector2(Random.Range(-2.5f, 2.5f), Random.Range(0f, 2f)), FinalFX.Flesh, 2);
                FinalFX.Shake(0.05f, 0.1f);
                yield return null;
            }
            visual.localScale = Vector3.one;
            sfx.Play(Roar[phase - 1]);
            ParticleFX.Explosion((Vector2)transform.position + Vector2.up * 2.5f, FinalFX.Nucleus);
            ScreenFeedback.Blast(0.6f);

            // La primera vez se presenta (cuadro de diálogo que pausa); si vuelves a una fase más adelante, te saluda.
            DialogueEvents.BeginFight(Speaker, health, transform);
            bool talked = !fullIntro;
            if (fullIntro) DialogueEvents.Raise(Speaker, "presentacion", transform, () => talked = true);
            else DialogueEvents.Raise(Speaker, "regresa", transform);
            while (!talked) yield return null;
            GameplayEvents.RaiseBossStarted(FullName, health);
            if (straightToMetastasis)
            {
                StartMetastasis();
                yield break;
            }
            StartPhase(fullIntro);
        }

        // ================================================================== fases

        private string FullName
        {
            get
            {
                string n = $"{BaseName}  ·  FASE {phase}: {PhaseNames[phase - 1]}";
                if (resisted != null && phase >= 2)
                    n += $"  ·  RESISTE: <color=#{FinalFX.Hex(resisted.color)}>{resisted.displayName.ToUpperInvariant()}</color>";
                return n;
            }
        }

        private void RefreshName() => GameplayEvents.RaiseBossNameChanged(FullName);

        private void StartPhase(bool firstTime)
        {
            state = State.Fighting;
            health.Invulnerable = false;
            health.HealthFloor01 = PhaseFloor[phase - 1];
            RefreshName();
            SpeedBanner.Show($"FASE {phase}: {PhaseNames[phase - 1]}", Color.Lerp(FinalFX.Nucleus, Color.white, 0.35f), 2f);
            float now = Time.time;
            nextMitosis = now + 2.5f;
            nextSpit = now + 5f;
            nextFireballs = now + 2f;
            nextSweep = now + 4f;
            nextGrab = now + 5f;
            nextNecroTentacle = now + 4f;

            switch (phase)
            {
                case 1:
                    if (firstTime)
                        GameplayEvents.RaiseMessage("NODO: Ese punto MORADO es su NÚCLEO: ahí le haces daño completo; en el cuerpo, la mitad. " +
                            "¡Súbete a las plataformas para quedar a su altura! Y aquí traes los OCHO medicamentos.");
                    break;
                case 2:
                    EvaluateResistance(true);
                    break;
                case 3:
                    EvaluateResistance(false);
                    nextResistCheck = now + 30f;
                    BuildVessels();
                    break;
                case 4:
                    EvaluateResistance(false);
                    nextResistCheck = now + 30f;
                    necrosisTimer = 3f;
                    chunkTimer = 2f;
                    orbTimer = 4f;
                    if (meter == null) meter = OmegaMeter.Create();
                    meter.SetOrbs(orbsCollected);
                    if (!toldOrbs)
                    {
                        toldOrbs = true;
                        GameplayEvents.RaiseMessage("NODO: ¡Se está rompiendo por dentro! Al romperse suelta la energía de tus CUATRO FÓRMULAS: " +
                            "junta los cuatro ORBES para armar la FÓRMULA OMEGA.");
                    }
                    break;
            }
            PhaseStarted?.Invoke(phase);
            if (fight != null) StopCoroutine(fight);
            fight = StartCoroutine(FightLoop(phase == 1 && firstTime ? 2.5f : 1.6f));
        }

        private void ApplyPhaseBody()
        {
            int i = phase - 1;
            if (bodyBox != null) bodyBox.SetBox(BodyOffset[i], BodySize[i]);
            coreRoot.localPosition = new Vector3(CoreOffset[i].x, CoreOffset[i].y, 0f);
            if (resistIcon != null) resistIcon.transform.parent.localPosition = new Vector3(0f, HeadTop[i] + 0.7f, 0f);
            if (voiceAnchor != null) voiceAnchor.height = HeadTop[i] + 1.3f;
            // Cada fase tiene su voz (balbuceo, modulada, en capas, rota) y sus retratos.
            DialogueEvents.SetLook(Speaker, "homunculo_" + phase, "homunculo_f" + phase);
        }

        /// <summary>Fin de la fase 1-3: se encoge, se protege y manda la metástasis (el director abre los portales).</summary>
        private void StartMetastasis()
        {
            StopFight();
            state = State.Metastasis;
            health.Invulnerable = true;
            ClearHazards();
            foreach (TumorVessel v in vessels) if (v != null) v.Retract();
            vessels.Clear();
            PlayIdle();
            health.SetTint(new Color(0.55f, 0.45f, 0.65f), 0.5f);   // se apaga mientras manda la metástasis
            ParticleFX.Explosion(CorePosition, FinalFX.Nucleus);
            FinalFX.Shake(0.35f, 0.5f);
            sfx.Play("Metastasis");
            SpeedBanner.Show("¡METÁSTASIS!", new Color(1f, 0.5f, 0.85f), 2f);
            DialogueEvents.Raise(Speaker, "metastasis" + phase, transform);
            ThresholdReached?.Invoke(phase);
        }

        /// <summary>El jugador limpió las dos salas de metástasis: se TRANSFORMA en la fase siguiente.</summary>
        public void ContinueAfterMetastasis()
        {
            if (state != State.Metastasis || phase >= 4) return;
            StartCoroutine(Transform());
        }

        private IEnumerator Transform()
        {
            state = State.Transforming;
            health.Invulnerable = true;
            health.SetTint(Color.white, 0f);
            Sprite[] frames = phase == 1 ? change1 : phase == 2 ? change2 : change3;
            // La música de la fase siguiente entra con su subida mientras se transforma (cae en un compás).
            AdaptiveMusic.SetBossPhase(phase + 1);
            Vector4 f = changeFit != null && changeFit.Length >= phase ? changeFit[phase - 1] : new Vector4(1f, 1f, 0f, 0f);
            FinalFX.Shake(0.3f, 1.2f);
            float duration = frames != null && frames.Length > 0 ? frames.Length / 5f : 1.2f;
            sfx.Charge("Transforma", duration);
            if (frames != null && frames.Length > 0) { Play(frames, 5f, false); fit = f; fitting = true; }
            float k = 0f;
            while (k < duration)
            {
                k += Time.deltaTime;
                if (Random.value < 0.3f) ParticleFX.Play(ParticleFX.Kind.Burst, (Vector2)transform.position + new Vector2(Random.Range(-2.6f, 2.6f), Random.Range(0.5f, 4.5f)), Mutant, 2);
                yield return null;
            }
            fitting = false;
            if (art != null) { art.transform.localScale = Vector3.one; art.transform.localPosition = Vector3.zero; }
            phase++;
            health.SetHealth01(PhaseTop[phase - 1]);
            ApplyPhaseBody();
            PlayIdle();
            sfx.Play(Roar[phase - 1]);
            ParticleFX.Explosion((Vector2)transform.position + Vector2.up * 2.5f, Mutant);
            ScreenFeedback.Blast(0.7f);
            // Cada fase nueva empieza con su conversación (pausa el juego; si ya la viste, solo su última frase).
            bool talked = false;
            DialogueEvents.Raise(Speaker, "fase" + phase, transform, () => talked = true);
            while (!talked) yield return null;
            StartPhase(false);
        }

        /// <summary>
        /// El jugador reapareció (murió en la arena): el jefe vuelve al principio de su fase (la vida de esa fase, sin
        /// ataques sueltos) y espera un poco. Las fórmulas que ya juntaste NO se pierden.
        /// </summary>
        public void ResetAfterPlayerDeath()
        {
            if (state != State.Fighting) return;
            StopFight();
            ClearHazards();
            if (orb != null) { Destroy(orb.gameObject); orb = null; }
            health.SetHealth01(PhaseTop[phase - 1]);
            DialogueEvents.Raise(Speaker, "regresa", transform);
            if (phase == 3)
            {
                foreach (TumorVessel v in vessels) if (v != null) v.Retract();
                vessels.Clear();
                BuildVessels();
            }
            PlayIdle();
            necrosisTimer = 3f;
            chunkTimer = 2.5f;
            orbTimer = 3f;
            fight = StartCoroutine(FightLoop(2.5f));
        }

        // ================================================================== cada cuadro

        private void Update()
        {
            float dt = Time.deltaTime;
            t += dt;
            if (contactCooldown > 0f) contactCooldown -= dt;
            if (coreOpen > 0f) coreOpen -= dt;
            if (resistPopCooldown > 0f) resistPopCooldown -= dt;
            coreFlash = Mathf.MoveTowards(coreFlash, 0f, dt * 3f);

            if (state == State.Fighting || state == State.OmegaReady) Move(dt);
            if (state == State.OmegaReady) sfx.Idle("Agoniza", 1.3f, 2.2f, 0.8f);   // ya sabe lo que viene
            if (state == State.Fighting)
            {
                sfx.Idle(Murmur[phase - 1], 5f, 9f, 0.55f);
                TryContact();
                if (phase <= 3 && health.Health01 <= PhaseFloor[phase - 1] + 0.0005f) StartMetastasis();
                else PhaseUpdate(dt);
            }
            AnimateArt();
            UpdateCoreGlow();
            UpdateResistIcon();
        }

        private void Move(float dt)
        {
            float x = homeX;
            if (state == State.Fighting)
            {
                if (phase == 2) x = homeX + Mathf.Sin(t * 0.55f) * 1.8f;
                else if (phase == 4) x = homeX + (Mathf.PerlinNoise(t * 0.33f, 7.3f) - 0.5f) * 4.5f;
            }
            Vector3 p = transform.position;
            p.x = Mathf.Lerp(p.x, x, 1f - Mathf.Exp(-2.5f * dt));
            transform.position = p;
            // Respira un poco (más agitado en las fases de adelante).
            float breath = 1f + Mathf.Sin(t * (2f + phase * 0.6f)) * 0.018f;
            if (visual != null && state != State.Rising) visual.localScale = new Vector3(2f - breath, breath, 1f);
        }

        private void PhaseUpdate(float dt)
        {
            float now = Time.time;
            if (phase >= 3 && now >= nextResistCheck)
            {
                nextResistCheck = now + 30f;
                EvaluateResistance(false);
            }
            if (phase == 2 && now >= nextResistCheck && nextResistCheck > 0f)
            {
                nextResistCheck = now + 30f;
                EvaluateResistance(false);
            }

            if (phase == 3)
            {
                // ANGIOGÉNESIS: cada vaso conectado le pasa sangre (se cura poco a poco).
                int connected = 0;
                foreach (TumorVessel v in vessels) if (v != null && v.Connected) connected++;
                if (connected > 0) HealCapped(Max * 0.0035f * connected * dt);
            }

            if (phase == 4)
            {
                if (!PlayerReady) return;
                necrosisTimer -= dt;
                if (necrosisTimer <= 0f)
                {
                    necrosisTimer = 6.5f;
                    if (NecrosisPatch.Count < 4) SpawnNecrosis();
                }
                chunkTimer -= dt;
                if (chunkTimer <= 0f)
                {
                    chunkTimer = 2.6f;
                    PlayerController p = FinalFX.AlivePlayer;
                    float x = p != null ? p.Position.x + Random.Range(-2.5f, 2.5f) : Random.Range(arenaMin + 1f, arenaMax - 1f);
                    x = Mathf.Clamp(x, arenaMin + 0.8f, arenaMax - 0.8f);
                    FallingChunk.Spawn(x, floorY, floorY + 10f, 0.9f, 11f);
                }
                UpdateOrbs(dt);
                if (orbsCollected >= 4 && health.Health01 <= PhaseFloor[3] + 0.001f) StartOmega();
                else if (!toldFloor && health.Health01 <= PhaseFloor[3] + 0.001f)
                {
                    toldFloor = true;
                    GameplayEvents.RaiseMessage("NODO: ¡Ya no le hacen nada las cápsulas! Junta los ORBES que faltan para la FÓRMULA OMEGA.");
                }
            }
        }

        private bool PlayerReady => FinalFX.AlivePlayer != null;

        // ================================================================== ataques

        private IEnumerator FightLoop(float firstDelay)
        {
            yield return new WaitForSeconds(firstDelay);
            while (state == State.Fighting)
            {
                if (!PlayerReady) { yield return null; continue; }
                yield return StartCoroutine(NextAttack());
                float rest = phase == 4 ? 0.8f : phase >= 2 ? 1f : 1.3f;
                yield return new WaitForSeconds(rest + Random.Range(0f, 0.6f));
            }
        }

        private void StopFight()
        {
            if (fight != null) StopCoroutine(fight);
            fight = null;
            sfx.CancelAll();
            StopAllCoroutines();
            if (health != null) health.SetTelegraph(false);
        }

        private IEnumerator NextAttack()
        {
            float now = Time.time;
            bool lowHalf = health.Health01 < (PhaseTop[phase - 1] + PhaseFloor[phase - 1]) * 0.5f;
            switch (phase)
            {
                case 1:
                    if (now >= nextMitosis && HomunculusClone.Count < 4) { nextMitosis = now + 9f; return Mitosis(1f); }
                    if (now >= nextSpit && Random.value < 0.55f) { nextSpit = now + 5f; return SpitCells(); }
                    return Tentacles(HomunculusTentacle.Kind.Stab, tentacle1, lowHalf ? 2 : 1);
                case 2:
                    if (now >= nextMitosis && HomunculusClone.Count < 4 && Random.value < 0.5f) { nextMitosis = now + 10f; return Mitosis(2f); }
                    if (now >= nextFireballs && Random.value < 0.6f) { nextFireballs = now + 4.5f; return Fireballs(lowHalf ? 4 : 3); }
                    if (now >= nextSweep) { nextSweep = now + 3.5f; return Tentacles(HomunculusTentacle.Kind.Sweep, tentacle2, lowHalf ? 2 : 1); }
                    return Fireballs(3);
                case 3:
                    if (now >= nextGrab && Random.value < 0.45f) { nextGrab = now + 6f; return Tentacles(HomunculusTentacle.Kind.Grab, tentacle3, 1); }
                    return Cough(lowHalf);
                default:
                    if (now >= nextNecroTentacle && Random.value < 0.5f) { nextNecroTentacle = now + 5f; return Tentacles(HomunculusTentacle.Kind.Slam, tentacle4, 1); }
                    return Slam(lowHalf ? 2 : 1);
            }
        }

        /// <summary>Aviso de un ataque. 'charge' = su sonido de anticipación; 'more' = lo que falta después del aviso para que salga.</summary>
        private IEnumerator Telegraph(float seconds, string charge, float more = 0f)
        {
            sfx.Charge(charge, seconds + more, 0.9f);
            health.SetTelegraph(true);
            yield return new WaitForSeconds(seconds);
            health.SetTelegraph(false);
        }

        /// <summary>MITOSIS: se parte y suelta 3 clones que regresan a curarlo. Después su núcleo queda ABIERTO 3 s.</summary>
        private IEnumerator Mitosis(float cloneSpeed)
        {
            yield return StartCoroutine(Telegraph(0.3f, "CargaMitosis", 0.45f));
            Sprite[] frames = phase == 1 ? attack1 : null;
            if (frames != null && frames.Length > 0) Play(frames, 8f, false);
            yield return new WaitForSeconds(0.45f);
            if (state != State.Fighting) yield break;
            if (!toldMitosis)
            {
                toldMitosis = true;
                GameplayEvents.RaiseMessage("NODO: ¡Se está copiando a sí mismo (MITOSIS)! No dejes que los pedacitos regresen: si llegan, lo curan.");
            }
            for (int i = 0; i < 3; i++)
            {
                int side = i % 2 == 0 ? -1 : 1;
                if (i == 2) side = Random.value < 0.5f ? -1 : 1;
                float land = homeX + side * Random.Range(4.2f, 7.5f);
                land = Mathf.Clamp(land, arenaMin + 1f, arenaMax - 1f);
                Vector2 from = (Vector2)transform.position + new Vector2(side * 2f, 2f);
                SpawnClone(from, land, cloneSpeed);
                ParticleFX.Play(ParticleFX.Kind.Burst, from, FinalFX.Flesh, 10);
            }
            sfx.Play("Mitosis");
            yield return new WaitForSeconds(0.4f);
            PlayIdle();
            coreOpen = 3f;
            sfx.Play("Nucleo_Abre", CorePosition, 0.8f);
            FloatingText.Spawn(CorePosition + Vector2.up * 0.9f, "¡NÚCLEO ABIERTO!", new Color(1f, 0.85f, 1f), 0.8f, 1.4f);
            if (!toldOpen)
            {
                toldOpen = true;
                GameplayEvents.RaiseMessage("NODO: ¡Después de partirse su NÚCLEO queda ABIERTO unos segundos: ahí le haces el DOBLE!");
            }
        }

        private void SpawnClone(Vector2 from, float landX, float speedMul)
        {
            if (clonePrefab == null) return;
            EnemyHealth e = Instantiate(clonePrefab, new Vector3(from.x, from.y, 0f), Quaternion.identity);
            HomunculusClone clone = e.GetComponent<HomunculusClone>();
            if (clone != null) clone.Launch(this, from, landX, floorY, speedMul);
        }

        /// <summary>Un clon llegó a la masa: se lo traga y se cura un poco.</summary>
        public void AbsorbClone(HomunculusClone clone)
        {
            if (clone == null) return;
            Vector2 at = clone.transform.position;
            Destroy(clone.gameObject);
            HealCapped(Max * CloneHeal);
            sfx.Play("Absorbe", at, 0.9f);
            ParticleFX.Heal(at + Vector2.up * 0.5f);
            ParticleFX.Play(ParticleFX.Kind.Burst, at + Vector2.up * 0.5f, FinalFX.Flesh, 8);
            FloatingText.Spawn(at + Vector2.up * 1.6f, "+VIDA", new Color(0.6f, 1f, 0.6f), 0.6f);
        }

        /// <summary>Se cura sin pasar del tope de la fase en la que va.</summary>
        public void HealCapped(float amount)
        {
            if (health == null || !health.IsAlive || amount <= 0f || phase < 1) return;
            float room = (PhaseTop[phase - 1] - health.Health01) * Max;
            if (room > 0f) health.Heal(Mathf.Min(amount, room));
        }

        private IEnumerator Tentacles(HomunculusTentacle.Kind kind, Sprite[] frames, int count)
        {
            yield return StartCoroutine(Telegraph(0.25f, "CargaTentaculo"));
            for (int i = 0; i < count && state == State.Fighting; i++)
            {
                PlayerController p = FinalFX.AlivePlayer;
                if (p == null) yield break;
                float px = p.Position.x + p.Motor.Velocity.x * 0.35f;
                int facing;
                float x;
                if (kind == HomunculusTentacle.Kind.Stab)
                {
                    x = i == 0 ? px : px + (Random.value < 0.5f ? -2.6f : 2.6f);
                    facing = px >= homeX ? 1 : -1;
                }
                else
                {
                    // Sale a un lado del jugador y ataca hacia él.
                    int from = i == 0 ? (p.Position.x < homeX ? -1 : 1) : -(p.Position.x < homeX ? -1 : 1);
                    float gap = kind == HomunculusTentacle.Kind.Sweep ? 2.2f : kind == HomunculusTentacle.Kind.Grab ? 1.3f : 1.7f;
                    x = px + from * gap;
                    facing = -from;
                }
                x = Mathf.Clamp(x, arenaMin + 0.8f, arenaMax - 0.8f);
                HomunculusTentacle.Spawn(kind, frames, new Vector2(x, floorY), facing, this, tentacleDamage);
                yield return new WaitForSeconds(0.45f);
            }
            yield return new WaitForSeconds(kind == HomunculusTentacle.Kind.Grab ? 1.8f : 1.1f);
        }

        /// <summary>ESCUPITAJO (fase 1): 5 células en abanico que rebotan una vez en el piso.</summary>
        private IEnumerator SpitCells()
        {
            if (attack1 != null && attack1.Length > 0) Show(attack1[0]);
            yield return StartCoroutine(Telegraph(0.35f, "CargaEscupe"));
            PlayerController p = FinalFX.AlivePlayer;
            int dir = p != null && p.Position.x < transform.position.x ? -1 : 1;
            Vector2 from = (Vector2)transform.position + new Vector2(dir * 1.2f, 3.6f);
            for (int i = 0; i < 5; i++)
            {
                float angle = Mathf.Lerp(28f, 76f, i / 4f) * Mathf.Deg2Rad;
                float speed = Random.Range(8f, 10.5f);
                Vector2 v = new Vector2(Mathf.Cos(angle) * dir, Mathf.Sin(angle)) * speed;
                CellSpit.Launch(from, v, 14f, 1, spitDamage, floorY, FinalFX.Flesh);
            }
            ParticleFX.Play(ParticleFX.Kind.Burst, from, FinalFX.Flesh, 14);
            sfx.Play("Escupe", from);
            yield return new WaitForSeconds(0.3f);
            PlayIdle();
        }

        /// <summary>BOLAS MUTADAS (fase 2): como las de CRUZI pero moradas; caen donde estás y dejan charco.</summary>
        private IEnumerator Fireballs(int count)
        {
            if (attack2 != null && attack2.Length > 0) Play(attack2, 10f, true, 2);
            yield return StartCoroutine(Telegraph(0.25f, "CargaEscupe", 0.12f));
            for (int i = 0; i < count && state == State.Fighting; i++)
            {
                yield return new WaitForSeconds(0.12f);
                PlayerController p = FinalFX.AlivePlayer;
                if (p == null) break;
                Vector2 mouth = (Vector2)transform.position + new Vector2(0.3f, 3.6f);
                float x = p.Position.x + p.Motor.Velocity.x * 0.35f + Random.Range(-1.3f, 1.3f);
                x = Mathf.Clamp(x, arenaMin + 0.5f, arenaMax - 0.5f);
                DragonFireball.Launch(mouth, new Vector2(x, floorY), Random.Range(0.9f, 1.15f), floorY, fireballDamage, false, Bank, Mutant);
                ParticleFX.Play(ParticleFX.Kind.Fire, mouth, Mutant, 6);
                sfx.Play("EscupeFuego", mouth, 0.85f);
                yield return new WaitForSeconds(0.28f);
            }
            PlayIdle();
        }

        /// <summary>TOS (fase 3): tres olas a cada lado, alternando altura (baja = salta, alta = agáchate).</summary>
        private IEnumerator Cough(bool hard)
        {
            if (!toldCough)
            {
                toldCough = true;
                GameplayEvents.RaiseMessage("NODO: ¡Copió la TOS de la Reina! Las olas BAJAS (naranjas) se SALTAN; las ALTAS (rosas) se esquivan AGACHADO.");
            }
            if (attack3 != null && attack3.Length >= 6) { Show(attack3[0]); }
            yield return StartCoroutine(Telegraph(0.25f, "Inhala", 0.35f));
            if (attack3 != null && attack3.Length >= 6) Show(attack3[1]);
            yield return new WaitForSeconds(0.35f);
            bool firstHigh = Random.value < 0.5f;
            for (int i = 0; i < 3 && state == State.Fighting; i++)
            {
                if (attack3 != null && attack3.Length >= 6) Show(attack3[2 + i]);
                bool high = (i % 2 == 0) == firstHigh;
                float speed = hard ? 9.5f : 8.2f;
                Vector2 at = new Vector2(transform.position.x, floorY);
                CoughWave.Spawn(at + Vector2.left * 1.8f, -1, high, speed, coughDamage);
                CoughWave.Spawn(at + Vector2.right * 1.8f, 1, high, speed, coughDamage);
                sfx.Play("Tos", 0.95f, high ? 1.12f : 0.9f);   // aguda = la ola va alta (agáchate); grave = va baja (salta)
                FinalFX.Shake(0.12f, 0.15f);
                yield return new WaitForSeconds(hard ? 0.5f : 0.6f);
            }
            if (attack3 != null && attack3.Length >= 6) Show(attack3[5]);
            yield return new WaitForSeconds(0.3f);
            PlayIdle();
        }

        /// <summary>GOLPE AL PISO (fase 4): manda PULSOS por el piso a los dos lados (como el cinetoplasto de CRUZI).</summary>
        private IEnumerator Slam(int times)
        {
            for (int n = 0; n < times && state == State.Fighting; n++)
            {
                if (attack4 != null && attack4.Length >= 6) Show(attack4[0]);
                yield return StartCoroutine(Telegraph(0.3f, "CargaGolpe", 0.3f));
                if (attack4 != null && attack4.Length >= 6) Show(attack4[1]);
                yield return new WaitForSeconds(0.3f);
                if (attack4 != null && attack4.Length >= 6) Play(attack4, 9f, false, 0, 2);
                Vector2 at = new Vector2(transform.position.x, floorY);
                GroundPulseWave.Spawn(at + Vector2.left * 2f, -1f, 8.5f, slamDamage, FinalFX.Nucleus, Bank);
                GroundPulseWave.Spawn(at + Vector2.right * 2f, 1f, 8.5f, slamDamage, FinalFX.Nucleus, Bank);
                ParticleFX.Explosion(at + Vector2.up * 0.4f, FinalFX.Nucleus);
                ScreenFeedback.Blast(0.4f);
                FinalFX.Shake(0.35f, 0.3f);
                sfx.Play("Azota", at);
                yield return new WaitForSeconds(0.55f);
            }
            PlayIdle();
        }

        // ================================================================== fase 3: vasos

        private void BuildVessels()
        {
            if (vesselNodeData == null) return;
            EffectivenessTable table = health.Table;
            Vector2 home = new Vector2(homeX, floorY);
            for (int s = -1; s <= 1; s += 2)
            {
                float wallX = s < 0 ? arenaMin : arenaMax;
                // Abajo: sale a ras del piso junto al jefe y sube a la pared por arriba de tu cabeza (junto a la pared
                // hay piso libre y desde ahí le pegas al nodo); arriba: sube primero para no tapar las plataformas.
                Vector2 lowBody = new Vector2(s * 3.3f, 0.45f), highBody = new Vector2(s * 3.3f, 4f);
                vessels.Add(TumorVessel.Create(this, lowBody, new Vector2(wallX, floorY + 4.2f),
                    home + new Vector2(s * 6f, -0.2f), vesselNodeData, table));
                vessels.Add(TumorVessel.Create(this, highBody, new Vector2(wallX, floorY + 7.2f),
                    home + new Vector2(s * 4.5f, 8.6f), vesselNodeData, table));
            }
            if (!toldVessel)
            {
                toldVessel = true;
                GameplayEvents.RaiseMessage("NODO: ¡ANGIOGÉNESIS! Se conectó con VASOS para robarse la sangre y curarse. ¡Dispárale a los NODOS rojos para cortarlos!");
            }
        }

        public void OnVesselCut()
        {
            sfx.Play("Queja", 0.9f);
            DialogueEvents.Raise(Speaker, "vaso_cortado", transform);
        }

        public void ExplainVesselDrain()
        {
            if (toldDrain) return;
            toldDrain = true;
            GameplayEvents.RaiseMessage("NODO: ¡No te pegues a los vasos! Te ROBAN la sangre y se la pasan a él.");
        }

        // ================================================================== fase 4: necrosis, orbes y Omega

        private void SpawnNecrosis()
        {
            PlayerController p = FinalFX.AlivePlayer;
            for (int tries = 0; tries < 8; tries++)
            {
                float x = Random.Range(arenaMin + 1.5f, arenaMax - 1.5f);
                if (p != null && Mathf.Abs(x - p.Position.x) < 2.2f) continue;   // no justo debajo de ti
                NecrosisPatch.Spawn(new Vector2(x, floorY), 1.2f, 3.3f, 12f, 24f, 6f);
                return;
            }
        }

        private void UpdateOrbs(float dt)
        {
            if (orbsCollected >= 4 || orb != null) return;
            orbTimer -= dt;
            if (orbTimer > 0f) return;
            int i = orbsCollected;
            orb = OmegaOrb.Spawn(OrbSpot(), FinalFX.Formula[i], FinalFX.FormulaName[i], OnOrbCollected);
        }

        /// <summary>Un lugar peligroso para el orbe: sobre las plataformas, junto al jefe o en las orillas (no pegado a ti).</summary>
        private Vector2 OrbSpot()
        {
            var spots = new List<Vector2>
            {
                new Vector2(homeX - 9.5f, floorY + 4.4f), new Vector2(homeX + 9.5f, floorY + 4.4f),
                new Vector2(homeX - 6.5f, floorY + 5.7f), new Vector2(homeX + 6.5f, floorY + 5.7f),
                new Vector2(arenaMin + 1.4f, floorY + 1f), new Vector2(arenaMax - 1.4f, floorY + 1f),
                new Vector2(homeX - 4.3f, floorY + 1f), new Vector2(homeX + 4.3f, floorY + 1f)
            };
            PlayerController p = FinalFX.AlivePlayer;
            for (int tries = 0; tries < 12; tries++)
            {
                Vector2 s = spots[Random.Range(0, spots.Count)];
                if (p != null && Vector2.Distance(s, p.Position) < 4f) continue;
                return s;
            }
            return spots[Random.Range(0, spots.Count)];
        }

        private void OnOrbCollected()
        {
            orb = null;
            orbsCollected = Mathf.Min(4, orbsCollected + 1);
            orbTimer = 5f;
            if (meter != null) meter.SetOrbs(orbsCollected);
            PlayerController p = FinalFX.AlivePlayer;
            Vector2 at = p != null ? p.Position + Vector2.up * 2.2f : CorePosition;
            FloatingText.Spawn(at, $"FÓRMULA {orbsCollected}/4", FinalFX.Formula[orbsCollected - 1], 0.9f, 1.3f);
            if (orbsCollected < 4) return;
            SpeedBanner.Show("¡FÓRMULA OMEGA LISTA!", new Color(1f, 0.95f, 0.7f), 2f);
            if (health.Health01 > PhaseFloor[3] + 0.001f)
                GameplayEvents.RaiseMessage("NODO: ¡Las cuatro fórmulas! Termina de bajarle la vida y le das el golpe final.");
        }

        private void StartOmega()
        {
            StopFight();
            ClearHazards();
            state = State.OmegaReady;
            health.Invulnerable = true;
            PlayIdle();
            if (meter == null) meter = OmegaMeter.Create();
            meter.SetOrbs(4);
            SpeedBanner.Show("¡FÓRMULA OMEGA!", new Color(1f, 0.95f, 0.7f), 2.5f);
            GameplayEvents.RaiseMessage("NODO: Las cuatro fórmulas juntas. Ahora, Caballero: MANTÉN {disparar} con el rayo sobre su NÚCLEO.");
            OmegaBeam.Begin(this, meter);
        }

        /// <summary>El rayo Omega estuvo 3 s en el núcleo: se acabó.</summary>
        public void OmegaFinished()
        {
            if (state != State.OmegaReady) return;
            health.Invulnerable = false;
            health.HealthFloor01 = 0f;
            health.Kill();
        }

        /// <summary>Brillo del núcleo cuando lo golpea el rayo.</summary>
        public void FlashCore() => coreFlash = 1f;

        // ================================================================== daño

        /// <summary>Golpe en el NÚCLEO (lo llama <see cref="HomunculusCore"/>): pasa la vida del jefe pero completo.</summary>
        public HitResult HitCore(DamageInfo info)
        {
            if (!CoreTargetable) return HitResult.Ignored;
            coreHit = true;
            HitResult r;
            try { r = health.ApplyDamage(info); }
            finally { coreHit = false; }
            if (r.Landed)
            {
                coreFlash = 1f;
                if (!toldCore)
                {
                    toldCore = true;
                    FloatingText.Spawn(CorePosition + Vector2.up * 0.9f, "¡NÚCLEO!", new Color(1f, 0.85f, 1f), 0.8f);
                }
            }
            return r;
        }

        /// <summary>Multiplicador de cada golpe: núcleo completo (doble si está abierto), cuerpo a la mitad, resistido a un cuarto.</summary>
        private float ScaleDamage(DamageInfo info)
        {
            float k = 1f;
            if (resisted != null && phase >= 2 && info.medication == resisted)
            {
                k *= ResistFactor;
                if (resistPopCooldown <= 0f)
                {
                    resistPopCooldown = 0.8f;
                    FloatingText.Spawn(info.sourcePosition + Vector2.up * 0.6f, "¡RESISTE!", new Color(0.8f, 0.8f, 0.85f), 0.7f);
                    DialogueEvents.Raise(Speaker, "resiste", transform);
                }
            }
            if (phase >= 4) return k;   // colapso: el núcleo está expuesto, todo cuenta
            if (coreHit) return k * (coreOpen > 0f ? 2f : 1f);
            return k * BodyFactor;
        }

        private void OnHit(DamageInfo info, HitResult result)
        {
            if (!result.Landed || info.medication == null) return;
            dealt.TryGetValue(info.medication, out float d);
            dealt[info.medication] = d + result.damageDealt;
        }

        /// <summary>
        /// RESISTENCIA: el medicamento con el que más daño le hiciste desde la última revisión pasa a "resistido". Si casi
        /// no se usó nada, se queda la de antes.
        /// </summary>
        private void EvaluateResistance(bool initial)
        {
            MedicationData best = null;
            float bestDamage = 0f;
            foreach (KeyValuePair<MedicationData, float> kv in dealt)
                if (kv.Key != null && kv.Value > bestDamage) { best = kv.Key; bestDamage = kv.Value; }
            dealt.Clear();
            if (initial) nextResistCheck = Time.time + 30f;
            if (best == null && initial)
            {
                PlayerController p = PlayerController.Current;
                if (p != null && p.Shooter != null) best = p.Shooter.Current;
            }
            if (best == null || best == resisted) return;
            if (!initial && bestDamage < 40f) return;
            resisted = best;
            RefreshName();
            string name = resisted.displayName.ToUpperInvariant();
            FloatingText.Spawn(CorePosition + Vector2.up * 1.4f, $"RESISTE: {name}", resisted.color, 0.9f, 1.8f);
            sfx.Play("Resiste", CorePosition, 0.9f);
            if (!toldResist)
            {
                toldResist = true;
                GameplayEvents.RaiseMessage($"NODO: Se adaptó a tu medicina: ya casi no le hace el {name}. ¡Cambia de tratamiento! (Se vuelve a adaptar cada rato al que más uses.)");
            }
            else GameplayEvents.RaiseMessage($"NODO: ¡Mutó otra vez! Ahora resiste el {name}.");
        }

        private void TryContact()
        {
            if (contactCooldown > 0f) return;
            int i = phase - 1;
            Vector2 c = (Vector2)transform.position + BodyOffset[i];
            Vector2 size = BodySize[i] * 0.85f;
            if (FinalFX.HitPlayer(new Rect(c - size * 0.5f, size), contactDamage, 9f, c, DamageKind.Contact))
                contactCooldown = 1f;
        }

        private void OnDied(EnemyHealth _)
        {
            StopFight();
            state = State.Dead;
            ClearHazards();
            foreach (TumorVessel v in vessels) if (v != null) v.Retract();
            vessels.Clear();
            if (orb != null) { Destroy(orb.gameObject); orb = null; }
            if (meter != null) meter.Hide();
            if (coreGlow != null) coreGlow.enabled = false;
            if (resistIcon != null) resistIcon.transform.parent.gameObject.SetActive(false);
            fitting = false;
            if (death != null && death.Length > 0)
            {
                Play(death, 8f, false);
                health.DeathAnimTime = death.Length / 8f + 0.6f;
            }
            else health.DeathAnimTime = 1.2f;
            StartCoroutine(DeathFX());
            GameplayEvents.RaiseBossEnded();
        }

        private IEnumerator DeathFX()
        {
            Vector2 core = CorePosition;   // (su grito de muerte lo hace sonar EnemyHealth)
            for (int i = 0; i < 8; i++)
            {
                ParticleFX.Play(ParticleFX.Kind.Explosion, core, FinalFX.Formula[i % 4], 12);
                yield return new WaitForSeconds(0.12f);
            }
            // El cuadro 9 de la hoja: la gran explosión.
            ParticleFX.Explosion(core, Color.white);
            ParticleFX.Explosion(core, FinalFX.Nucleus);
            ScreenFeedback.Blast(1f);
            FinalFX.Shake(0.6f, 0.6f);
            sfx.Play("Estalla", core);
        }

        /// <summary>Quita todo lo suelto de los ataques (clones, tentáculos, células, olas, necrosis y pedazos).</summary>
        private static void ClearHazards()
        {
            HomunculusClone.ClearAll();
            HomunculusTentacle.ClearAll();
            CellSpit.ClearAll();
            CoughWave.ClearAll();
            NecrosisPatch.ClearAll();
            FallingChunk.ClearAll();
        }

        // ================================================================== dibujo

        private Sprite[] IdleOf(int p) => p == 1 ? idle1 : p == 2 ? idle2 : p == 3 ? idle3 : idle4;

        private void PlayIdle()
        {
            Sprite[] frames = IdleOf(phase);
            if (frames != null && frames.Length > 0) Play(frames, phase == 4 ? 7f : 8f, true);
        }

        private void Show(Sprite s)
        {
            if (s != null) Play(new[] { s }, 1f, true);
        }

        /// <summary>Pasa cuadros. 'from' = desde qué cuadro empieza; sin bucle se queda en el último.</summary>
        private void Play(Sprite[] frames, float fps, bool loop, int loopFromFrame = 0, int from = 0)
        {
            if (frames == null || frames.Length == 0) return;
            clip = frames;
            clipFps = Mathf.Max(0.1f, fps);
            clipLoop = loop;
            loopFrom = Mathf.Clamp(loopFromFrame, 0, frames.Length - 1);
            clipStart = Time.time - Mathf.Clamp(from, 0, frames.Length - 1) / clipFps;
        }

        private void AnimateArt()
        {
            if (art == null || clip == null || clip.Length == 0) return;
            int n = clip.Length;
            int i = (int)((Time.time - clipStart) * clipFps);
            if (i >= n) i = clipLoop ? loopFrom + (i - n) % Mathf.Max(1, n - loopFrom) : n - 1;
            Sprite s = clip[Mathf.Clamp(i, 0, n - 1)];
            if (art.sprite != s) art.sprite = s;

            if (fitting)
            {
                // Transformación: el dibujo se ajusta poco a poco para que el primer y el último cuadro coincidan con las fases.
                float k = n > 1 ? Mathf.Clamp01((float)i / (n - 1)) : 1f;
                float s0 = fit.x > 0f ? fit.x : 1f, s1 = fit.y > 0f ? fit.y : 1f;
                art.transform.localScale = Vector3.one * Mathf.Lerp(s0, s1, k);
                art.transform.localPosition = new Vector3(fit.z * k, fit.w * k, 0f);
            }

        }

        private void UpdateCoreGlow()
        {
            if (coreGlow == null) return;
            bool show = state == State.Fighting || state == State.OmegaReady || state == State.Rising;
            float a = !show ? 0f : coreOpen > 0f ? 0.75f + Mathf.Sin(t * 14f) * 0.2f : 0.28f + Mathf.Sin(t * 3f) * 0.08f;
            a = Mathf.Max(a, coreFlash * 0.9f);
            if (state == State.OmegaReady) a = 0.7f + Mathf.Sin(t * 10f) * 0.25f;
            Color c = coreGlow.color;
            c.a = a;
            coreGlow.color = c;
            float s = 2f + (coreOpen > 0f ? 0.8f : 0f) + coreFlash * 0.8f + (state == State.OmegaReady ? 1.2f : 0f);
            coreGlow.transform.localScale = Vector3.one * s;
            coreRoot.localPosition = new Vector3(CoreOffset[phase - 1].x, CoreOffset[phase - 1].y, 0f);
        }

        private void UpdateResistIcon()
        {
            if (resistIcon == null) return;
            GameObject icon = resistIcon.transform.parent.gameObject;
            bool show = resisted != null && phase >= 2 && (state == State.Fighting || state == State.Metastasis || state == State.Transforming);
            if (icon.activeSelf != show) icon.SetActive(show);
            if (!show) return;
            resistIcon.color = resisted.color;
            resistHalf.color = Color.Lerp(resisted.color, Color.white, 0.55f);
            icon.transform.localScale = Vector3.one * (1f + Mathf.Sin(t * 5f) * 0.06f);
        }
    }
}
