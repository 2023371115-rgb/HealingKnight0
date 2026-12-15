using System;
using System.Collections.Generic;
using HealingKnight.Core.Damage;
using HealingKnight.Gameplay.Audio;
using HealingKnight.Gameplay.CameraSystem;
using HealingKnight.Gameplay.Combat;
using HealingKnight.Gameplay.Dialogue;
using HealingKnight.Gameplay.Effects;
using HealingKnight.Gameplay.Hazards;
using HealingKnight.Gameplay.Level;
using HealingKnight.Gameplay.Movement;
using HealingKnight.Gameplay.Player;
using UnityEngine;

namespace HealingKnight.Gameplay.Enemies
{
    /// <summary>
    /// RINOVIRUS DEL CORNETE — EL REY DEL ESTORNUDO (jefe de la Nariz, última oleada de Arena_4_Senos).
    /// Ciclo (fase 1): rebote viral (2 saltos) → se pega al cornete y escupe moco (3) → [cada 2 ciclos: el gran estornudo
    /// lo despega, gira con el viento, cae y queda aturdido 3 s] → se coloca y se INFLA (resiste: recibe 25 %) →
    /// ESTALLIDO radial de burbujas (8) → queda desinflado y vulnerable 2.5 s (recibe 150 %) → se recupera.
    /// Fase 2 (≤ 50 %): rebote de 3 saltos más rápido, alterna moco (5) e invocación de 3 rinovirus, inflado más rápido
    /// y 12 burbujas que rebotan una vez en las paredes.
    ///
    /// Arquitectura: UNA máquina de estados (Update) mueve al jefe y UN reproductor de cuadros (este script) es el único
    /// dueño del SpriteRenderer "Dibujo". Los cuadros vienen de Resources/RinovirusCorneteV2 (cargados una vez, con caché)
    /// y miden lo mismo en todas las hojas (RinovirusV2Metrics): no hay escalado extra; la forma inflada (180 %),
    /// desinflada (65 %) y la muerte (195 %) son los propios dibujos. El transform es el punto de APOYO del cuerpo
    /// (abajo al centro): el dibujo se sube lo que mida su cuerpo, así nunca se entierra ni flota.
    /// Todo avanza con Time.deltaTime (respeta la pausa) y los eventos de animación se disparan una sola vez aunque
    /// se salten cuadros. La muerte tiene prioridad absoluta.
    /// </summary>
    [RequireComponent(typeof(EnemyHealth), typeof(Hurtbox))]
    public class RinovirusCornete : MonoBehaviour, IBossPortrait
    {
        private enum State
        {
            Intro, Idle, Hurt, PhaseTransition,
            BounceWindup, BounceAirborne, BounceImpact,
            Reposition, Landing, AttachToWall, WallAttached, Spit,
            InflateStart, InflatedHold, BubbleBurst, DeflatedStunned, Recover,
            Summon,
            SneezeWarning, DetachFromWall, WindTumble, CrashLanding, SneezeStunned,
            DeathInflation, DeathDeflation, Defeated
        }

        private enum Step { Bounce, Spit, Summon, Sneeze, Overload }

        // ------------------------------------------------------------------ Inspector (balance)
        [Header("General")]
        [Tooltip("Ancho del cuerpo en la forma normal (unidades). Knight mide ~1.26: 3.1 ≈ 2.5 veces su altura.")]
        [SerializeField] private float normalDiameter = 3.1f;
        [SerializeField, Range(0.1f, 0.9f)] private float phaseTwoAt = 0.5f;
        [SerializeField] private float idleTimePhase1 = 0.6f, idleTimePhase2 = 0.35f;

        [Header("Rebote viral")]
        [SerializeField] private float bounceWindup = 0.6f;
        [SerializeField] private int bouncesPhase1 = 2, bouncesPhase2 = 3;
        [SerializeField] private float hopTimePhase1 = 0.75f, hopTimePhase2 = 0.55f;
        [Tooltip("Altura del brinco (de la parte de abajo del cuerpo). Knight pasa por debajo.")]
        [SerializeField] private float bounceHeight = 3.2f;
        [SerializeField] private float bounceDamagePhase1 = 12f, bounceDamagePhase2 = 15f, bounceKnockback = 5f;

        [Header("Bombardeo de mucosidad")]
        [SerializeField] private float spitWindup = 0.75f;
        [SerializeField] private int spitCountPhase1 = 3, spitCountPhase2 = 5;
        [SerializeField] private float spitDamage = 5f, spitSlow = 0.5f, spitSlowSeconds = 1.6f, puddleSeconds = 4f;
        [Tooltip("Altura de la parte de abajo del cuerpo cuando está pegado al cornete (Knight pasa por debajo).")]
        [SerializeField] private float perchHeight = 2.4f;

        [Header("Sobrecarga de presión")]
        [SerializeField] private float inflateTimePhase1 = 1.4f, holdTimePhase1 = 0.6f;
        [SerializeField] private float inflateTimePhase2 = 1.1f, holdTimePhase2 = 0.5f;
        [SerializeField, Range(0f, 1f)] private float inflatedDamageTaken = 0.25f;

        [Header("Estallido radial de burbujas")]
        [SerializeField] private int bubblesPhase1 = 8, bubblesPhase2 = 12;
        [SerializeField] private float bubbleDamagePhase1 = 6f, bubbleDamagePhase2 = 8f;
        [SerializeField] private float bubbleSpeedPhase1 = 4.5f, bubbleSpeedPhase2 = 5.5f;
        [SerializeField] private float bubbleLifePhase1 = 3f, bubbleLifePhase2 = 3.5f;
        [SerializeField] private float bubbleDiameter = 0.9f;

        [Header("Vulnerabilidad")]
        [SerializeField] private float deflatedTime = 2.5f, sneezeStunTime = 3f;
        [SerializeField] private float vulnerableDamageTaken = 1.5f;

        [Header("Enjambre del resfriado (fase 2)")]
        [SerializeField] private EnemyHealth minionPrefab;
        [SerializeField] private EnemyData minionData;
        [SerializeField] private int minionCount = 3, minionMaxAlive = 3, minionMaxPerFight = 12;
        [SerializeField] private float minionHealth = 10f, minionContactDamage = 4f, minionLifetime = 10f;

