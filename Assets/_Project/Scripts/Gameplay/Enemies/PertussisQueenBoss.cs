using System;
using System.Collections.Generic;
using HealingKnight.Core.Damage;
using HealingKnight.Gameplay.Audio;
using HealingKnight.Gameplay.CameraSystem;
using HealingKnight.Gameplay.Combat;
using HealingKnight.Gameplay.Dialogue;
using HealingKnight.Gameplay.Effects;
using HealingKnight.Gameplay.Level;
using HealingKnight.Gameplay.Movement;
using HealingKnight.Gameplay.Player;
using UnityEngine;

namespace HealingKnight.Gameplay.Enemies
{
    /// <summary>
    /// BORDETELLA — LA REINA DE LA TOSFERINA (V2), jefa de la Tráquea (Arena_Reina). Bacteria: se trata con antibiótico
    /// (tabla de efectividad de siempre). Levita y ataca con fenómenos respiratorios; el hielo es la representación
    /// fantástica de sus toxinas paralizantes (no un efecto biológico literal).
    ///  1) TOS REAL: inhala y suelta una ráfaga de aire comprimido hacia Knight (cuadro 3).
    ///  2) TOS COMPULSIVA: 3 / 5 / 7 ráfagas (cuadros 2, 4 y 5 de cada vuelta) a alturas distintas: bajas (salta),
    ///     altas (quédate en el piso) y dirigidas (muévete). Un contador corta justo en la cantidad de la fase.
    ///  3) ALIENTO CRIOTÓXICO: carga 1.2 s (corona brillando), FIJA la dirección y suelta un cono de 7 u / 35° durante 1 s.
    ///     Daña una vez y PARALIZA 1.5 s (inmunidad 5 s); el escudo lo bloquea y una pared o plataforma lo tapa.
    ///  4) TRÁQUEA PARALIZADA (fase 2+): 3-4 zonas de niebla con aviso que frenan 60 % durante 5 s (sin daño).
    ///  5) GRAN ESTORNUDO (fase 2+): desde un extremo, 1.8 s de aviso, onda enorme a ras de piso (sáltala o súbete a
    ///     una plataforma); después cae agotada.
    /// AGOTAMIENTO: baja al piso, jadea y recibe 150 % (2.5 / 3 / 3.5 s). Fases: 60 % y 25 % (una vez cada una).
    /// Un solo sistema (este script) dibuja a la Reina y la mueve; los ataques se disparan una vez por evento de animación
    /// aunque se salten cuadros; todo avanza con Time.deltaTime (pausa); la muerte tiene prioridad absoluta.
    /// </summary>
    [RequireComponent(typeof(EnemyHealth))]
    public class PertussisQueenBoss : MonoBehaviour, IBossPortrait
    {
        private enum State
        {
            Intro, Idle, Hurt, HoverMovement,
            Inhale, FrontalCough, CoughFit,
            CryotoxicCharge, CryotoxicBreath, ToxicMistRelease,
            SneezeAnticipation, GreatSneeze,
            Descend, Exhausted, Recover,
            Phase2Transition, Phase3Transition,
            DeathCollapse, DeathDissolution, Defeated
        }

        private enum Step { Move, FrontCough, CoughFit, Exhaust, Breath, Mist, Sneeze }
        private enum Lane { Low, High, Aimed }

        // ------------------------------------------------------------------ Inspector (balance)
        [Header("General")]
        [SerializeField] private string bossName = "BORDETELLA — LA REINA DE LA TOSFERINA";
        [SerializeField] private string mobileBossName = "REINA DE LA TOSFERINA";
        [Tooltip("Alto de la Reina (unidades). Knight mide ~1.26: 4.4 ≈ 3.5 veces su altura.")]
        [SerializeField] private float queenHeight = 4.4f;
        [SerializeField, Range(0.1f, 0.95f)] private float phaseTwoAt = 0.6f, phaseThreeAt = 0.25f;
        [Tooltip("Altura de la parte de abajo del cuerpo al levitar (Knight pasa por debajo saltando).")]
        [SerializeField] private float hoverHeight = 1.2f, highHoverHeight = 2.6f;
        [SerializeField] private float moveSpeed = 3.2f, contactDamage = 10f;
        [SerializeField] private float idleTimePhase1 = 0.8f, idleTimePhase2 = 0.6f, idleTimePhase3 = 0.45f;

        [Header("Ataque 1 — Tos real")]
        [SerializeField] private float frontWindup = 0.8f, frontDamage = 12f, gustSpeed = 9f, gustKnockback = 6f, gustLife = 2f;

        [Header("Ataque 2 — Tos compulsiva")]
        [SerializeField] private int fitCountPhase1 = 3, fitCountPhase2 = 5, fitCountPhase3 = 7;
        [SerializeField] private float fitDamage = 8f;
        [Tooltip("Cuadros por segundo de la animación (cada vuelta suelta hasta 3 ráfagas: cuadros 2, 4 y 5).")]
        [SerializeField] private float fitFpsPhase1 = 5f, fitFpsPhase2 = 6f, fitFpsPhase3 = 7.5f;
        [SerializeField] private float fitSpeedPhase1 = 9f, fitSpeedPhase2 = 10.5f, fitSpeedPhase3 = 12f;

        [Header("Ataque 3 — Aliento criotóxico")]
        [SerializeField] private float breathCharge = 1.2f, breathDuration = 1f, breathDamage = 8f, breathRange = 7f;
        [SerializeField, Range(10f, 80f)] private float breathAngle = 35f;
        [SerializeField] private float paralysisTime = 1.5f, paralysisImmunity = 5f;
        [Tooltip("Tras paralizar a Knight, la Reina no empieza otro ataque dañino durante este tiempo extra.")]
        [SerializeField] private float safetyAfterParalysis = 1.5f;