        [Header("El gran estornudo")]
        [SerializeField] private float sneezeWarning = 1.2f, sneezeDuration = 1.5f, sneezeDamage = 10f;
        [Tooltip("Cada cuántos ciclos de combate viene el estornudo.")]
        [SerializeField, Min(1)] private int sneezeEveryCycles = 2;

        // ------------------------------------------------------------------ estado
        private static readonly Color Outline = new Color(0.23f, 0.08f, 0.23f);
        private const string Art = "RinovirusCorneteV2/";
        private static readonly Dictionary<string, Sprite[]> cache = new Dictionary<string, Sprite[]>();

        private EnemyHealth health;
        private Hurtbox hurtbox;
        private SpriteRenderer art, aura;
        private readonly SpriteRenderer[] deco = new SpriteRenderer[3];
        private readonly float[] decoAge = new float[3];
        private readonly Vector2[] decoOffset = new Vector2[3];
        private MucusCannon mucus;
        private WindBlast wind;
        private GameObject arenaProps;
        private Transform bubbleRoot;
        private readonly List<ViralBubble> bubbles = new List<ViralBubble>();
        private readonly List<EnemyHealth> minions = new List<EnemyHealth>();
        private readonly List<float> minionBorn = new List<float>();
        private readonly List<Step> plan = new List<Step>();
        private EnemyData minionRuntime;

        private State state;
        private float stateTime, stateDuration;
        private float floor, minX, maxX;
        private int phase = 1, cycle, minionsThisFight, hopsLeft, burstCount;
        private bool phaseTwoPending, phaseTwoDone, hopHit, facingRight, onRightWall, bossBarOpen, cleanedUp, summonNext;
        private Vector2 moveFrom, moveTo;
        private float moveArc, auraAlpha, decoOn;
        private State afterMove;

        // reproductor de cuadros (único dueño de 'art')
        private Sprite[] clip;
        private float clipFps = 8f, clipTime;
        private bool clipLoop, eventFired;
        private int eventIndex = -1, frameOffset;

        private Sprite[] idleClip, idleEnragedClip, entradaClip, adhesionClip, danoClip, prepClip, airClip, impactClip, spitClip,
            inflateClip, pressureClip, burstClip, stunClip, recoverClip, summonClip, detachClip, spinClip, crashClip,
            enrageClip, deathClip, bubbleFly, bubblePop, auraClip, decoClip;

        private float Scale => normalDiameter / 3.1f;
        private float NormalRadius => normalDiameter * 0.5f;
        private float InflatedRadius => normalDiameter * 0.9f;

        // ================================================================== ciclo de vida

        private void Awake()
        {
            health = GetComponent<EnemyHealth>();
            hurtbox = GetComponent<Hurtbox>();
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
            else { minX = transform.position.x - 7f; maxX = transform.position.x + 7f; }

            LoadArt();
            BuildArt();
            BuildArenaProps();
            health.DamageScale = _ => DamageTaken();
            health.DeathAnimTime = 1.85f;   // los 12 cuadros de la muerte (1 s + 0.75 s) antes del desvanecido genérico

            transform.position = new Vector2(GroundX(transform.position.x, NormalRadius), floor);
            facingRight = transform.position.x < (minX + maxX) * 0.5f;
            Play(entradaClip, 6f, false);
            Enter(State.Intro, entradaClip.Length / 6f);

            string bossName = Application.isMobilePlatform ? "REY DEL ESTORNUDO" : "RINOVIRUS DEL CORNETE — EL REY DEL ESTORNUDO";
            GameplayEvents.RaiseBossStarted(bossName, health);   // también abre la presentación (diálogo "presentacion")
            bossBarOpen = true;
            Sfx.EffectAt("Virus_Prepara", transform.position, 0.7f);
            Render();
        }

        // ================================================================== arte

        private void LoadArt()
        {
            Sprite[] fallback = Folder("Idle");
            if (fallback == null)
            {
                // Sin el arte V2: el dibujo anterior (una pose) para que el jefe siga funcionando.
                Sprite[] old = Resources.LoadAll<Sprite>("RinovirusCornete/Rinovirus");
                Array.Sort(old, (a, b) => string.CompareOrdinal(a.name, b.name));
                fallback = old.Length > 0 ? new[] { old[0] } : new Sprite[] { CodeSprites.Circle };
                Debug.LogWarning("[RinovirusCornete] Falta el arte de Resources/RinovirusCorneteV2: se usa el dibujo anterior.");
            }
            artFallback = fallback;
            idleClip = fallback;
            idleEnragedClip = Get("IdleEnfurecido");
            entradaClip = Get("Entrada");
            adhesionClip = Get("Adhesion");
            danoClip = Get("Dano");
            prepClip = Get("RebotePreparacion");
            airClip = Get("ReboteAereo");
            impactClip = Get("ReboteImpacto");
            spitClip = Get("Escupir");
            inflateClip = Get("Inflado");
            pressureClip = Get("PresionMaxima");
            burstClip = Get("Estallido");
            stunClip = Get("Aturdido");
            recoverClip = Get("Recuperacion");
            summonClip = Get("Invocacion");
            detachClip = Get("Desprendimiento");
            spinClip = Get("Giro");
            crashClip = Get("Caida");
            enrageClip = Get("Enfurecimiento");
            deathClip = Get("Muerte");
            bubbleFly = Folder("Proyectiles", "BurbujaVuelo");
            bubblePop = Folder("Proyectiles", "BurbujaExplosion");
            auraClip = Folder("Efectos", "AuraPresion");
            decoClip = Folder("Efectos", "BurbujasDecorativas");
        }

        private Sprite[] artFallback;

        /// <summary>Cuadros de una animación o, si falta su carpeta, el reposo (provisional, sin inventar dibujos).</summary>
        private Sprite[] Get(string folder)
        {
            Sprite[] frames = Folder(folder);
            if (frames != null) return frames;
            Debug.LogWarning($"[RinovirusCornete] Falta Resources/{Art}{folder}: se usa el reposo en su lugar.");
            return artFallback;
        }

        /// <summary>Cuadros de una carpeta (ordenados por nombre: _00, _01...), cargados una sola vez.</summary>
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
            art = CodeSprites.Add(transform, idleClip[0], Color.white, 28, Vector2.zero, Vector2.one, "Dibujo");
            health.SetFlashRenderers(art);
            if (auraClip != null)
            {
                aura = CodeSprites.Add(transform, auraClip[0], new Color(1f, 1f, 1f, 0f), 27, Vector2.zero, Vector2.one, "Aura de presion");
                aura.enabled = false;
            }
            if (decoClip != null)
                for (int i = 0; i < deco.Length; i++)
                {
                    deco[i] = CodeSprites.Add(transform, decoClip[0], new Color(1f, 1f, 1f, 0f), 29, Vector2.zero, Vector2.one, "Burbujas de presion");
                    deco[i].enabled = false;
                    decoAge[i] = i * 0.4f;
                }

            bubbleRoot = new GameObject("Burbujas virales (Rinovirus)").transform;   // fuera del jefe: no se mueven con él
            int count = Mathf.Max(bubblesPhase1, bubblesPhase2) * 2;
            for (int i = 0; i < count; i++) bubbles.Add(ViralBubble.Create(bubbleRoot, bubbleFly, bubblePop, bubbleDiameter, 30));
        }

        private void BuildArenaProps()
        {
            float left = minX + 1.65f, right = maxX - 1.65f;
            arenaProps = new GameObject("Refugio y estornudo del cornete");
            mucus = arenaProps.AddComponent<MucusCannon>();
            mucus.SetManualFire();   // solo dispara cuando el jefe escupe
            mucus.ConfigureSpit(spitDamage, 1.1f, puddleSeconds, spitSlow, spitSlowSeconds, transform);
            wind = arenaProps.AddComponent<WindBlast>();
            wind.ConfigureEncounterSneeze(minX, maxX);
            wind.SetEncounterTiming(sneezeWarning, sneezeDuration,
                "NODO: ¡Estornudo inminente! ¡Agáchate detrás del pliegue nasal!", "");
            wind.GustStarted += OnGust;

            float x = Mathf.Lerp(left, right, 0.52f);
            var fold = new GameObject("Pliegue nasal");
            fold.transform.SetParent(arenaProps.transform, false);
            fold.transform.position = new Vector2(x, floor);
            fold.layer = PhysicsLayers.Ground;
            var box = fold.AddComponent<BoxCollider2D>();
            box.size = new Vector2(1.05f, 0.88f);
            box.offset = new Vector2(0f, 0.44f);
            CodeSprites.Add(fold.transform, CodeSprites.Circle, Outline, 2, new Vector2(0f, 0.43f), new Vector2(1.26f, 1.05f));
            CodeSprites.Add(fold.transform, CodeSprites.Circle, new Color(0.66f, 0.24f, 0.48f), 3, new Vector2(0f, 0.45f), new Vector2(1.12f, 0.91f));
            CodeSprites.Add(fold.transform, CodeSprites.Circle, new Color(0.95f, 0.5f, 0.67f), 4, new Vector2(0.13f, 0.62f), new Vector2(0.42f, 0.12f));

            var shelter = new GameObject("Refugio detrás del pliegue");
            shelter.transform.SetParent(arenaProps.transform, false);
            shelter.transform.position = new Vector2(x - 1.2f, floor);
            shelter.AddComponent<WindAnchor>().Configure(1.55f, 0.85f);

            foreach (float hairX in new[] { left - 0.45f, right + 0.45f })
            {
                var hair = new GameObject("Pelo nasal");
                hair.transform.SetParent(arenaProps.transform, false);
                hair.transform.position = new Vector2(hairX, floor);
                hair.AddComponent<NasalHair>().Configure(1.65f, null);
            }
        }

        // ================================================================== reproductor de cuadros

        /// <summary>Empieza una animación. eventFrame = cuadro del evento contando desde 1 (0 = sin evento).</summary>
        private void Play(Sprite[] frames, float fps, bool loop, int eventFrame = 0, int startOffset = 0)
        {
            clip = frames;
            clipFps = Mathf.Max(0.1f, fps);
            clipLoop = loop;
            clipTime = 0f;
            frameOffset = startOffset;
            eventIndex = eventFrame > 0 ? eventFrame - 1 : -1;
            eventFired = false;
        }

        private int ClipLength => Mathf.Max(1, clip.Length - frameOffset);
        private int Frame
        {
            get
            {
                int i = Mathf.FloorToInt(clipTime * clipFps);
                return clipLoop ? i % ClipLength : Mathf.Min(ClipLength - 1, i);
            }
        }
        private bool ClipDone => !clipLoop && clipTime >= ClipLength / clipFps;

        /// <summary>true una sola vez cuando la animación llega (o se pasa) del cuadro del evento.</summary>
        private bool AnimEvent()
        {
            if (eventIndex < 0 || eventFired) return false;
            if (Mathf.FloorToInt(clipTime * clipFps) < eventIndex && !ClipDone) return false;
            eventFired = true;
            return true;
        }

        private Sprite CurrentSprite => clip[Mathf.Clamp(frameOffset + Frame, 0, clip.Length - 1)];

        /// <summary>Su cara para la barra del jefe: su retrato de diálogo (o el cuadro que tenga puesto).</summary>
        public Sprite Portrait
        {
            get
            {
                Sprite face = Resources.Load<Sprite>("Retratos/rinovirus_neutral");
                if (face != null) return face;
                return clip != null && clip.Length > 0 ? CurrentSprite : null;
            }
        }

        /// <summary>Medidas del cuerpo del sprite en unidades: ancho, del centro arriba y del centro abajo.</summary>
        private Vector3 Body(Sprite s)
        {
            float ppu = Mathf.Max(1f, s.pixelsPerUnit);
            if (RinovirusV2Metrics.Body.TryGetValue(s.name, out var m))
                return new Vector3(m.w / ppu, m.top / ppu, m.bottom / ppu) * Scale;
            Bounds b = s.bounds;
            return new Vector3(b.size.x, b.size.y * 0.5f, b.size.y * 0.5f) * Scale;
        }