        [Header("Ataque 4 — Tráquea paralizada (fase 2+)")]
        [SerializeField] private int mistZonesPhase2 = 3, mistZonesPhase3 = 4;
        [SerializeField] private float mistDuration = 5f, mistWarning = 0.75f, mistWidth = 3f;
        [Tooltip("Multiplicador de velocidad dentro de la niebla (0.4 = 60 % más lento).")]
        [SerializeField, Range(0.1f, 1f)] private float mistSlow = 0.4f;

        [Header("Ataque 5 — Gran estornudo (fase 2+)")]
        [SerializeField] private float sneezeWindup = 1.8f, sneezeDamage = 20f, sneezeSpeed = 13f, sneezeKnockback = 12f;
        [Tooltip("Alto de la onda: Knight se salva arriba de las plataformas o con buen salto.")]
        [SerializeField] private float sneezeHeight = 3.2f;

        [Header("Agotamiento respiratorio")]
        [SerializeField] private float exhaustPhase1 = 2.5f, exhaustPhase2 = 3f, exhaustPhase3 = 3.5f;
        [SerializeField] private float exhaustedDamageTaken = 1.5f;

        [Header("Dibujo (el SpriteRenderer del prefab)")]
        [SerializeField] private SpriteRenderer art;

        /// <summary>Carpeta de sus sonidos (Audio/Resources/SFX): viento, silbido de tos ferina y hielo.</summary>
        public const string Bank = "Jefe_TosFerina";

        // ------------------------------------------------------------------ arte
        private const string Art = "TosferinaV2/";
        private static readonly Dictionary<string, Sprite[]> cache = new Dictionary<string, Sprite[]>();
        private Sprite[] fallback, entrada, idle, move, inhale, frontal, fit, charge, breath, mist, sneezePrep, sneezeAtk,
            pant, recover, hurtClip, phase2Clip, phase3Clip, enragedIdle, death,
            fxGust, fxBreath, fxSneeze, fxMist, fxCrystal, fxShatter;

        // ------------------------------------------------------------------ estado
        private EnemyHealth health;
        private BossSfx sfx;
        private Hurtbox hurtbox;
        private Transform fxRoot;
        private SpriteRenderer cone;
        private readonly List<QueenGust> gusts = new List<QueenGust>();
        private readonly List<QueenSneezeWave> waves = new List<QueenSneezeWave>();
        private readonly List<QueenMistZone> zones = new List<QueenMistZone>();
        private readonly List<Step> plan = new List<Step>();

        private State state;
        private float stateTime, stateDuration, floor, minX, maxX, contactCooldown, safeUntil, coneTime;
        private int phase = 1, cycle, fitShots, fitIndex;
        private bool pending2, pending3, done2, done3, bossBarOpen, cleanedUp, hurtPlaying, breathHit, coneOn, grounded;
        private int facing = -1;
        private Vector2 moveFrom, moveTo, breathDir;
        private Action afterMove;

        // reproductor de cuadros (único dueño de 'art')
        private Sprite[] clip;
        private float clipFps = 6f, clipTime;
        private bool clipLoop;
        private int frameOffset;
        private readonly bool[] eventFired = new bool[8];

        private float Scale => queenHeight / 4.4f;
        private float Height => queenHeight;
        private Color PhaseTint => phase == 3 ? new Color(0.86f, 0.8f, 0.97f) : phase == 2 ? new Color(0.86f, 0.94f, 1f) : Color.white;

        public Sprite Portrait => art != null ? art.sprite : null;

        // ================================================================== ciclo de vida

        private void Awake()
        {
            health = GetComponent<EnemyHealth>();
            hurtbox = GetComponent<Hurtbox>();
            sfx = BossSfx.For(this, Bank);
        }

        private void OnEnable()
        {
            health.Died += OnDied;
            health.Hit += OnHit;
        }