        private void Render()
        {
            if (art == null || clip == null || clip.Length == 0) return;
            Sprite s = CurrentSprite;
            Vector3 body = Body(s);
            art.sprite = s;
            art.flipX = !facingRight;
            art.transform.localScale = new Vector3(Scale, Scale, 1f);
            art.transform.localPosition = new Vector3(0f, body.z, 0f);   // el pivote es el centro del cuerpo: se sube lo que mide abajo

            // Hurtbox = el cuerpo visible (sin partículas ni gotas sueltas).
            if (hurtbox.enabled)
                hurtbox.SetBox(new Vector2(0f, body.z + (body.y - body.z) * 0.5f), new Vector2(body.x * 0.82f, (body.y + body.z) * 0.86f));

            if (aura != null && aura.enabled)
            {
                aura.sprite = auraClip[Mathf.FloorToInt(Time.time * 8f) % auraClip.Length];
                float k = body.x * 1.45f / Mathf.Max(0.01f, auraClip[0].bounds.size.x);
                aura.transform.localScale = new Vector3(k, k, 1f);
                aura.transform.localPosition = new Vector3(0f, body.z, 0f);
                aura.color = new Color(1f, 1f, 1f, auraAlpha);
            }
        }

        // ================================================================== máquina de estados

        private void Enter(State next, float seconds)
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

            if (state == State.DeathInflation || state == State.DeathDeflation) UpdateDeath();
            else UpdateCombat(dt);