        private void OnDisable()
        {
            health.Died -= OnDied;
            health.Hit -= OnHit;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => cache.Clear();

        private void Start()
        {
            floor = transform.position.y;
            if (WalkableArea.IsLocked) { minX = WalkableArea.MinX; maxX = WalkableArea.MaxX; }
            else { minX = transform.position.x - 12f; maxX = transform.position.x + 12f; }

            LoadArt();
            BuildArt();
            health.DamageScale = _ => DamageTaken();
            health.DeathAnimTime = 1.85f;   // 12 cuadros de muerte antes del desvanecido genérico

            transform.position = new Vector2(Mathf.Clamp(transform.position.x, minX + 2f, maxX - 2f), HoverY(hoverHeight));
            FacePlayer();
            Play(entrada, 6f, false);
            Enter(State.Intro);

            GameplayEvents.RaiseBossStarted(Application.isMobilePlatform ? mobileBossName : bossName, health);   // abre la presentación
            bossBarOpen = true;
            sfx.Play("Entra");
            Render();
        }

        private void LoadArt()
        {
            fallback = Folder("Idle");
            if (fallback == null)
            {
                fallback = art != null && art.sprite != null ? new[] { art.sprite } : new Sprite[] { CodeSprites.Circle };
                Debug.LogWarning("[PertussisQueenBoss] Falta el arte de Resources/TosferinaV2: se usa el dibujo anterior.");
            }
            idle = fallback;
            entrada = Get("Entrada");
            move = Get("Movimiento");
            inhale = Get("Inhalacion");
            frontal = Get("TosFrontal");
            fit = Get("TosCompulsiva");
            charge = Get("CargaCriotoxica");
            breath = Get("AlientoParalizante");
            mist = Get("LiberarNiebla");
            sneezePrep = Get("EstornudoPreparacion");
            sneezeAtk = Get("EstornudoAtaque");
            pant = Get("Jadeo");
            recover = Get("Recuperacion");
            hurtClip = Folder("Dano");
            phase2Clip = Get("Fase2");
            phase3Clip = Get("Fase3");
            enragedIdle = Get("IdleEnfurecido");
            death = Get("Muerte");
            fxGust = Folder("Efectos", "EfectoTosFrontal");
            fxBreath = Folder("Efectos", "EfectoAlientoCriotoxico");
            fxSneeze = Folder("Efectos", "EfectoGranEstornudo");
            fxMist = Folder("Efectos", "EfectoNieblaToxica");
            fxCrystal = Folder("Efectos", "EfectoCristalizacion");
            fxShatter = Folder("Efectos", "EfectoRupturaCristales");
        }

        private Sprite[] Get(string folder)
        {
            Sprite[] frames = Folder(folder);
            if (frames != null) return frames;
            Debug.LogWarning($"[PertussisQueenBoss] Falta Resources/{Art}{folder}: se usa el reposo en su lugar.");
            return fallback;
        }

        /// <summary>Cuadros de una carpeta (ordenados: _00, _01...), cargados una sola vez.</summary>
        private static Sprite[] Folder(string folder, string prefix = null)
        {
            string key = folder + "|" + prefix;
            if (cache.TryGetValue(key, out Sprite[] found)) return found;
            Sprite[] all = Resources.LoadAll<Sprite>(Art + folder);
            if (prefix != null) all = Array.FindAll(all, s => s.name.StartsWith(prefix, StringComparison.Ordinal));
            Array.Sort(all, (a, b) => string.CompareOrdinal(a.name, b.name));
            Sprite[] result = all.Length > 0 ? all : null;
            cache[key] = result;
            return result;
        }

        private void BuildArt()
        {
            if (art == null) art = CodeSprites.Add(transform, idle[0], Color.white, 28, Vector2.zero, Vector2.one, "Dibujo");
            // Un solo dueño del dibujo: los demás SpriteRenderer del prefab anterior se apagan.
            foreach (SpriteRenderer r in GetComponentsInChildren<SpriteRenderer>(true)) if (r != art) r.enabled = false;
            Transform v = art.transform.parent;
            if (v != null && v != transform) { v.localPosition = Vector3.zero; v.localScale = Vector3.one; v.localRotation = Quaternion.identity; }
            health.SetFlashRenderers(art);

            fxRoot = new GameObject("Efectos de la Reina de la Tosferina").transform;   // fuera de la Reina: no se mueven con ella
            for (int i = 0; i < 10; i++) gusts.Add(new QueenGust(fxRoot, fxGust, 45));
            waves.Add(new QueenSneezeWave(fxRoot, fxSneeze, 46));
            for (int i = 0; i < Mathf.Max(mistZonesPhase2, mistZonesPhase3); i++) zones.Add(new QueenMistZone(fxRoot, fxMist, 3));
            if (fxBreath != null)
            {
                cone = CodeSprites.Add(fxRoot, fxBreath[0], Color.white, 44, Vector2.zero, Vector2.one, "Aliento criotóxico");
                cone.enabled = false;
            }
        }

        // ================================================================== reproductor de cuadros

        private void Play(Sprite[] frames, float fps, bool loop, int startOffset = 0)
        {
            clip = frames;
            clipFps = Mathf.Max(0.1f, fps);
            clipLoop = loop;
            clipTime = 0f;
            frameOffset = startOffset;
            Array.Clear(eventFired, 0, eventFired.Length);
        }

        private int ClipLength => Mathf.Max(1, clip.Length - frameOffset);
        private int RawFrame => Mathf.FloorToInt(clipTime * clipFps);
        private int Frame => clipLoop ? RawFrame % ClipLength : Mathf.Min(ClipLength - 1, RawFrame);
        private bool ClipDone => !clipLoop && clipTime >= ClipLength / clipFps;
        private int Loops => clipLoop ? RawFrame / ClipLength : 0;

        /// <summary>true UNA vez cuando la animación llega o se pasa del cuadro (contado desde 1). slot = evento distinto.</summary>
        private bool AnimEvent(int frame1Based, int slot = 0)
        {
            if (eventFired[slot]) return false;
            if (Frame < frame1Based - 1 && !ClipDone) return false;
            eventFired[slot] = true;
            return true;
        }

        private Sprite CurrentSprite => clip[Mathf.Clamp(frameOffset + Frame, 0, clip.Length - 1)];

        /// <summary>Del pivote (centro del cuerpo) a la corona y a lo más bajo, en unidades.</summary>
        private Vector2 Body(Sprite s)
        {
            float ppu = Mathf.Max(1f, s.pixelsPerUnit);
            if (TosferinaV2Metrics.Body.TryGetValue(s.name, out var m)) return new Vector2(m.top / ppu, m.bottom / ppu) * Scale;
            return new Vector2(s.bounds.extents.y, s.bounds.extents.y) * Scale;
        }

        private void Render()
        {
            if (art == null || clip == null || clip.Length == 0) return;
            Sprite s = CurrentSprite;
            art.sprite = s;
            art.flipX = facing < 0;
            art.color = PhaseTint;
            art.transform.localScale = new Vector3(Scale, Scale, 1f);
            art.transform.localPosition = Vector3.zero;
            // Cuando está en el piso (agotada, muerte), el cuerpo se apoya: el pivote sube lo que mide hacia abajo.
            if (grounded) transform.position = new Vector2(transform.position.x, floor + Body(s).y);
            if (hurtbox != null && hurtbox.enabled)
                hurtbox.SetBox(Vector2.zero, new Vector2(Height * 0.34f, Height * 0.8f));   // cuerpo, sin manto ni corona completos
        }

        // ================================================================== máquina de estados

        private void Enter(State next, float seconds = 0f)
        {
            state = next;
            stateTime = 0f;
            stateDuration = seconds;
        }

        private float Progress => stateDuration > 0f ? Mathf.Clamp01(stateTime / stateDuration) : 1f;

        private void Update()
        {
            if (state == State.Defeated) return;
            float dt = Time.deltaTime;
            stateTime += dt;
            clipTime += dt;
            if (contactCooldown > 0f) contactCooldown -= dt;

            PlayerController player = PlayerController.Current;
            if (state == State.DeathCollapse || state == State.DeathDissolution) UpdateDeath();
            else UpdateCombat(dt, player);

            foreach (QueenGust g in gusts) g.Tick(dt, player);
            foreach (QueenSneezeWave w in waves) w.Tick(dt, player);
            foreach (QueenMistZone z in zones) z.Tick(dt, player);
            UpdateCone(dt, player);
            Render();
        }

        private void UpdateCombat(float dt, PlayerController player)
        {
            if (!done2 && health.Health01 <= phaseTwoAt) pending2 = true;
            if (!done3 && health.Health01 <= phaseThreeAt) pending3 = true;
            bool hovering = !grounded && state != State.Descend;
            if (hovering) Bob(dt);
            TryContact(player);

            switch (state)
            {
                case State.Intro:
                    if (ClipDone) BeginIdle();
                    break;

                case State.Idle:
                    if (stateTime >= stateDuration) NextStep();
                    break;

                case State.Hurt:
                    if (ClipDone) { hurtPlaying = false; state = State.Idle; PlayIdle(); }
                    break;

                case State.HoverMovement:
                {
                    float k = Progress;
                    sfx.Hold("Vuela", 0.45f, phase == 3 ? 1.15f : 1f);
                    Vector2 p = Vector2.Lerp(moveFrom, moveTo, Mathf.SmoothStep(0f, 1f, k));
                    transform.position = new Vector2(p.x, p.y);
                    facing = moveTo.x >= moveFrom.x ? 1 : -1;
                    if (k >= 1f) { Action next = afterMove; afterMove = null; FacePlayer(); if (next != null) next(); else BeginIdle(); }
                    break;
                }

                // ---------------------------------------------------------- 1) tos real
                case State.Inhale:
                    if (ClipDone)
                    {
                        Play(frontal, phase == 3 ? 14f : 12f, false);
                        Enter(State.FrontalCough);
                    }
                    break;

                case State.FrontalCough:
                    if (AnimEvent(3))
                    {
                        Vector2 mouth = Mouth();
                        Vector2 dir = AimAt(player, mouth, 35f);
                        LaunchGust(mouth, dir, float.NaN, gustSpeed * (phase == 3 ? 1.15f : 1f), frontDamage, gustKnockback, 2.4f);
                        sfx.Play("Rafaga", mouth, 1f, phase == 3 ? 1.08f : 1f);
                        Shake(0.12f, 0.15f);
                        transform.position += new Vector3(-facing * 0.25f, 0f, 0f);   // retrocede por el esfuerzo
                    }
                    if (ClipDone) StepDone();
                    break;

                // ---------------------------------------------------------- 2) tos compulsiva
                case State.CoughFit:
                {
                    int target = phase == 3 ? fitCountPhase3 : phase == 2 ? fitCountPhase2 : fitCountPhase1;
                    // Cada vuelta tiene 3 expulsiones (cuadros 2, 4 y 5); el contador corta en la cantidad exacta.
                    int loop = Loops;
                    if (loop != fitIndex) { fitIndex = loop; Array.Clear(eventFired, 0, eventFired.Length); }
                    if (fitShots < target && AnimEvent(2, 0)) FitShot(player);
                    if (fitShots < target && AnimEvent(4, 1)) FitShot(player);
                    if (fitShots < target && AnimEvent(5, 2)) FitShot(player);
                    if (fitShots >= target && Frame >= ClipLength - 1) StepDone();
                    break;
                }

                // ---------------------------------------------------------- 3) aliento criotóxico
                case State.CryotoxicCharge:
                    if (ClipDone)
                    {
                        // La dirección se FIJA aquí y ya no sigue a Knight durante la emisión.
                        breathDir = AimAt(player, Mouth(), 75f);
                        Play(breath, 8f, false);
                        Enter(State.CryotoxicBreath);
                    }
                    break;

                case State.CryotoxicBreath:
                    if (AnimEvent(3))
                    {
                        coneOn = true;
                        coneTime = 0f;
                        breathHit = false;
                        sfx.Play("Aliento", Mouth());
                        DialogueEvents.Raise(health, "aliento");
                    }
                    if (coneOn) sfx.Hold("Ventisca", 0.8f);
                    // La pose de expulsión se sostiene mientras dura el aliento.
                    if (coneOn && Frame >= 3) clipTime = Mathf.Min(clipTime, 3.99f / clipFps);
                    if (coneOn && coneTime >= breathDuration) { coneOn = false; clipTime = 4f / clipFps; }
                    if (!coneOn && eventFired[0] && ClipDone) StepDone();
                    break;

                // ---------------------------------------------------------- 4) niebla
                case State.ToxicMistRelease:
                    if (AnimEvent(4)) ReleaseMist(player);
                    if (ClipDone) StepDone();
                    break;

                // ---------------------------------------------------------- 5) gran estornudo
                case State.SneezeAnticipation:
                    if (ClipDone)
                    {
                        Play(sneezeAtk, 12f, false);
                        Enter(State.GreatSneeze);
                    }
                    break;

                case State.GreatSneeze:
                    if (AnimEvent(3))
                    {
                        QueenSneezeWave w = waves[0];
                        float fromX = transform.position.x + facing * Height * 0.25f;
                        w.Launch(fromX, facing, floor, sneezeHeight, sneezeSpeed, sneezeDamage, sneezeKnockback, minX, maxX);
                        sfx.Play("Estornudo", Mouth());
                        Shake(0.25f, 0.25f);
                        DialogueEvents.Raise(health, "achu");
                        foreach (QueenGust g in gusts) g.Dissipate();
                    }
                    if (ClipDone) StartExhaust();   // pierde el equilibrio y cae agotada
                    break;

                // ---------------------------------------------------------- agotamiento
                case State.Descend:
                {
                    float k = Progress;
                    transform.position = Vector2.Lerp(moveFrom, moveTo, k * k);
                    if (k >= 1f)
                    {
                        grounded = true;   // desde aquí Knight la alcanza: empieza el ×1.5
                        Play(pant, 5f, true);
                        Enter(State.Exhausted, phase == 3 ? exhaustPhase3 : phase == 2 ? exhaustPhase2 : exhaustPhase1);
                        sfx.Play("Agotada");
                        DialogueEvents.Raise(health, "agotada");
                    }
                    break;
                }

                case State.Exhausted:
                    sfx.Idle("Jadea", 0.85f, 1.2f, 0.7f);
                    if (stateTime >= stateDuration)
                    {
                        Play(recover, 8f, false);
                        Enter(State.Recover);
                        sfx.Play("Recupera", 0.8f);
                    }
                    break;

                case State.Recover:
                    if (ClipDone)
                    {
                        grounded = false;
                        MoveTo(new Vector2(transform.position.x, HoverY(hoverHeight)), StepDone, 0.6f);   // vuelve a levitar; aquí se revisan las fases
                    }
                    break;

                // ---------------------------------------------------------- fases
                case State.Phase2Transition:
                    if (ClipDone)
                    {
                        phase = 2;
                        if (pending3 && !done3) { StartPhaseTransition(3); break; }
                        BeginIdle();
                    }
                    break;

                case State.Phase3Transition:
                    if (ClipDone) { phase = 3; BeginIdle(); }
                    break;
            }
        }

        private void Bob(float dt)
        {
            if (state == State.HoverMovement || grounded) return;
            Vector3 p = transform.position;
            p.y += Mathf.Cos(Time.time * 2.4f) * 0.12f * dt * 2.4f;   // levita
            transform.position = p;
        }

        // ================================================================== plan de combate

        private void BeginIdle()
        {
            state = State.Idle;
            stateTime = 0f;
            stateDuration = phase == 3 ? idleTimePhase3 : phase == 2 ? idleTimePhase2 : idleTimePhase1;
            PlayIdle();
        }

        private void PlayIdle()
        {
            if (phase == 3) Play(enragedIdle, 9f, true);
            else Play(idle, 6f, true);
        }

        /// <summary>Un paso terminó. Las fases se cambian aquí: nunca a media animación ni quitando una ventana vulnerable.</summary>
        private void StepDone()
        {
            if (pending2 && !done2) { StartPhaseTransition(2); return; }
            if (pending3 && !done3) { StartPhaseTransition(3); return; }
            BeginIdle();
        }

        private void StartPhaseTransition(int to)
        {
            plan.Clear();
            if (to == 2) { done2 = true; pending2 = false; } else { done3 = true; pending3 = false; }
            if (grounded) { grounded = false; transform.position = new Vector2(transform.position.x, HoverY(hoverHeight)); }
            Play(to == 2 ? phase2Clip : phase3Clip, 6f, false);
            Enter(to == 2 ? State.Phase2Transition : State.Phase3Transition);
            DialogueEvents.Raise(health, to == 2 ? "fase2" : "fase3");
            sfx.Play("Enfurece", 1f, to == 2 ? 1f : 0.88f);
            sfx.Play("Corona_Cruje", 0.8f);   // la corona se agrieta
            Shake(0.12f, 0.6f);
        }

        private void NextStep()
        {
            if (plan.Count == 0) BuildCycle();
            Step step = plan[0];
            // Intervalo de seguridad después de paralizar a Knight: espera antes de otro ataque dañino.
            if (step != Step.Move && step != Step.Exhaust && Time.time < safeUntil)
            {
                stateDuration = stateTime + (safeUntil - Time.time);
                return;
            }
            plan.RemoveAt(0);
            switch (step)
            {
                case Step.Move: StartMove(); break;
                case Step.FrontCough: StartFrontCough(); break;
                case Step.CoughFit: StartCoughFit(); break;
                case Step.Exhaust: StartExhaust(); break;
                case Step.Breath: StartBreath(); break;
                case Step.Mist: StartMist(); break;
                case Step.Sneeze: StartSneeze(); break;
            }
        }

        /// <summary>Patrones fijos por fase (se pueden aprender), con un poco de alternancia en la fase 2.</summary>
        private void BuildCycle()
        {
            cycle++;
            switch (phase)
            {
                case 1:
                    plan.AddRange(new[] { Step.Move, Step.FrontCough, Step.CoughFit, Step.Exhaust, Step.Breath });
                    break;
                case 2:
                    plan.Add(Step.Move);
                    plan.Add(Step.CoughFit);
                    if (cycle % 2 == 0) { plan.Add(Step.Mist); plan.Add(Step.Breath); }
                    else { plan.Add(Step.Breath); plan.Add(Step.Mist); }
                    plan.Add(Step.Sneeze);   // después cae agotada 3 s
                    break;
                default:
                    plan.AddRange(new[] { Step.FrontCough, Step.CoughFit, Step.Exhaust, Step.Breath, Step.Mist, Step.Sneeze });
                    break;
            }
        }

        // ---------------------------------------------------------- movimiento
        private float HoverY(float bottomHeight) => floor + bottomHeight + Body(idle[0]).y;

        private float ClampX(float x) => Mathf.Clamp(x, minX + Height * 0.35f, maxX - Height * 0.35f);

        private void FacePlayer()
        {
            PlayerController p = PlayerController.Current;
            if (p != null) facing = p.Position.x >= transform.position.x ? 1 : -1;
        }

        /// <summary>Se desliza levitando a un punto (transición visible; nunca se teletransporta).</summary>
        private void MoveTo(Vector2 target, Action then, float minSeconds = 0.5f)
        {
            moveFrom = transform.position;
            moveTo = new Vector2(ClampX(target.x), target.y);
            afterMove = then;
            Play(move, 8f, true);
            Enter(State.HoverMovement, Mathf.Max(minSeconds, Vector2.Distance(moveFrom, moveTo) / Mathf.Max(0.5f, moveSpeed)));
        }

        private void StartMove()
        {
            // Reposicionamiento: a un tercio de la arena, del lado contrario a Knight (le deja espacio para reaccionar).
            PlayerController p = PlayerController.Current;
            float mid = (minX + maxX) * 0.5f;
            bool playerLeft = p == null || p.Position.x < mid;
            float x = Mathf.Lerp(minX, maxX, playerLeft ? 0.7f : 0.3f);
            MoveTo(new Vector2(x, HoverY(phase >= 2 ? highHoverHeight : hoverHeight)), null);
        }

        // ---------------------------------------------------------- 1) tos real
        private void StartFrontCough()
        {
            FacePlayer();
            Play(inhale, inhale.Length / Mathf.Max(0.1f, frontWindup * (phase == 3 ? 0.75f : 1f)), false);   // inhala ~0.8 s
            Enter(State.Inhale);
            sfx.Charge("Inhala", ClipLength / clipFps + 2f / (phase == 3 ? 14f : 12f), 0.9f);   // hasta el cuadro en que tose
            DialogueEvents.Raise(health, "tos");
        }

        private Vector2 Mouth()
        {
            Vector2 b = Body(CurrentSprite);
            return (Vector2)transform.position + new Vector2(facing * Height * 0.08f, b.x - Height * 0.27f);
        }

        /// <summary>Hacia Knight, pero sin pasarse de 'maxAngle' grados respecto a la horizontal.</summary>
        private Vector2 AimAt(PlayerController player, Vector2 from, float maxAngle)
        {
            Vector2 to = player != null ? player.Position + Vector2.up * 0.6f : from + new Vector2(facing, 0f);
            Vector2 d = to - from;
            if (Mathf.Abs(d.x) < 0.5f) d.x = facing * 0.5f;
            facing = d.x >= 0f ? 1 : -1;
            float a = Mathf.Clamp(Mathf.Atan2(d.y, Mathf.Abs(d.x)) * Mathf.Rad2Deg, -maxAngle, maxAngle) * Mathf.Deg2Rad;
            return new Vector2(facing * Mathf.Cos(a), Mathf.Sin(a));
        }

        private void LaunchGust(Vector2 from, Vector2 dir, float laneY, float speed, float damage, float push, float width)
        {
            foreach (QueenGust g in gusts)
            {
                if (g.Active) continue;
                g.Launch(from, dir, laneY, speed, damage, push, width, gustLife, minX, maxX, floor);
                return;
            }
        }

        // ---------------------------------------------------------- 2) tos compulsiva
        private void StartCoughFit()
        {
            FacePlayer();
            fitShots = 0;
            fitIndex = 0;
            Play(fit, phase == 3 ? fitFpsPhase3 : phase == 2 ? fitFpsPhase2 : fitFpsPhase1, true);
            Enter(State.CoughFit);
            DialogueEvents.Raise(health, "compulsiva");
        }

        /// <summary>Alturas que se pueden leer: alta (quédate abajo), baja (salta), dirigida (muévete).</summary>
        private static readonly Lane[] FitPattern = { Lane.High, Lane.Low, Lane.Low, Lane.Aimed, Lane.Low, Lane.Low, Lane.High };

        private void FitShot(PlayerController player)
        {
            Lane lane = FitPattern[fitShots % FitPattern.Length];
            fitShots++;
            Vector2 mouth = Mouth();
            float speed = phase == 3 ? fitSpeedPhase3 : phase == 2 ? fitSpeedPhase2 : fitSpeedPhase1;
            if (lane == Lane.Aimed) LaunchGust(mouth, AimAt(player, mouth, 40f), float.NaN, speed, fitDamage, 4f, 1.9f);
            else LaunchGust(mouth, new Vector2(facing, 0f), floor + (lane == Lane.Low ? 0.45f : 2.45f), speed, fitDamage, 4f, 1.9f);
            // Una tos por ráfaga; el tono dice por dónde viene: aguda = alta, grave = a ras de piso.
            sfx.Play("TosCorta", mouth, 0.75f, lane == Lane.High ? 1.18f : lane == Lane.Low ? 0.88f : 1f);
        }

        // ---------------------------------------------------------- agotamiento
        private void StartExhaust()
        {
            moveFrom = transform.position;
            moveTo = new Vector2(ClampX(transform.position.x), floor + Body(pant[0]).y);
            Play(pant, 5f, true);
            Enter(State.Descend, 0.5f);
        }

        // ---------------------------------------------------------- 3) aliento criotóxico
        private void StartBreath()
        {
            // Posición elevada válida, de frente a Knight.
            float y = HoverY(highHoverHeight);
            if (Mathf.Abs(transform.position.y - y) > 0.3f) { MoveTo(new Vector2(transform.position.x, y), BeginBreathCharge, 0.4f); return; }
            BeginBreathCharge();
        }

        private void BeginBreathCharge()
        {
            FacePlayer();
            Play(charge, charge.Length / Mathf.Max(0.1f, breathCharge), false);   // 1.2 s con la corona brillando
            Enter(State.CryotoxicCharge);
            sfx.Charge("CargaHielo", breathCharge + 2f / 8f);   // hasta el cuadro en que sopla
        }

        private void UpdateCone(float dt, PlayerController player)
        {
            if (cone == null) return;
            if (!coneOn)
            {
                if (cone.enabled)
                {
                    Color c = cone.color;
                    c.a = Mathf.MoveTowards(c.a, 0f, dt * 6f);
                    cone.color = c;
                    if (c.a <= 0f) cone.enabled = false;
                }
                return;
            }
            coneTime += dt;
            Vector2 mouth = Mouth();
            cone.enabled = true;
            cone.color = new Color(1f, 1f, 1f, Mathf.Clamp01(coneTime * 8f));
            cone.sprite = fxBreath[Mathf.FloorToInt(coneTime * 10f) % fxBreath.Length];
            Transform t = cone.transform;
            t.position = mouth;   // pegado a la boca
            t.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(breathDir.y, breathDir.x) * Mathf.Rad2Deg);
            float k = breathRange / Mathf.Max(0.01f, fxBreath[0].bounds.size.x);
            t.localScale = new Vector3(k, breathDir.x < 0f ? -k : k, 1f);

            // Daño y parálisis UNA vez por emisión, si Knight está dentro del cono y no hay pared entre ambos.
            if (breathHit || player == null || !player.TryGetComponent(out Hurtbox box) || !box.IsAlive) return;
            Vector2 target = player.Position + Vector2.up * 0.6f;
            Vector2 d = target - mouth;
            float dist = d.magnitude;
            if (dist > breathRange || dist < 0.01f) return;
            float tolerance = Mathf.Atan2(0.55f, dist) * Mathf.Rad2Deg;   // el cuerpo de Knight tiene ancho
            if (Vector2.Angle(breathDir, d) > breathAngle * 0.5f + tolerance) return;
            if (Physics2D.Linecast(mouth, target, 1 << PhysicsLayers.Ground).collider != null) return;
            breathHit = true;
            DamageInfo info = DamageInfo.Create(breathDamage, DamageKind.Projectile, Team.Enemy, mouth);
            info.knockback = 2f;
            HitResult result = box.Damageable.ApplyDamage(info);
            // El escudo o la invulnerabilidad lo detienen: sin parálisis.
            if (result.outcome != HitOutcome.Damaged || !player.Health.IsAlive) return;
            if (PlayerCryoParalysis.TryParalyze(player, paralysisTime, paralysisImmunity, fxCrystal, fxShatter, 1.6f, this, Bank))
            {
                safeUntil = Time.time + paralysisTime + safetyAfterParalysis;
                sfx.Play("Congela", player.Position);
                DialogueEvents.Raise(health, "paralisis");
            }
            else sfx.Play("Rafaga_Golpea", player.Position, 0.7f, 1.2f);
        }

        // ---------------------------------------------------------- 4) niebla
        private void StartMist()
        {
            float y = HoverY(highHoverHeight);
            if (Mathf.Abs(transform.position.y - y) > 0.3f) { MoveTo(new Vector2(transform.position.x, y), BeginMist, 0.4f); return; }
            BeginMist();
        }

        private void BeginMist()
        {
            Play(mist, 8f, false);
            Enter(State.ToxicMistRelease);
            sfx.Charge("CargaNiebla", 3f / clipFps, 0.7f);
        }

        private void ReleaseMist(PlayerController player)
        {
            int n = phase == 3 ? mistZonesPhase3 : mistZonesPhase2;
            // Casillas del ancho de una zona; nunca dos juntas, nunca la casilla de Knight (espacio seguro garantizado).
            float lo = minX + 1.2f, hi = maxX - 1.2f;
            int slots = Mathf.Max(1, Mathf.FloorToInt((hi - lo) / mistWidth));
            float step = (hi - lo) / slots;
            int playerSlot = player != null ? Mathf.Clamp(Mathf.FloorToInt((player.Position.x - lo) / step), 0, slots - 1) : -9;
            var candidates = new List<int>();
            for (int i = 0; i < slots; i++) if (i != playerSlot) candidates.Add(i);
            var chosen = new List<int>();
            int start = UnityEngine.Random.Range(0, 2);
            for (int i = start; i < candidates.Count && chosen.Count < n; i++)
            {
                int s = candidates[i];
                if (chosen.Count > 0 && s - chosen[chosen.Count - 1] < 2) continue;
                chosen.Add(s);
            }
            int z = 0;
            foreach (int s in chosen)
            {
                while (z < zones.Count && zones[z].Active) z++;
                if (z >= zones.Count) break;
                zones[z].Spawn(lo + step * (s + 0.5f), floor, Mathf.Min(mistWidth, step * 0.95f), mistWarning, mistDuration, mistSlow);
            }
            sfx.Play("Niebla", 0.9f);
            DialogueEvents.Raise(health, "niebla");
        }