            UpdateEffects(dt);
            UpdateMinions();
            Render();
        }

        private void UpdateCombat(float dt)
        {
            if (!phaseTwoDone && !phaseTwoPending && health.Health01 <= phaseTwoAt) phaseTwoPending = true;

            switch (state)
            {
                case State.Intro:
                    if (ClipDone) BeginIdle();
                    break;

                case State.Idle:
                    if (stateTime >= stateDuration) NextStep();
                    break;

                case State.Hurt:   // reacción corta (solo desde reposo); el tiempo de reposo sigue corriendo
                    if (ClipDone)
                    {
                        state = State.Idle;
                        PlayIdle();
                    }
                    break;

                case State.PhaseTransition:
                    if (ClipDone)
                    {
                        phase = 2;
                        BeginIdle();
                    }
                    break;

                // ---------------------------------------------------------- rebote viral
                case State.BounceWindup:
                    if (ClipDone) StartHop();
                    break;

                case State.BounceAirborne:
                {
                    float k = Progress;
                    transform.position = Arc(moveFrom, moveTo, moveArc, k);
                    if (k > 0.45f) ContactDamage();          // al bajar: si Knight está debajo, lo aplasta (una vez por salto)
                    if (k >= 1f)
                    {
                        Play(impactClip, phase == 2 ? 18f : 15f, false, 3);
                        Enter(State.BounceImpact, 0f);
                    }
                    break;
                }

                case State.BounceImpact:
                    if (stateTime < 0.15f) ContactDamage();
                    if (AnimEvent())
                    {
                        Sfx.EffectAt("Alveolo_Rebote", transform.position, 0.8f);
                        Shake(0.12f, 0.15f);
                    }
                    if (ClipDone)
                    {
                        if (hopsLeft > 0) StartHop();
                        else StepDone();
                    }
                    break;

                // ---------------------------------------------------------- desplazamientos visibles
                case State.Reposition:
                {
                    float k = Progress;
                    transform.position = Arc(moveFrom, moveTo, moveArc, k);
                    if (k >= 1f)
                    {
                        Play(impactClip, 15f, false, 3);
                        Enter(State.Landing, 0f);
                        Sfx.EffectAt("Piso_Ruidoso", transform.position, 0.5f);
                    }
                    break;
                }

                case State.Landing:
                    if (ClipDone) ContinueAfterMove();
                    break;

                case State.AttachToWall:
                {
                    float k = Progress;
                    transform.position = Arc(moveFrom, moveTo, moveArc, k);
                    if (k >= 1f)
                    {
                        facingRight = onRightWall;                 // la mucosidad mira hacia la pared
                        Play(adhesionClip, 8f, false);
                        Enter(State.WallAttached, 0f);
                        Sfx.EffectAt("Moco_Splat", transform.position, 0.45f);
                    }
                    break;
                }

                case State.WallAttached:
                    if (ClipDone) ContinueAfterMove();
                    break;

                // ---------------------------------------------------------- bombardeo de mucosidad
                case State.Spit:
                    if (AnimEvent()) SpitMucus();
                    if (ClipDone) StepDone();
                    break;

                // ---------------------------------------------------------- sobrecarga y estallido
                case State.InflateStart:
                    if (stateTime >= stateDuration * 0.5f && stateTime - dt < stateDuration * 0.5f)
                        Sfx.EffectAt("Alveolo_Infla", transform.position, 0.7f);
                    if (ClipDone)
                    {
                        Play(pressureClip, 10f, true);
                        Enter(State.InflatedHold, phase == 2 ? holdTimePhase2 : holdTimePhase1);
                        Sfx.EffectAt("Latido_Lub", transform.position, 0.8f);
                        Shake(0.04f, stateDuration);
                    }
                    break;

                case State.InflatedHold:
                    if (stateTime >= stateDuration)
                    {
                        Play(burstClip, 12f, false, 3);
                        Enter(State.BubbleBurst, 0f);
                    }
                    break;

                case State.BubbleBurst:
                    if (AnimEvent()) ReleaseBubbles();
                    if (ClipDone)
                    {
                        Play(stunClip, 5f, true);
                        Enter(State.DeflatedStunned, deflatedTime);
                        DialogueEvents.Raise(health, "vulnerable");
                        Sfx.EffectAt("Alveolo_Desinfla", transform.position, 0.6f);
                    }
                    break;

                case State.DeflatedStunned:
                case State.SneezeStunned:
                    if (stateTime >= stateDuration)
                    {
                        Play(recoverClip, 8f, false);
                        Enter(State.Recover, 0f);
                        Sfx.EffectAt("Aire_Impulso", transform.position, 0.5f);
                    }
                    break;

                case State.Recover:
                    if (ClipDone) StepDone();
                    break;

                // ---------------------------------------------------------- enjambre
                case State.Summon:
                    if (AnimEvent()) SpawnMinions();
                    if (ClipDone) StepDone();
                    break;

                // ---------------------------------------------------------- el gran estornudo
                case State.SneezeWarning:
                    // El viento avisa cuándo empieza (OnGust). Por seguridad, si no llega, se despega solo.
                    if (stateTime > sneezeWarning + 1.5f) Detach();
                    break;

                case State.DetachFromWall:
                    if (AnimEvent())
                    {
                        Play(spinClip, 12f, true);
                        moveFrom = transform.position;
                        float landX = Mathf.Lerp(minX, maxX, wind != null && wind.Direction < 0 ? 0.3f : 0.7f);
                        moveTo = new Vector2(GroundX(landX, NormalRadius), floor);
                        moveArc = 0.8f;
                        Enter(State.WindTumble, 0.9f);
                    }
                    break;

                case State.WindTumble:
                {
                    float k = Progress;
                    transform.position = Arc(moveFrom, moveTo, moveArc, k * k);   // cae acelerando
                    facingRight = moveTo.x > moveFrom.x;
                    if (k >= 1f)
                    {
                        Play(crashClip, 10f, false, 3);
                        Enter(State.CrashLanding, 0f);
                    }
                    break;
                }

                case State.CrashLanding:
                    if (AnimEvent())
                    {
                        Sfx.EffectAt("Moco_Splat", transform.position, 0.7f);
                        Shake(0.2f, 0.2f);
                        ParticleFX.Play(ParticleFX.Kind.Burst, (Vector2)transform.position + Vector2.up * 0.3f, new Color(0.8f, 0.9f, 0.3f), 8);
                    }
                    if (ClipDone)
                    {
                        Play(stunClip, 5f, true);
                        Enter(State.SneezeStunned, sneezeStunTime);
                        DialogueEvents.Raise(health, "vulnerable");
                    }
                    break;
            }
        }

        // ================================================================== plan de combate

        private void BeginIdle()
        {
            state = State.Idle;
            stateTime = 0f;
            stateDuration = phase == 2 ? idleTimePhase2 : idleTimePhase1;
            PlayIdle();
        }

        private void PlayIdle()
        {
            if (phase == 2) Play(idleEnragedClip, 9f, true);
            else Play(idleClip, 6f, true);
        }

        /// <summary>Un paso del ciclo terminó: reposo corto y el siguiente (o la transición de fase, que tiene prioridad).</summary>
        private void StepDone()
        {
            if (phaseTwoPending && !phaseTwoDone)
            {
                // La transición espera a que termine el ataque y la ventana de vulnerabilidad (nunca se la quita al jugador).
                if (IsElevated()) { MoveTo(new Vector2(transform.position.x, floor), State.PhaseTransition); return; }
                StartPhaseTransition();
                return;
            }
            BeginIdle();
        }

        private void StartPhaseTransition()
        {
            phaseTwoPending = false;
            phaseTwoDone = true;
            plan.Clear();                 // el ciclo empieza de nuevo con los parámetros de fase 2
            summonNext = true;            // la fase 2 estrena la invocación
            Play(enrageClip, 6f, false);
            Enter(State.PhaseTransition, 0f);
            DialogueEvents.Raise(health, "fase2");
            Sfx.EffectAt("Lombriz_Ruge", transform.position, 0.7f);
            Shake(0.1f, 0.6f);
        }

        private void NextStep()
        {
            if (plan.Count == 0) BuildCycle();
            Step step = plan[0];
            plan.RemoveAt(0);
            switch (step)
            {
                case Step.Bounce: StartBounce(); break;
                case Step.Spit: StartSpit(); break;
                case Step.Summon: StartSummon(); break;
                case Step.Sneeze: StartSneeze(); break;
                case Step.Overload: StartOverload(); break;
            }
        }

        /// <summary>
        /// Patrón aprendible (no aleatorio): rebote → moco (fase 2: alterna moco e invocación) → [estornudo cada N ciclos]
        /// → sobrecarga + estallido + vulnerable + recuperación.
        /// </summary>
        private void BuildCycle()
        {
            cycle++;
            plan.Add(Step.Bounce);
            if (phase == 2 && summonNext && minionPrefab != null && minionsThisFight < minionMaxPerFight) plan.Add(Step.Summon);
            else plan.Add(Step.Spit);
            summonNext = !summonNext;
            if (cycle % Mathf.Max(1, sneezeEveryCycles) == 0 && wind != null) plan.Add(Step.Sneeze);
            plan.Add(Step.Overload);
        }

        // ---------------------------------------------------------- rebote viral
        private void StartBounce()
        {
            if (IsElevated()) { MoveTo(new Vector2(GroundX(transform.position.x, NormalRadius), floor), State.BounceWindup); return; }
            hopsLeft = phase == 2 ? bouncesPhase2 : bouncesPhase1;
            // Hacia el extremo contrario de la arena (lejos del lado donde está ahora).
            float mid = (minX + maxX) * 0.5f;
            facingRight = transform.position.x < mid;
            Play(prepClip, prepClip.Length / Mathf.Max(0.1f, bounceWindup), false);
            Enter(State.BounceWindup, 0f);
            Sfx.EffectAt("Enemigo_Prepara", transform.position, 0.6f);
            DialogueEvents.Raise(health, "rebote");
        }

        private void StartHop()
        {
            float end = facingRight ? GroundX(maxX, NormalRadius) : GroundX(minX, NormalRadius);
            float x = transform.position.x;
            float step = (end - x) / Mathf.Max(1, hopsLeft);
            hopsLeft--;
            hopHit = false;
            moveFrom = transform.position;
            moveTo = new Vector2(x + step, floor);
            moveArc = bounceHeight;
            Play(airClip, 12f, true);
            Enter(State.BounceAirborne, phase == 2 ? hopTimePhase2 : hopTimePhase1);
            Sfx.EffectAt("Aire_Impulso", transform.position, 0.45f);
        }

        /// <summary>Daño del rebote: una vez por salto, solo si los cuerpos se tocan (sin daño cada cuadro).</summary>
        private void ContactDamage()
        {
            if (hopHit) return;
            PlayerController player = PlayerController.Current;
            if (player == null || !player.TryGetComponent(out Hurtbox box) || !box.IsAlive || !box.OverlapsRect(hurtbox.WorldRect)) return;
            hopHit = true;
            DamageInfo info = DamageInfo.Create(phase == 2 ? bounceDamagePhase2 : bounceDamagePhase1, DamageKind.Contact, Team.Enemy, transform.position);
            info.knockback = bounceKnockback;
            box.Damageable.ApplyDamage(info);
        }

        // ---------------------------------------------------------- moco
        private void StartSpit()
        {
            // Se pega al cornete del lado donde está (o el más cercano).
            bool right = transform.position.x >= (minX + maxX) * 0.5f;
            if (!IsOnWall(right)) { AttachTo(right, State.Spit); return; }
            BeginSpit();
        }

        private void BeginSpit()
        {
            facingRight = !onRightWall;   // escupe hacia la arena
            // Evento en el cuadro 4: los 3 primeros cuadros duran la anticipación (~0.75 s).
            Play(spitClip, 3f / Mathf.Max(0.1f, spitWindup), false, 4);
            Enter(State.Spit, 0f);
            Sfx.EffectAt("Acido_Burbujeo", transform.position, 0.5f);
            DialogueEvents.Raise(health, "moco");
        }

        private void SpitMucus()
        {
            if (mucus == null) return;
            Vector3 body = Body(CurrentSprite);
            Vector2 mouth = (Vector2)transform.position + new Vector2((facingRight ? 1f : -1f) * body.x * 0.3f, body.z);
            int n = phase == 2 ? spitCountPhase2 : spitCountPhase1;
            float lo = minX + 0.7f, hi = maxX - 0.7f;
            float spacing = (hi - lo) / n;
            PlayerController player = PlayerController.Current;
            float aim = player != null ? player.Position.x : (lo + hi) * 0.5f;
            // Knight queda ENTRE dos bolas (hueco para esquivar); el patrón cubre toda la arena.
            float first = aim + spacing * 0.5f - spacing * Mathf.Floor(n * 0.5f);
            for (int i = 0; i < n; i++)
            {
                float x = first + spacing * i;
                if (x < lo) x += spacing * n;
                if (x > hi) x -= spacing * n;
                mucus.LaunchAt(mouth, new Vector2(Mathf.Clamp(x, lo, hi), floor + 0.25f));
            }
        }

        // ---------------------------------------------------------- sobrecarga
        private void StartOverload()
        {
            // Lejos del pliegue nasal (al centro de la arena) y con espacio para crecer al 180 %.
            Vector2 spot = new Vector2(maxX - InflatedRadius - 0.4f, floor);
            if (IsElevated() || Mathf.Abs(transform.position.x - spot.x) > 0.3f) { MoveTo(spot, State.InflateStart); return; }
            BeginInflate();
        }

        private void BeginInflate()
        {
            float t = phase == 2 ? inflateTimePhase2 : inflateTimePhase1;
            facingRight = PlayerController.Current == null || PlayerController.Current.Position.x > transform.position.x;
            Play(inflateClip, inflateClip.Length / Mathf.Max(0.1f, t), false);
            Enter(State.InflateStart, t);
            if (aura != null) aura.enabled = true;
            decoOn = 1f;
            Sfx.EffectAt("Tos_Inhala", transform.position, 0.7f);
            DialogueEvents.Raise(health, "sobrecarga");
        }

        private void ReleaseBubbles()
        {
            Vector3 body = Body(CurrentSprite);
            Vector2 center = (Vector2)transform.position + Vector2.up * body.z;
            int n = phase == 2 ? bubblesPhase2 : bubblesPhase1;
            float step = 360f / n;
            float start = (burstCount++ % 2 == 0 ? 0f : step * 0.5f) + 90f;   // alterna el ángulo entre ciclos
            float speed = phase == 2 ? bubbleSpeedPhase2 : bubbleSpeedPhase1;
            float life = phase == 2 ? bubbleLifePhase2 : bubbleLifePhase1;
            float damage = phase == 2 ? bubbleDamagePhase2 : bubbleDamagePhase1;
            int bounces = phase == 2 ? 1 : 0;
            float surface = body.x * 0.5f + bubbleDiameter * 0.5f;   // nacen en la superficie, no dentro del Hurtbox
            for (int i = 0; i < n; i++)
            {
                float a = (start + step * i) * Mathf.Deg2Rad;
                var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                ViralBubble b = FreeBubble();
                if (b == null) break;
                b.Launch(center + dir * surface, dir * speed, damage, life, bounces, minX, maxX, floor, floor + 11f);
            }
            if (aura != null) aura.enabled = false;
            decoOn = 0f;
            Shake(0.25f, 0.25f);
            Sfx.EffectAt("Gas_Revienta", center, 0.9f);
            Sfx.EffectAt("Alveolo_Desinfla", center, 0.7f);
            DialogueEvents.Raise(health, "estallido");
        }

        private ViralBubble FreeBubble()
        {
            foreach (ViralBubble b in bubbles) if (b != null && !b.gameObject.activeSelf) return b;
            return null;   // tope del pool: nunca se acumulan de más
        }

        // ---------------------------------------------------------- enjambre (fase 2)
        private void StartSummon()
        {
            if (IsElevated()) { MoveTo(new Vector2(GroundX(transform.position.x, NormalRadius), floor), State.Summon); return; }
            BeginSummon();
        }

        private void BeginSummon()
        {
            Play(summonClip, 8f, false, 5);
            Enter(State.Summon, 0f);
            Sfx.EffectAt("Virus_Prepara", transform.position, 0.7f);
            DialogueEvents.Raise(health, "invoca");
        }

        private void SpawnMinions()
        {
            if (minionPrefab == null) return;
            if (minionRuntime == null && minionData != null)
            {
                // Copia SOLO para este encuentro: los rinovirus normales del juego no cambian.
                minionRuntime = Instantiate(minionData);
                minionRuntime.name = minionData.name;
                minionRuntime.maxHealth = minionHealth;
                minionRuntime.attackDamage = minionContactDamage;
                minionRuntime.lifetime = 0f;      // su tiempo lo controla el jefe (desaparecen sin dar puntos)
                minionRuntime.childPrefab = null; // no se reproducen
                minionRuntime.childCount = 0;
            }
            Vector3 body = Body(CurrentSprite);
            PlayerController player = PlayerController.Current;
            int free = Mathf.Min(minionCount, minionMaxAlive - minions.Count, minionMaxPerFight - minionsThisFight);
            for (int i = 0; i < free; i++)
            {
                float side = i % 2 == 0 ? 1f : -1f;
                float x = transform.position.x + side * (body.x * 0.5f + 0.7f + 0.5f * (i / 2));
                if (player != null && Mathf.Abs(x - player.Position.x) < 1.6f) x = transform.position.x - side * (body.x * 0.5f + 0.9f);
                x = Mathf.Clamp(x, minX + 0.6f, maxX - 0.6f);
                float y = floor + body.z * 2f * 0.6f + 0.4f * i;
                EnemyHealth e = Instantiate(minionPrefab, new Vector3(x, y, 0f), Quaternion.identity);
                if (minionRuntime != null)
                {
                    e.Configure(minionRuntime, health.Table);
                    if (e.TryGetComponent(out EnemyBrain brain)) brain.Configure(minionRuntime);
                }
                minions.Add(e);
                minionBorn.Add(Time.time);
                minionsThisFight++;
                ParticleFX.Play(ParticleFX.Kind.Burst, new Vector2(x, y), new Color(0.75f, 0.35f, 0.9f), 6);
            }
            Sfx.EffectAt("Virus_Rinovirus_Disparo", transform.position, 0.7f);
        }

        private void UpdateMinions()
        {
            for (int i = minions.Count - 1; i >= 0; i--)
            {
                EnemyHealth e = minions[i];
                if (e == null || !e.IsAlive) { minions.RemoveAt(i); minionBorn.RemoveAt(i); continue; }
                if (Time.time - minionBorn[i] < minionLifetime) continue;
                RemoveMinion(e);
                minions.RemoveAt(i);
                minionBorn.RemoveAt(i);
            }
        }

        /// <summary>El esbirro se va sin morir (sin puntos ni recompensas).</summary>
        private static void RemoveMinion(EnemyHealth e)
        {
            if (e == null) return;
            ParticleFX.Play(ParticleFX.Kind.Smoke, e.transform.position, new Color(0.8f, 0.7f, 0.9f), 5);
            e.Retreat();
            Destroy(e.gameObject);
        }

        // ---------------------------------------------------------- estornudo
        private void StartSneeze()
        {
            // El viento sopla hacia la izquierda: se pega al cornete de la DERECHA para que lo arrastre por la arena.
            bool right = wind == null || wind.Direction < 0;
            if (!IsOnWall(right)) { AttachTo(right, State.SneezeWarning); return; }
            BeginSneeze();
        }

        private void BeginSneeze()
        {
            if (wind == null || wind.IsBusy) { StepDone(); return; }
            facingRight = onRightWall;
            Play(adhesionClip, 8f, false, 0, Mathf.Max(0, adhesionClip.Length - 2));   // se aferra (últimos cuadros)
            Enter(State.SneezeWarning, 0f);
            wind.TriggerSneeze();   // aviso de NODO + ¡A... a...!
            DialogueEvents.Raise(health, "estornudo");
        }

        private void OnGust()
        {
            // Daño del estornudo a Knight desprotegido: SOLO aquí (WindBlast no daña en el modo del encuentro).
            PlayerController player = PlayerController.Current;
            if (player != null && player.Health.IsAlive && player.Position.x >= minX && player.Position.x <= maxX
                && !(WindAnchor.IsSheltered(player.Position) && player.IsCrouching))
            {
                DamageInfo info = DamageInfo.Create(sneezeDamage, DamageKind.Environment, Team.Enemy, (Vector2)player.Position + Vector2.right);
                player.Health.ApplyDamage(info);
            }
            // El estornudo limpia: burbujas y moco del área.
            foreach (ViralBubble b in bubbles) if (b != null) b.Pop(true);
            if (mucus != null) mucus.PopAll();
            if (state == State.SneezeWarning) Detach();
        }

        private void Detach()
        {
            facingRight = onRightWall;
            Play(detachClip, 10f, false, 5);
            Enter(State.DetachFromWall, 0f);
            Sfx.EffectAt("Moco_Splat", transform.position, 0.5f);
        }

        // ---------------------------------------------------------- movimiento
        private float GroundX(float x, float radius) => Mathf.Clamp(x, minX + radius + 0.15f, maxX - radius - 0.15f);

        private bool IsElevated() => transform.position.y > floor + 0.05f;

        private bool IsOnWall(bool right) => IsElevated() && onRightWall == right &&
                                             Mathf.Abs(transform.position.x - WallPoint(right).x) < 0.1f;

        private Vector2 WallPoint(bool right) =>
            new Vector2(right ? maxX - NormalRadius * 0.95f : minX + NormalRadius * 0.95f, floor + perchHeight);

        /// <summary>Se pega al cornete de un lado con un salto visible; luego sigue con 'then'.</summary>
        private void AttachTo(bool right, State then)
        {
            onRightWall = right;
            moveFrom = transform.position;
            moveTo = WallPoint(right);
            moveArc = Mathf.Max(0.8f, moveTo.y - moveFrom.y + 0.8f);
            afterMove = then;
            facingRight = moveTo.x > moveFrom.x;
            Play(airClip, 12f, true);
            Enter(State.AttachToWall, 0.6f + 0.05f * Mathf.Abs(moveTo.x - moveFrom.x));
        }

        /// <summary>Salto visible a un punto del piso (nunca se teletransporta); luego sigue con 'then'.</summary>
        private void MoveTo(Vector2 target, State then)
        {
            moveFrom = transform.position;
            moveTo = target;
            moveArc = 0.6f;
            afterMove = then;
            facingRight = moveTo.x >= moveFrom.x;
            Play(airClip, 12f, true);
            Enter(State.Reposition, 0.55f + 0.04f * Mathf.Abs(moveTo.x - moveFrom.x));
        }

        private void ContinueAfterMove()
        {
            switch (afterMove)
            {
                case State.Spit: BeginSpit(); break;
                case State.SneezeWarning: BeginSneeze(); break;
                case State.InflateStart: BeginInflate(); break;
                case State.Summon: BeginSummon(); break;
                case State.BounceWindup: StartBounce(); break;
                case State.PhaseTransition: StartPhaseTransition(); break;
                default: BeginIdle(); break;
            }
        }

        /// <summary>Parábola de 'from' a 'to' con 'height' de altura extra sobre la recta.</summary>
        private static Vector2 Arc(Vector2 from, Vector2 to, float height, float k)
        {
            Vector2 p = Vector2.Lerp(from, to, k);
            p.y += Mathf.Sin(k * Mathf.PI) * height;
            return p;
        }

        // ================================================================== daño recibido

        /// <summary>Multiplica el resultado de la tabla de efectividad (no la reemplaza).</summary>
        private float DamageTaken()
        {
            switch (state)
            {
                case State.InflateStart: return Mathf.Lerp(1f, inflatedDamageTaken, Progress);
                case State.InflatedHold: return inflatedDamageTaken;
                case State.BubbleBurst: return Mathf.Lerp(inflatedDamageTaken, 1f, Mathf.Clamp01(clipTime * clipFps / ClipLength));
                case State.DeflatedStunned:
                case State.SneezeStunned:
                case State.CrashLanding: return vulnerableDamageTaken;
                case State.Recover: return Mathf.Lerp(vulnerableDamageTaken, 1f, Mathf.Clamp01(clipTime * clipFps / ClipLength));
                default: return 1f;
            }
        }

        private void OnHit(DamageInfo info, HitResult result)
        {
            // Solo reacciona en reposo: nunca interrumpe la presión, el estallido ni un ataque.
            if (result.outcome != HitOutcome.Damaged || state != State.Idle || danoClip == null) return;
            state = State.Hurt;
            Play(danoClip, 12f, false);
        }

        // ================================================================== efectos

        private void UpdateEffects(float dt)
        {
            if (aura != null && aura.enabled)
                auraAlpha = Mathf.MoveTowards(auraAlpha, state == State.InflateStart ? Progress : 1f, dt * 3f);
            else auraAlpha = 0f;

            if (decoClip == null) return;
            Vector3 body = clip != null && clip.Length > 0 ? Body(CurrentSprite) : Vector3.one;
            for (int i = 0; i < deco.Length; i++)
            {
                SpriteRenderer d = deco[i];
                bool on = decoOn > 0f && state != State.Defeated;
                if (d.enabled != on) d.enabled = on;
                if (!on) continue;
                decoAge[i] += dt;
                if (decoAge[i] > 1.2f || decoOffset[i] == Vector2.zero)
                {
                    decoAge[i] = 0f;
                    decoOffset[i] = new Vector2(UnityEngine.Random.Range(-0.5f, 0.5f) * body.x, body.z + UnityEngine.Random.Range(0.2f, 0.9f) * body.y);
                }
                float k = decoAge[i] / 1.2f;
                d.sprite = decoClip[Mathf.FloorToInt(Time.time * 6f + i) % decoClip.Length];
                float size = 0.6f / Mathf.Max(0.01f, decoClip[0].bounds.size.x);
                d.transform.localScale = new Vector3(size, size, 1f);
                d.transform.localPosition = decoOffset[i] + Vector2.up * k * 0.9f;
                d.color = new Color(1f, 1f, 1f, Mathf.Sin(k * Mathf.PI) * 0.9f);
            }
        }

        private static void Shake(float strength, float time)
        {
            Camera cam = Camera.main;
            if (cam != null && cam.TryGetComponent(out GameCamera gameCamera)) gameCamera.Shake(strength, time);
        }

        // ================================================================== muerte (prioridad absoluta)

        private void OnDied(EnemyHealth _)
        {
            // Cancela todo: ataques, daño de contacto, Hurtbox, proyectiles, esbirros y el estornudo.
            plan.Clear();
            phaseTwoPending = false;
            hurtbox.enabled = false;
            foreach (ViralBubble b in bubbles) if (b != null) b.Pop(true);
            if (mucus != null) mucus.PopAll();
            if (wind != null) { wind.GustStarted -= OnGust; wind.CancelSneeze(); wind.enabled = false; }
            foreach (EnemyHealth e in minions) RemoveMinion(e);
            minions.Clear();
            minionBorn.Clear();
            if (aura != null) aura.enabled = false;
            decoOn = 0f;

            // Al inflarse al 195 % no debe salirse de la arena: se recorre hacia adentro mientras crece.
            moveFrom = transform.position;
            moveTo = new Vector2(GroundX(moveFrom.x, normalDiameter * 0.98f), floor);
            facingRight = true;
            Play(deathClip, 6f, false);
            Enter(State.DeathInflation, Mathf.Min(6, deathClip.Length) / 6f);
            Sfx.EffectAt("Alveolo_Infla", transform.position, 0.8f);
        }

        private void UpdateDeath()
        {
            // Si murió en el aire baja suave al piso, y se aleja de las paredes para caber inflado.
            if (state == State.DeathInflation)
                transform.position = Vector2.Lerp(moveFrom, moveTo, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(stateTime / 0.5f)));

            if (state == State.DeathInflation)
            {
                if (stateTime < stateDuration) return;
                // Segunda parte: se desinfla de golpe y se hace pedazos (cuadros 7-12).
                int rest = Mathf.Max(1, deathClip.Length - 6);
                Play(deathClip, 8f, false, 0, Mathf.Min(6, deathClip.Length - 1));
                Enter(State.DeathDeflation, rest / 8f);
                Sfx.EffectAt("Gas_Revienta", transform.position, 1f);
                Shake(0.25f, 0.3f);
                return;
            }

            if (stateTime < stateDuration) return;
            ParticleFX.Play(ParticleFX.Kind.Burst, (Vector2)transform.position + Vector2.up * 0.6f, new Color(0.78f, 0.35f, 0.92f), 14);
            art.enabled = false;
            Enter(State.Defeated, 0f);
            EndEncounter();
        }

        private void OnDestroy() => EndEncounter();

        /// <summary>Limpieza única: barra del jefe, arena, burbujas y esbirros (también si se reinicia el encuentro).</summary>
        private void EndEncounter()
        {
            if (!cleanedUp)
            {
                cleanedUp = true;
                if (wind != null) wind.GustStarted -= OnGust;
                if (arenaProps != null) Destroy(arenaProps);
                if (bubbleRoot != null) Destroy(bubbleRoot.gameObject);
                foreach (EnemyHealth e in minions) if (e != null) { e.Retreat(); Destroy(e.gameObject); }
                minions.Clear();
                if (minionRuntime != null) Destroy(minionRuntime);
            }
            if (!bossBarOpen) return;
            bossBarOpen = false;
            GameplayEvents.RaiseBossEnded();
        }
    }
}