        // ---------------------------------------------------------- 5) gran estornudo
        private void StartSneeze()
        {
            // A un extremo válido de la arena, del lado contrario a Knight, a ras de piso para que la onda barra el suelo.
            PlayerController p = PlayerController.Current;
            bool goLeft = p == null || p.Position.x > (minX + maxX) * 0.5f;
            float x = goLeft ? minX + Height * 0.35f : maxX - Height * 0.35f;
            MoveTo(new Vector2(x, HoverY(hoverHeight * 0.5f)), BeginSneeze);
        }

        private void BeginSneeze()
        {
            FacePlayer();
            facing = transform.position.x < (minX + maxX) * 0.5f ? 1 : -1;   // hacia la arena
            Play(sneezePrep, sneezePrep.Length / Mathf.Max(0.1f, sneezeWindup), false);   // 1.8 s
            Enter(State.SneezeAnticipation);
            sfx.Charge("CargaEstornudo", sneezeWindup + 2f / 12f);
            DialogueEvents.Raise(health, "estornudo");   // «¡AAAAH...!» + aviso de NODO
        }

        // ================================================================== daño recibido y contacto

        /// <summary>Multiplica el resultado de la tabla de efectividad (no la reemplaza).</summary>
        private float DamageTaken()
        {
            if (state == State.Exhausted && grounded) return exhaustedDamageTaken;
            if (state == State.Recover) return Mathf.Lerp(exhaustedDamageTaken, 1f, Mathf.Clamp01(clipTime * clipFps / ClipLength));
            return 1f;
        }

        private void OnHit(DamageInfo info, HitResult result)
        {
            // Reacción corta solo en reposo; nunca reinicia ataques ni se repite mientras se ve.
            if (result.outcome != HitOutcome.Damaged || state != State.Idle || hurtPlaying || hurtClip == null) return;
            hurtPlaying = true;
            state = State.Hurt;
            Play(hurtClip, 12f, false);
        }

        private void TryContact(PlayerController player)
        {
            if (player == null || contactCooldown > 0f || grounded || state == State.Intro || state == State.Descend) return;
            if (!player.TryGetComponent(out Hurtbox box) || !box.IsAlive) return;
            var body = new Rect((Vector2)transform.position - new Vector2(Height * 0.13f, Height * 0.33f), new Vector2(Height * 0.26f, Height * 0.66f));
            if (!box.OverlapsRect(body)) return;
            DamageInfo info = DamageInfo.Create(contactDamage, DamageKind.Contact, Team.Enemy, transform.position);
            info.knockback = 6f;
            if (box.Damageable.ApplyDamage(info).outcome == HitOutcome.Damaged) sfx.Play("Golpea", box.Center, 0.8f);
            contactCooldown = 1f;
        }

        private static void Shake(float strength, float time)
        {
            Camera cam = Camera.main;
            if (cam != null && cam.TryGetComponent(out GameCamera gameCamera)) gameCamera.Shake(strength, time);
        }

        // ================================================================== muerte (prioridad absoluta)

        private void OnDied(EnemyHealth _)
        {
            plan.Clear();
            pending2 = pending3 = false;
            if (hurtbox != null) hurtbox.enabled = false;
            ClearHazards();
            PlayerCryoParalysis.ReleaseFrom(this);   // solo la parálisis que causó ella

            // Pierde la capacidad de levitar: tose sin control y cae (Muerte A), luego se desintegra (Muerte B).
            grounded = false;
            moveFrom = transform.position;
            moveTo = new Vector2(transform.position.x, floor + Body(death[0]).y);
            Play(death, 6f, false);
            Enter(State.DeathCollapse, Mathf.Min(6, death.Length) / 6f);
        }

        private void ClearHazards()
        {
            coneOn = false;
            foreach (QueenGust g in gusts) g.Dissipate();
            foreach (QueenSneezeWave w in waves) w.Dissipate();
            foreach (QueenMistZone z in zones) z.FadeOut();
        }

        private void UpdateDeath()
        {
            if (state == State.DeathCollapse)
            {
                transform.position = Vector2.Lerp(moveFrom, moveTo, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(stateTime / 0.8f)));
                if (AnimEvent(4)) sfx.Play("Corona_Rompe");
                if (stateTime < stateDuration) return;
                grounded = true;
                Play(death, 8f, false, Mathf.Min(6, death.Length - 1));
                Enter(State.DeathDissolution, Mathf.Max(1, death.Length - 6) / 8f);
                return;
            }
            if (stateTime < stateDuration) return;
            ParticleFX.Play(ParticleFX.Kind.Burst, (Vector2)transform.position, new Color(0.75f, 0.85f, 1f), 14);   // partículas sin daño
            art.enabled = false;
            Enter(State.Defeated);
            EndEncounter();
        }

        private void OnDestroy()
        {
            PlayerCryoParalysis.ReleaseFrom(this);   // nadie se queda paralizado al reiniciar o salir
            EndEncounter();
        }

        /// <summary>Limpieza única: efectos, barra del jefe (una sola vez) y nada dañino activo.</summary>
        private void EndEncounter()
        {
            if (!cleanedUp)
            {
                cleanedUp = true;
                if (fxRoot != null) Destroy(fxRoot.gameObject);
            }
            if (!bossBarOpen) return;
            bossBarOpen = false;
            GameplayEvents.RaiseBossEnded();
        }
    }
}
