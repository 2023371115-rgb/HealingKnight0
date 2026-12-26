using System.Collections.Generic;
using HealingKnight.Core.Damage;
using HealingKnight.Gameplay.Audio;
using HealingKnight.Gameplay.CameraSystem;
using HealingKnight.Gameplay.Combat;
using HealingKnight.Gameplay.Dialogue;
using HealingKnight.Gameplay.Level;
using HealingKnight.Gameplay.Movement;
using HealingKnight.Gameplay.Player;
using UnityEngine;
using Kind = HealingKnight.Gameplay.Enemies.TeniaPart.Kind;

namespace HealingKnight.Gameplay.Enemies
{
    [RequireComponent(typeof(EnemyHealth), typeof(Hurtbox))]
    public sealed class TeniaBoss : MonoBehaviour, IBossPortrait
    {
        [SerializeField] private TeniaArt art;
        [SerializeField] private SpriteRenderer headRenderer;
        [SerializeField] private EnemyData segmentData;
        [Header("Cuerpo")]
        [SerializeField, Range(1, 64)] private int initialSegments = 24, maxSegments = 32;
        [SerializeField, Min(0)] private int minSegments = 3;
        [SerializeField, Range(0, 1)] private float immatureFraction = .35f, matureFraction = .4f;
        [SerializeField, Min(.15f)] private float spacing = .46f;
        [SerializeField, Min(.1f)] private float rotationSpeed = 14f, followSpeed = 16f;
        [SerializeField] private float waveAmplitude = .12f, waveFrequency = 2.8f;
        [Tooltip("Multiplicadores de salud del proglótido inmaduro, maduro y grávido.")]
        [SerializeField] private Vector3 segmentHealth = new Vector3(.65f, 1f, 1.2f);
        [Header("Fases y movimiento")]
        [SerializeField, Range(0, 1)] private float phaseTwo = .70f, phaseThree = .35f;
        [SerializeField] private Vector3 speeds = new Vector3(4.5f, 5.4f, 6.5f);
        [Tooltip("Tiempo máximo para presentar los ataques de cada fase si falta espacio, tejido o segmentos.")]
        [SerializeField] private Vector3 phasePatternTimeout = new Vector3(6f, 9f, 5f);
        [SerializeField, Min(2)] private float arenaHeight = 5.1f;
        [Header("Ataques")]
        [SerializeField] private float contactDamage = 8, biteDamage = 15, whipDamage = 16, eggDamage = 8;
        [SerializeField, Min(.2f)] private float reach = 4.1f, windup = .8f, recovery = 1.05f, stunTime = 2;
        [SerializeField, Min(.2f)] private float decisionTime = .7f, coilTime = 3.2f;
        [SerializeField] private float biteCooldown = 2, whipCooldown = 5, anchorCooldown = 7, chargeCooldown = 5, coilCooldown = 9, shedCooldown = 8;
        [Header("Absorción y regeneración")]
        [SerializeField] private float feedTime = 2.6f, feedHeal = 16, interruptDamage = 18, feedCooldown = 13;
        [SerializeField, Min(0)] private int maxFeeds = 3, maxRegenerations = 3, regrowCount = 3;
        [SerializeField, Min(.1f)] private float regrowCooldown = 10;
        [Header("Agilidad, descansos y regeneración")]
        [Tooltip("Qué tan ágil se vuelve sin anillos: con su cuerpo completo es 1 y con el mínimo llega a este valor.")]
        [SerializeField, Min(1)] private float maxAgility = 1.6f;
        [Tooltip("Anillos con los que se queda en la fase 3 (suelta el resto para ser más rápida).")]
        [SerializeField, Min(0)] private int frenzySegments = 8;
        [Tooltip("Vida que recupera por cada anillo que le vuelve a crecer (fracción de su vida total).")]
        [SerializeField, Range(0, .1f)] private float growHeal = .025f;
        [Tooltip("Parte del daño a un anillo que también le baja a la vida de la Tenia.")]
        [SerializeField, Range(0, 1)] private float bodyDamageShare = .6f;
        [Header("Peligros")]
        [SerializeField, Range(0, 12)] private int maxLoose = 3, maxEggs = 8;
        [SerializeField] private float hazardLife = 5.5f, eggHealth = 5, launchTime = .95f;
        [Header("Diálogos")]
        [SerializeField, Min(0)] private float dialogueInterval = 5f;

        /// <summary>Carpeta de sus sonidos (Audio/Resources/SFX): cinta mojada de mil anillos, ganchos y ventosas.</summary>
        private const string Bank = "Jefe_Tenia";
        private BossSfx sfx;

        private enum State { Intro, Roam, Wind, Strike, Anchor, SurfaceCrawl, Attached, Feed, Grow, Coil, Rain, Recover, Stunned, Enrage, Berserk, Death }
        private enum Attack { Bite, Whip, Anchor, Charge, Coil, Rain, Grow }
        private State state;
        private Attack attack, last;
        private int pendingPatterns;
        private float phaseAge;
        private bool crossPlayer;
        private static int Flag(Attack pattern) => 1 << (int)pattern;
        private readonly float[] ready = new float[7];
        private readonly Collider2D[] surfaces = new Collider2D[32];
        private readonly List<TeniaPart> chain = new List<TeniaPart>();
        private TeniaPart[] pieces, loose, eggs;
        private SpriteRenderer neck, tip, warning;
        private Animator animator;
        private Hurtbox vitalBox, playerBox;
        private PlayerController player;
        private EnemyHealth health;
        private Vector2[] trail;
        private Vector2 start, goal, lastPosition, center, anchorCorner, anchorEnd, recoveryPoint;
        private Vector2 facing = Vector2.left;
        private int newest, phase = 1, feeds, grows, lost, grown, combination, attacksSinceRest;
        private float floor, left, right, ceiling, elapsed, duration, damageInFeed, nextFeed, nextGrow, nextTalk, nextHit, nextShed, radius;
        private bool started, ended;
        // Su lomo es plataforma: un tablón de un solo sentido sobre cada anillo que va más o menos plano.
        private BoxCollider2D[] decks;
        // BERSERK (fase 3): zigzag por toda la pantalla a máxima velocidad.
        private Vector2[] zigzag;
        private int zigIndex;
        private float nextBerserk, weave;
        private const float SampleDistance = .12f;
        private struct Effect
        {
            public SpriteRenderer view;
            public string clip;
            public Vector2 from, to;
            public float age, life;
        }
        private readonly Effect[] effects = new Effect[24];

        public bool Alive => health != null && health.IsAlive && state != State.Death;
        public EnemyData SegmentData => segmentData;
        public EnemyHealth Vital => health;
        public Sprite Portrait => headRenderer != null ? headRenderer.sprite : null;
        private Vector2 Position => transform.position;
        private Vector2 Target => playerBox != null ? playerBox.Center : Position;
        private float Speed => speeds[phase - 1] * Agility;
        // Entre menos anillos le quedan, más ágil: se mueve, apunta y se recupera más rápido.
        private float Agility => Mathf.Lerp(maxAgility, 1f,
            Mathf.InverseLerp(minSegments, Mathf.Max(minSegments + 1, initialSegments), chain.Count));
        private float Progress => Mathf.Clamp01(elapsed / duration);
        private Vector2 Clamp(Vector2 p) => new Vector2(Mathf.Clamp(p.x, left, right), Mathf.Clamp(p.y, floor, ceiling));

        private void Awake()
        {
            health = GetComponent<EnemyHealth>();
            vitalBox = GetComponent<Hurtbox>();
            sfx = BossSfx.For(this, Bank);
            BeginPhase(1);
        }

        private void BeginPhase(int number)
        {
            phase = number;
            phaseAge = 0;
            if (phase == 1)
            {
                pendingPatterns = Flag(Attack.Bite) | Flag(Attack.Whip) | Flag(Attack.Charge);
                health.HealthFloor01 = phaseTwo;
            }
            else if (phase == 2)
            {
                pendingPatterns = Flag(Attack.Rain) | Flag(Attack.Grow) | Flag(Attack.Coil) | Flag(Attack.Anchor);
                health.HealthFloor01 = phaseThree;
            }
            else
            {
                pendingPatterns = Flag(Attack.Bite) | Flag(Attack.Charge);
                health.HealthFloor01 = .01f;
            }
        }

        private void OnEnable() { health.Hit += OnHit; health.Died += OnDeath; }
        private void OnDisable() { health.Hit -= OnHit; health.Died -= OnDeath; }
        private void OnDestroy() { if (started && !ended) GameplayEvents.RaiseBossEnded(); }

        private SpriteRenderer View(string label, int order)
        {
            var obj = new GameObject(label);
            obj.transform.SetParent(transform, false);
            var renderer = obj.AddComponent<SpriteRenderer>();
            renderer.sortingOrder = order;
            return renderer;
        }

        private TeniaPart[] Pool(string label, int capacity)
        {
            var pool = new TeniaPart[capacity];
            for (int i = 0; i < capacity; i++)
            {
                var obj = new GameObject(label + i);
                obj.transform.SetParent(transform, false);
                obj.layer = gameObject.layer;
                pool[i] = obj.AddComponent<TeniaPart>();
                pool[i].Init(this, i);
            }
            return pool;
        }

        private void Start()
        {
            left = WalkableArea.MinX + 1;
            right = Mathf.Max(left, WalkableArea.MaxX - 1);
            floor = Position.y + .75f;
            ceiling = Mathf.Max(floor, Mathf.Min(floor + arenaHeight, WalkableArea.LevelBounds.yMax - .8f));
            var ground = new ContactFilter2D { useTriggers = false };
            ground.SetLayerMask(PhysicsLayers.GroundMask);
            Physics2D.OverlapBox(new Vector2((left+right)*.5f, (floor+ceiling)*.5f),
                new Vector2(right-left, ceiling-floor), 0, ground, surfaces);
            facing = Position.x > (left + right) * .5f ? Vector2.left : Vector2.right;
            transform.position = Clamp(new Vector2(Position.x, floor + .3f));
            animator = headRenderer.gameObject.AddComponent<Animator>();
            animator.runtimeAnimatorController = art.controller;
            health.SetFlashRenderers(headRenderer);
            health.DamageScale = IncomingScale;
            health.Accepts = FirstHitOfAttack;
            health.DeathAnimTime = 2;
            neck = View("Cuello vital", 64);
            tip = View("Extremo posterior", 0);
            warning = View("Aviso de impacto", 70);
            warning.sprite = art.Frame("Growth", .34f);
            warning.color = new Color(1, .4f, .12f, .85f);
            pieces = Pool("Anillo ", Mathf.Clamp(maxSegments, 1, 64));
            loose = Pool("Proglótido libre ", maxLoose);
            eggs = Pool("Huevo ", maxEggs);
            decks = new BoxCollider2D[pieces.Length];
            for (int i = 0; i < decks.Length; i++)
            {
                var deck = new GameObject("Lomo " + i) { layer = PhysicsLayers.Ground };
                deck.transform.SetParent(transform, false);
                var box = deck.AddComponent<BoxCollider2D>();
                box.usedByEffector = true;
                box.offset = new Vector2(0, -.125f);
                var effector = deck.AddComponent<PlatformEffector2D>();
                effector.useOneWay = true;
                effector.surfaceArc = 160;
                deck.AddComponent<ShotPassThrough>();   // te paras en su lomo, pero los disparos lo atraviesan
                deck.SetActive(false);
                decks[i] = box;
            }
            for (int i = 0; i < effects.Length; i++)
            {
                effects[i].view = View("Efecto", 69);
                effects[i].view.enabled = false;
            }
            trail = new Vector2[Mathf.CeilToInt((pieces.Length + 5) * spacing / SampleDistance) + 4];
            // Seed a bent ribbon into the arena, including when spawned against a wall.
            for (int i = 0; i < trail.Length; i++)
            {
                float d = i * SampleDistance;
                float inset = Mathf.Abs(Position.x - (facing.x < 0 ? right : left));
                float dx = d <= inset ? -d : d - 2 * inset;
                trail[(trail.Length - i) % trail.Length] = Clamp(Position + new Vector2(facing.x * dx, Mathf.Min(d, 1.8f)));
            }
            lastPosition = Position;
            for (int i = 0; i < Mathf.Clamp(initialSegments, 1, pieces.Length); i++) AddPiece(false);
            Layout(1);
            Set(State.Intro, 1f, "Idle");
            started = true;
            GameplayEvents.RaiseBossStarted("TENIA — La Devoradora de los Mil Anillos", health);
            sfx.Play("Entra");
        }

        private void Set(State next, float seconds, string clip)
        {
            if ((next == State.Recover || next == State.Stunned) &&
                (state == State.Strike || state == State.Coil || state == State.Grow || state == State.Feed ||
                 (state == State.Attached && maxFeeds == 0)))
                pendingPatterns &= ~Flag(attack);
            recoveryPoint = next == State.Recover && state == State.Strike && attack != Attack.Whip
                ? Vector2.MoveTowards(Position, start, 1.4f) : Position;
            state = next;
            elapsed = 0;
            duration = Mathf.Max(.05f, seconds);
            warning.enabled = next == State.Wind || next == State.Rain;
            animator.speed = 1;
            animator.Play("Base Layer." + clip, 0, 0);
            if (next == State.Strike && attack != Attack.Whip)
                animator.speed = (phase == 3 ? 11f / 30 : .5f) / duration;
        }

        private void Talk(string key)
        {
            if (Time.time >= nextTalk && DialogueEvents.Raise(health, key)) nextTalk = Time.time + dialogueInterval;
        }
        internal void Resisted() => Talk("medicamento_incorrecto");

        /// <summary>
        /// Golpe a un anillo: también le baja vida a la Tenia (una parte del daño, con los mismos multiplicadores que la
        /// cabeza: aturdida recibe más). Cuenta para interrumpirla mientras se alimenta o se regenera.
        /// </summary>
        internal void BodyHit(DamageInfo hit, float dealt)
        {
            if (!Alive || dealt <= 0f) return;
            float amount = dealt * bodyDamageShare * IncomingScale(hit);
            float left01 = health.Health01 - amount / health.Data.maxHealth;
            if (health.HealthFloor01 > 0f) left01 = Mathf.Max(left01, health.HealthFloor01);
            if (left01 <= 0f) { health.Kill(); return; }
            health.SetHealth01(left01);
            if ((state == State.Feed || state == State.Grow) && (damageInFeed += amount) >= interruptDamage)
                Interrupt();
        }

        /// <summary>Le cortaste la comida o la regeneración: se queja y queda aturdida.</summary>
        private void Interrupt()
        {
            sfx.Cancel("Chupa");
            sfx.Cancel("Regenera");
            sfx.Play("Queja");
            Talk("interrumpe");
            Set(State.Stunned, stunTime, "Hurt");
        }

        private void OnHit(DamageInfo info, HitResult result)
        {
            if (!started || !result.Landed || !health.IsAlive || health.Health01 <= 0) return;
            if ((state == State.Feed || state == State.Grow) && (damageInFeed += result.damageDealt) >= interruptDamage) Interrupt();
        }

        // Un mismo ataque (un cuchillazo, una explosión, una cápsula) le pega a la Tenia UNA sola vez en todo el cuerpo.
        // Si no, al enrollarse o al alimentarse (cabeza y anillos encimados) cada golpe contaba por cada pieza.
        private int gateFrame = -1;
        private readonly List<Vector3> gateHits = new List<Vector3>(8);
        internal bool FirstHitOfAttack(DamageInfo hit)
        {
            if (hit.sourceTeam != Team.Player) return true;
            if (gateFrame != Time.frameCount) { gateFrame = Time.frameCount; gateHits.Clear(); }
            var key = new Vector3(hit.sourcePosition.x, hit.sourcePosition.y, (int)hit.kind + (hit.fromBomb ? 100 : 0));
            for (int i = 0; i < gateHits.Count; i++)
                if ((gateHits[i] - key).sqrMagnitude < .000001f) return false;
            gateHits.Add(key);
            return true;
        }

        private float IncomingScale(DamageInfo hit) => state == State.Stunned ? 1.35f : 1f;

        private void OnDeath(EnemyHealth sender)
        {
            if (ended) return;
            ended = true;
            nextShed = 0;
            if (started)
            {
                Set(State.Death, 1.55f, "Death");
                vitalBox.enabled = false;
                foreach (TeniaPart p in chain) p.Box.enabled = false;
                foreach (BoxCollider2D d in decks) if (d != null) d.gameObject.SetActive(false);
                foreach (TeniaPart p in loose) p.gameObject.SetActive(false);
                foreach (TeniaPart p in eggs) p.gameObject.SetActive(false);
                foreach (var e in effects) e.view.enabled = false;   // (su grito de muerte lo hace sonar EnemyHealth)
            }
            GameplayEvents.RaiseBossEnded();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (!started || dt <= 0) return;
            elapsed += dt;
            if (state == State.Death)
            {
                while (chain.Count > 0 && elapsed >= nextShed)
                {
                    sfx.Play("Suelta", chain[chain.Count - 1].transform.position, .45f, .9f + .5f * elapsed);   // se deshace anillo por anillo
                    Remove(chain[chain.Count - 1], false);
                    nextShed += 1f / Mathf.Max(1, initialSegments);
                }
                tip.enabled = chain.Count > 0;
                neck.enabled = elapsed < 1f;
                DrawEffects(dt);
                return;
            }
            if (player != PlayerController.Current)
            {
                player = PlayerController.Current;
                playerBox = player != null ? player.GetComponent<Hurtbox>() : null;
            }
            if (playerBox == null || !playerBox.IsAlive) return;
            // Cortar anillos debe dar ventaja incluso si impide presentar una maniobra.
            if (chain.Count < 4) pendingPatterns &= ~Flag(Attack.Whip);
            if (phase == 2)
            {
                if (maxLoose == 0 || !CanShed()) pendingPatterns &= ~Flag(Attack.Rain);
                if (maxRegenerations == 0 || regrowCount == 0) pendingPatterns &= ~Flag(Attack.Grow);
                if (chain.Count < 8 || right-left < 6 || ceiling-floor < 3) pendingPatterns &= ~Flag(Attack.Coil);
            }
            phaseAge += dt;
            bool readyToAdvance = pendingPatterns == 0 || phaseAge >= phasePatternTimeout[phase - 1];
            if (phase == 3 && readyToAdvance) health.HealthFloor01 = 0;
            if (phase == 2 && readyToAdvance && health.Health01 <= phaseThree + .00001f)
            {
                BeginPhase(3);
                combination = 0;
                nextShed = 0;
                sfx.Play("Enfurece");
                DialogueEvents.Raise(health, "final");
                Set(State.Enrage, 1.1f, "Enrage");
            }
            else if (phase == 1 && readyToAdvance && health.Health01 <= phaseTwo + .00001f)
            {
                BeginPhase(2);
                sfx.Play("Ruge");
                DialogueEvents.Raise(health, "fase2");
            }
            if (phase == 3 && chain.Count > Mathf.Max(minSegments, frenzySegments) && Time.time >= nextShed)
            {
                nextShed = Time.time + .14f;
                Remove(chain[chain.Count - 1], false);
            }
            TickState(dt);
            RecordTrail();
            int ride = RiderDeck(out Vector2 rideFrom);
            Layout(dt);
            // Si vas parado en su lomo, te lleva con él (sin tirones si el cuerpo se reacomoda de golpe).
            if (ride >= 0 && decks[ride].gameObject.activeSelf)
            {
                Vector2 delta = (Vector2)decks[ride].transform.position - rideFrom;
                if (delta.sqrMagnitude < .36f) player.Motor.Body.position += delta;
            }
            Hazards(loose, dt);
            Hazards(eggs, dt);
            DrawEffects(dt);
        }

        private void Roam()
        {
            crossPlayer = !crossPlayer;
            float side = Position.x < Target.x ? -1f : 1f;
            float flank = side * (crossPlayer ? -3.5f : 2.5f);
            float height = crossPlayer ? Random.Range(1.4f, ceiling - floor - .3f) : Random.Range(0f, 1.2f);
            // Casi siempre recorre la pantalla: a la orilla contraria, a una esquina o pasando por encima de ti,
            // a cualquier altura. Solo a veces se queda cerca para atacar.
            float roll = Random.value;
            if (roll < .45f)
            {
                // A la otra mitad de la pantalla (cruza por donde estás).
                float half = (left + right) * .5f;
                flank = (Position.x < half ? Random.Range(half, right) : Random.Range(left, half)) - Target.x;
                height = Random.Range(0f, ceiling - floor);
            }
            else if (roll < .7f)
            {
                // A una esquina (arriba o abajo).
                flank = (Random.value < .5f ? left : right) - Target.x;
                height = Random.value < .5f ? ceiling - floor : 0f;
            }
            goal = Clamp(new Vector2(Target.x + flank, floor + Mathf.Max(0, height)));
            weave = Random.Range(.8f, 1.6f) * (Random.value < .5f ? -1 : 1);
            // Tiempo para llegar de verdad (antes se cortaba a medio camino y se quedaba en la misma zona).
            float travel = Vector2.Distance(Position, goal) / Mathf.Max(.1f, Speed);
            Set(State.Roam, Mathf.Clamp(travel + .1f, decisionTime / Agility, 2.4f), phase == 3 ? "EnragedIdle" : "Move");
        }

        private void StartBerserk()
        {
            bool toRight = Position.x < (left + right) * .5f;
            float mid = (floor + ceiling) * .5f;
            zigzag = new Vector2[7];
            for (int k = 0; k < zigzag.Length; k++)
            {
                bool farSide = (k % 2 == 0) == toRight;
                float y = k % 2 == 0 ? Random.Range(mid, ceiling - .2f) : Random.Range(floor + .1f, mid);
                zigzag[k] = Clamp(new Vector2(farSide ? right - .3f : left + .3f, y));
            }
            zigIndex = 0;
            sfx.Play("Ruge", 1f, 1.12f);
            Shake(.4f, .5f);
            Set(State.Berserk, 7f, "Move");
            animator.speed = 2.2f;
        }

        private static void Shake(float strength, float time)
        {
            Camera cam = Camera.main;
            if (cam != null && cam.TryGetComponent(out GameCamera gameCamera)) gameCamera.Shake(strength, time);
        }

        /// <summary>¿En qué anillo vas parado? (y dónde estaba su lomo antes de moverse este cuadro).</summary>
        private int RiderDeck(out Vector2 at)
        {
            at = default;
            if (player == null || player.Motor == null || player.Motor.Velocity.y > .5f) return -1;
            Vector2 feet = player.Position;
            for (int i = 0; i < chain.Count && i < decks.Length; i++)
            {
                BoxCollider2D d = decks[i];
                if (!d.gameObject.activeSelf) continue;
                Vector2 top = d.transform.position;
                float dy = feet.y - top.y;
                if (Mathf.Abs(feet.x - top.x) <= d.size.x * .5f + .1f && dy > -.3f && dy < .35f) { at = top; return i; }
            }
            return -1;
        }

        private void FinishRain()
        {
            pendingPatterns &= ~Flag(Attack.Rain);
            for (int i = 0; i < 2 && CanShed() && Free(loose) != null; i++)
                Release(chain[chain.Count-1], Clamp(goal+Vector2.right*i*1.8f));
            if (phase == 2 && ready[(int)Attack.Bite] <= Time.time &&
                Vector2.Distance(Position,Target) <= reach && Random.value < .5f)
            {
                last = attack = Attack.Bite;
                ready[(int)attack] = Time.time + biteCooldown;
                combination = 0;
                Wind();
                return;
            }
            AfterAttack();
        }

        /// <summary>
        /// Al terminar un ataque: tras varios seguidos se cansa un momento (aturdida: recibe más daño), como el Bezoar;
        /// si no, se recupera (más rápido entre más ágil).
        /// </summary>
        private void AfterAttack(string clip = "Recover", float scale = 1f)
        {
            int restEvery = phase == 1 ? 4 : phase == 2 ? 5 : 6;
            if (++attacksSinceRest >= restEvery)
            {
                attacksSinceRest = 0;
                Dizzy(stunTime * (phase == 1 ? .8f : .6f));
            }
            else Set(State.Recover, recovery * scale / Agility, clip);
        }

        /// <summary>Se cansa: queda aturdida (recibe más daño).</summary>
        private void Dizzy(float seconds)
        {
            Talk("aturdida");
            Set(State.Stunned, seconds, "Hurt");
            sfx.Play("Aturdida", .8f);
        }

        private void Choose()
        {
            if (phase == 3 && nextBerserk > 0 && Time.time >= nextBerserk) { StartBerserk(); return; }
            float distance = Vector2.Distance(Position, Target);
            float best = -1;
            Attack choice = Attack.Bite;
            for (int i = 0; i < ready.Length; i++)
            {
                Attack option = (Attack)i;
                if (ready[i] > Time.time) continue;
                if (option == Attack.Coil && (phase == 1 || right-left < 6 || ceiling-floor < 3 || chain.Count < 6)) continue;
                if (option == Attack.Grow && (phase == 3 || grows >= maxRegenerations || chain.Count >= initialSegments || Time.time < nextGrow)) continue;
                if (option == Attack.Rain && (phase != 2 || !CanShed() || Free(loose) == null)) continue;
                if (option == Attack.Whip && chain.Count < 4) continue;
                if (option == Attack.Anchor && phase == 3) continue;
                float score = Random.value + (option == last ? -.8f : 0);
                if ((pendingPatterns & Flag(option)) != 0) score += 3;
                if (option == Attack.Rain && (pendingPatterns & Flag(Attack.Rain)) != 0) score += 2;
                if (option == Attack.Bite && distance < reach) score += .35f;
                if (option == Attack.Charge && distance > reach) score += .35f;
                // Desde la fase 2 prefiere los latigazos y enredarse.
                if (phase >= 2 && (option == Attack.Whip || option == Attack.Coil)) score += .6f;
                if (score > best) { best = score; choice = option; }
            }
            if (best < 0) { Roam(); return; }
            last = attack = choice;
            start = Position;
            float cooldown;
            switch (attack)
            {
                case Attack.Anchor:
                    if (!SelectSurface())
                    {
                        pendingPatterns &= ~Flag(Attack.Anchor);
                        Roam();
                        ready[(int)attack] = Time.time + anchorCooldown;
                        return;
                    }
                    Set(State.Anchor, Vector2.Distance(Position, goal)/Speed+.05f, "Move");
                    cooldown = anchorCooldown;
                    break;
                case Attack.Grow:
                    grows++;
                    grown = 0;
                    damageInFeed = 0;   // si le pegas fuerte mientras se regenera, la interrumpes
                    nextGrow = Time.time + regrowCooldown;
                    Set(State.Grow, 1.65f, "Regenerate");
                    Talk("regenera"); sfx.Charge("Regenera", duration, .9f); Fx("Growth", neck.transform.position, Position, 1, 1.3f);
                    cooldown = regrowCooldown;
                    break;
                case Attack.Rain:
                    goal = Clamp(new Vector2(Target.x, floor));
                    Set(State.Rain, windup, "Laugh");
                    sfx.Charge("CargaLluvia", duration, .9f);
                    cooldown = shedCooldown;
                    break;
                case Attack.Coil:
                    radius = Mathf.Min(2.7f, (ceiling-floor)*.48f, (right-left)*.32f) * (chain.Count < 10 ? .8f : 1f);
                    center = new Vector2(Mathf.Clamp(Target.x,left+radius,right-radius),Mathf.Clamp(Target.y,floor+radius,ceiling-radius));
                    Set(State.Coil, coilTime, "Move");
                    sfx.Charge("Enrosca", duration, .9f);
                    cooldown = coilCooldown;
                    break;
                default:
                    combination = 0;
                    Wind();
                    cooldown = attack == Attack.Bite ? biteCooldown : attack == Attack.Charge ? chargeCooldown : whipCooldown;
                    break;
            }
            ready[(int)choice] = Time.time + Mathf.Max(.2f,cooldown / Agility);
        }

        private void Wind()
        {
            start = Position;
            float range = reach * (attack == Attack.Charge ? 2.3f : phase == 3 ? 1.45f : 1f);
            goal = Clamp(Vector2.MoveTowards(start, Target, range));
            if (attack == Attack.Charge)
            {
                float side = Target.x >= start.x ? 1f : -1f;
                goal = Clamp(Vector2.MoveTowards(start, Target + Vector2.right * (side * 2.8f), range));
            }
            if (attack == Attack.Whip) goal = Clamp(Vector2.MoveTowards(chain[chain.Count-1].transform.position, Target, reach));
            Set(State.Wind, windup * (phase == 3 ? .65f : 1f) * (combination > 0 ? .6f : 1f) / Agility, "BiteWindup");
            sfx.Charge(attack == Attack.Whip ? "CargaLatigo" : attack == Attack.Charge ? "CargaEmbiste" : "CargaMuerde", duration, .85f);
            if (attack == Attack.Bite) Talk("muerde");
        }

        // Crawl around the side and under a real tissue platform. The underside is a
        // reachable ceiling even in arenas without a collider across the top of the screen.
        private bool SelectSurface()
        {
            int candidates = 0;
            foreach (Collider2D surface in surfaces)
            {
                if (surface == null || !surface.isActiveAndEnabled) continue;
                Bounds b = surface.bounds;
                if (b.min.y < floor + .75f || b.max.y > ceiling || b.size.x < 1.1f) continue;
                if (Random.Range(0, ++candidates) != 0) continue;
                float side = Position.x < b.center.x ? -1f : 1f;
                float edge = b.center.x + side * (b.extents.x + .35f);
                goal = Clamp(new Vector2(edge, b.max.y + .1f));
                anchorCorner = Clamp(new Vector2(edge, b.min.y - .38f));
                anchorEnd = Clamp(new Vector2(b.center.x - side * b.extents.x * .35f, anchorCorner.y));
            }
            return candidates > 0;
        }

        private void TickState(float dt)
        {
            if (warning.enabled)
            {
                warning.transform.position = goal;
                warning.transform.localScale = Vector3.one * (.65f + .24f * Mathf.Sin(Progress * 15));
            }
            switch (state)
            {
                case State.Intro:
                    if (Progress >= 1) Roam();
                    break;
                case State.Enrage:
                    // Se enoja: modo BERSERK de inmediato.
                    if (Progress >= 1) StartBerserk();
                    break;
                case State.Berserk:
                    Approach(zigzag[zigIndex], Speed * 2.6f, dt);
                    sfx.Hold("Repta", .7f, 1.5f);
                    Contact(Position, .85f, biteDamage * .7f);
                    if (Vector2.Distance(Position, zigzag[zigIndex]) < .15f)
                    {
                        Shake(.2f, .15f);
                        sfx.Play("Azota", .9f);   // pega en la orilla y sale para el otro lado
                        zigIndex++;
                    }
                    if (zigIndex >= zigzag.Length || Progress >= 1)
                    {
                        // Termina agotada un momento: tu oportunidad.
                        nextBerserk = Time.time + 11f;
                        Dizzy(stunTime * .7f);
                    }
                    break;
                case State.Recover:
                    Approach(recoveryPoint,Speed*.75f,dt);
                    if (Progress >= 1) Roam();
                    break;
                case State.Stunned:
                    if (elapsed >= .28f && elapsed-dt < .28f) { animator.Play("Base Layer.Stunned"); Talk("aturdida"); }
                    if (Progress >= 1) Roam();
                    break;
                case State.Roam:
                    // Avanza ondulando como serpiente, no en línea recta.
                    Approach(goal + Vector2.up * (Mathf.Sin(elapsed * 6f) * weave * (1 - Progress)), Speed, dt);
                    sfx.Hold("Repta", .4f, .85f + .15f * phase);
                    Contact(Position,.5f,contactDamage);
                    if (Progress >= 1 || (elapsed >= decisionTime / Agility && Vector2.Distance(Position, goal) < .25f)) Choose();
                    break;
                case State.Wind:
                    if (Progress < 1) break;
                    Set(State.Strike, attack == Attack.Whip ? .7f : phase == 3 ? .32f : .5f,
                        attack == Attack.Whip ? "Move" : phase == 3 ? "EnragedBite" : "Bite");
                    sfx.Play(attack == Attack.Whip ? "Latigo" : attack == Attack.Charge ? "Embiste" : "Muerde", 1f, combination > 0 ? 1.1f : 1f);
                    if (attack != Attack.Whip) Fx("BiteFx", goal, goal, .48f, 1.4f);
                    break;
                case State.Strike:
                    if (attack != Attack.Whip)
                    {
                        Move(Vector2.Lerp(start,goal,Mathf.SmoothStep(0,1,Progress)));
                        if (Progress >= .24f && Progress <= .82f) Contact(Position,.82f,biteDamage);
                    }
                    if (Progress < 1) break;
                    // Latigazos encadenados: uno en la fase 1, dos en la 2, tres en la 3.
                    if (attack == Attack.Whip && chain.Count >= 4 && combination < phase - 1)
                    {
                        combination++;
                        Wind();
                        break;
                    }
                    if (phase == 3 && attack == Attack.Bite && combination++ == 0 && Random.value < .55f) Wind();
                    else if (phase == 3 && attack == Attack.Bite && combination > 1 &&
                        Vector2.Distance(Position, Target) > 1.8f)
                        Dizzy(stunTime);
                    else AfterAttack();
                    break;
                case State.Anchor:
                    Approach(goal,Speed,dt);
                    if (Progress < 1) break;
                    goal = anchorCorner;
                    Set(State.SurfaceCrawl, 2, "Move");
                    break;
                case State.SurfaceCrawl:
                    Approach(goal,Speed,dt);
                    if (Vector2.Distance(Position,goal) > .04f) break;
                    if (goal != anchorEnd) { goal = anchorEnd; break; }
                    Fx("Suction",Position,Position,.7f,1.2f);
                    sfx.Play("Ventosa");
                    Set(State.Attached,.75f,"Attach");
                    break;
                case State.Attached:
                    if (Progress < 1) break;
                    if (phase == 2 && feeds < maxFeeds && Time.time >= nextFeed)
                    {
                        feeds++;
                        damageInFeed = 0;
                        nextFeed = Time.time + feedCooldown;
                        Talk("absorbe");
                        Set(State.Feed,feedTime,"Feed");
                    }
                    else Set(State.Recover,recovery,"Detach");
                    break;
                case State.Feed:
                    sfx.Hold("Chupa", .7f, .9f + .3f * Progress);
                    if ((int)(elapsed*4) != (int)((elapsed-dt)*4))
                        Fx("Nutrients", Clamp(Position+Random.insideUnitCircle*2.5f),Position,.65f,.9f);
                    if (Progress < 1) break;
                    health.Heal(Mathf.Clamp((phaseTwo-health.Health01)*health.Data.maxHealth,0,feedHeal));
                    AfterAttack("Detach");
                    break;
                case State.Grow:
                    int due = Mathf.FloorToInt(Progress * regrowCount);
                    while (grown < due && chain.Count < Mathf.Min(initialSegments,pieces.Length))
                    {
                        AddPiece(true);
                        grown++;
                        // Cada anillo nuevo le regresa vida (sin pasarse de la fase en la que va).
                        float cap = phase == 1 ? 1f : phaseTwo;
                        float heal = Mathf.Min(health.Data.maxHealth * growHeal, (cap - health.Health01) * health.Data.maxHealth);
                        if (heal > 0) { health.Heal(heal); Fx("Nutrients", Position, Position, .55f, 1.1f); }
                    }
                    if (Progress >= 1) AfterAttack();
                    break;
                case State.Coil:
                    float angle = Mathf.Lerp(-48,225,Progress) * Mathf.Deg2Rad;
                    Vector2 point = center + new Vector2(Mathf.Cos(angle),Mathf.Sin(angle)) * Mathf.Lerp(radius,radius*.55f,Progress);
                    Approach(point,Speed*2.4f,dt);
                    if (Progress >= 1 || (Progress > .4f && Vector2.Distance(Target,center) > radius+.5f))
                    {
                        // Te enredó: si sigues adentro, aprieta y te muerde (en la fase 3, mordidas dobles).
                        if (Vector2.Distance(Target, center) <= radius + .3f)
                        {
                            Talk("muerde");
                            last = attack = Attack.Bite;
                            combination = phase == 3 ? 0 : 1;
                            Wind();
                        }
                        else
                        {
                            sfx.Cancel("Enrosca");   // te saliste a tiempo: el apretón se corta
                            AfterAttack("Recover", 1.4f);
                        }
                    }
                    break;
                case State.Rain:
                    if (Progress >= 1) FinishRain();
                    break;
            }
        }

        private void Move(Vector2 pos)
        {
            Vector2 delta = pos - Position;
            if (delta.sqrMagnitude > .000001f)
            {
                facing = delta.normalized;
                if (Mathf.Abs(facing.x) > .12f) headRenderer.flipX = facing.x < 0;
            }
            transform.position = Clamp(pos);
        }
        private void Approach(Vector2 target, float speed, float dt) => Move(Vector2.MoveTowards(Position,target,speed*dt));
        private void RecordTrail()
        {
            Vector2 delta = Position - lastPosition;
            float length = delta.magnitude;
            Vector2 direction = length > 0 ? delta/length : facing;
            while (length >= SampleDistance)
            {
                lastPosition += direction*SampleDistance;
                newest = (newest+1)%trail.Length;
                trail[newest] = lastPosition;
                length -= SampleDistance;
            }
        }

        private Vector2 Trace(float d)
        {
            float residual = Vector2.Distance(Position,lastPosition);
            if (d <= residual) return Vector2.MoveTowards(Position,lastPosition,d);
            float n = (d-residual)/SampleDistance;
            int i = Mathf.Min((int)n,trail.Length-2);
            int a = (newest-i+trail.Length)%trail.Length;
            return Vector2.Lerp(trail[a],trail[(a-1+trail.Length)%trail.Length], n-i);
        }

        private static TeniaPart Free(TeniaPart[] pool)
        {
            foreach (TeniaPart p in pool) if (!p.gameObject.activeSelf) return p;
            return null;
        }

        private void AddPiece(bool atNeck)
        {
            TeniaPart p = Free(pieces);
            if (p == null) return;
            Vector2 pos = atNeck ? Position : Trace((chain.Count+1.5f)*spacing);
            p.Spawn(Kind.Immature,segmentData.maxHealth,spacing*1.65f,pos);
            if (atNeck) chain.Insert(0,p); else chain.Add(p);
            Reorder();
        }
        private void Reorder()
        {
            for (int i = 0; i < chain.Count; i++)
            {
                float ratio = (i+.5f)/chain.Count;
                Kind kind = i == 0 || ratio < immatureFraction ? Kind.Immature : ratio < immatureFraction+matureFraction ? Kind.Mature : Kind.Gravid;
                var p = chain[i];
                p.Resize(kind,segmentData.maxHealth * segmentHealth[(int)kind],spacing*Mathf.Lerp(1.7f,2.45f,ratio));
                p.Visual.sortingOrder = 63-i;
            }
        }

        private void Layout(float dt)
        {
            Vector2 prev = Position;
            Vector2 n = Trace(spacing*.8f);
            neck.transform.position = (prev+n)*.5f;
            neck.transform.localScale = new Vector3(spacing*1.8f,spacing*1.4f,1);
            neck.transform.rotation = Direction(prev-n);
            neck.sprite = art.Frame("Neck", Time.time*.7f);
            Vector2 offset = (n-Position)*.5f;
            vitalBox.SetBox(offset,new Vector2(1.25f+Mathf.Abs(offset.x)*2,1.2f+Mathf.Abs(offset.y)*2));
            prev = n;
            bool whip = attack == Attack.Whip && (state == State.Wind || state == State.Strike);
            float smooth = 1-Mathf.Exp(-followSpeed*dt);
            for (int i = 0; i < chain.Count; i++)
            {
                TeniaPart p = chain[i];
                float d = spacing*(1.55f+i);
                Vector2 path = Trace(d);
                Vector2 tangent = (Trace(d-.12f)-path).normalized;
                Vector2 normal = new Vector2(-tangent.y,tangent.x);
                path += normal*(Mathf.Sin(Time.time*waveFrequency-i*.52f)*waveAmplitude);
                float tail = Mathf.InverseLerp(chain.Count*.56f,chain.Count-1,i);
                if (whip && tail > 0)
                {
                    if (state == State.Wind) path.y += tail*Progress*1.65f;
                    else path = Vector2.Lerp(path+Vector2.up*tail,goal,tail*Mathf.Sin(Progress*Mathf.PI));
                }
                Vector2 pos = Vector2.Lerp(p.worldPosition,Clamp(path),smooth);
                p.worldPosition = pos;
                p.transform.position = pos;
                p.transform.rotation = Quaternion.Slerp(p.transform.rotation,Direction(prev-pos),1-Mathf.Exp(-rotationSpeed*dt));
                string sequence = p.Type == Kind.Gravid ? "Gravid" : p.Type == Kind.Mature ? "Mature" : "Immature";
                p.Visual.sprite = p.Health01 < .7f ? art.Frame("Damaged",1-p.Health01,false) : art.Frame(sequence,Time.time*.72f+p.Id*.17f);
                if (state == State.Strike && whip && tail > .4f && Progress > .15f && Progress < .82f)
                {
                    Contact(pos,.53f,whipDamage);
                    if (i == chain.Count-1 && Mathf.Abs(Progress-.45f)<dt/duration) Fx("Whip",pos,goal,.45f,2);
                }
                if (state == State.Coil && i%2 == 0) Contact(pos,.3f,contactDamage);
                UpdateDeck(i, p, pos, !(whip && tail > .3f));
                prev = pos;
            }
            for (int i = chain.Count; i < decks.Length; i++)
                if (decks[i].gameObject.activeSelf) decks[i].gameObject.SetActive(false);
            tip.enabled = chain.Count > 0;
            if (tip.enabled)
            {
                Vector2 axis = chain[chain.Count-1].transform.right;
                tip.transform.position = Clamp(prev-axis*spacing*.85f);
                tip.transform.rotation = Direction(axis);
                tip.transform.localScale = new Vector3(spacing*1.5f,spacing*.8f,1);
                tip.sprite = art.Frame("Tip",0);
            }
        }
        /// <summary>Tablón sobre el anillo si va más o menos plano (no al enredarse, en berserk ni en la cola del latigazo).</summary>
        private void UpdateDeck(int i, TeniaPart p, Vector2 pos, bool allowed)
        {
            if (i >= decks.Length) return;
            BoxCollider2D deck = decks[i];
            bool on = allowed && state != State.Coil && state != State.Berserk && Mathf.Abs(((Vector2)p.transform.right).y) < .55f;
            if (deck.gameObject.activeSelf != on) deck.gameObject.SetActive(on);
            if (!on) return;
            deck.size = new Vector2(p.size * .76f, .25f);   // no más ancho que su hurtbox: así no ataja disparos
            deck.transform.SetPositionAndRotation(pos + Vector2.up * (p.size * .24f), Quaternion.identity);
        }

        private static Quaternion Direction(Vector2 axis) => Quaternion.Euler(0,0,Mathf.Atan2(axis.y,axis.x)*Mathf.Rad2Deg);
        private void Contact(Vector2 from, float radiusHit, float damage)
        {
            if (Time.time < nextHit || !playerBox.OverlapsCircle(from,radiusHit)) return;
            nextHit = Time.time + .65f;
            HitResult result = playerBox.Damageable.ApplyDamage(DamageInfo.Create(damage,DamageKind.Contact,Team.Enemy,from));
            if (result.outcome == HitOutcome.Damaged) sfx.Play("Golpea", from, .9f);
        }

        private bool CanShed() => chain.Count > minSegments && chain[chain.Count-1].Type == Kind.Gravid;
        private void Remove(TeniaPart p, bool reorder)
        {
            Vector2 at = p.transform.position;
            Fx("Dissolve",at,at,.65f,p.size);
            chain.Remove(p);
            p.gameObject.SetActive(false);
            if (reorder) Reorder();
        }
        internal void Cut(TeniaPart p)
        {
            Vector2 at = p.transform.position;
            if (p.Type == Kind.Egg || p.Type == Kind.Loose)
            {
                Fx(p.Type == Kind.Egg ? "EggBurst" : "Dissolve",at,at,.55f,p.size);
                sfx.Play(p.Type == Kind.Egg ? "Huevo_Truena" : "Suelta", at, .45f);
                p.gameObject.SetActive(false);
                return;
            }
            lost++;
            Talk(lost%3 == 0 ? "varios" : "segmento");
            Fx("Separation",at,at,.5f,p.size);
            sfx.Play("Suelta", at, .85f);
            if (phase == 2 && p.Type == Kind.Gravid && chain.Count > minSegments && Free(loose) != null)
                Release(p,Clamp(new Vector2(at.x+Random.Range(-2f,2f),floor)));
            else Remove(p,true);
        }
        private void Release(TeniaPart p, Vector2 landing)
        {
            TeniaPart hazard = Free(loose);
            Vector2 from = p.transform.position;
            hazard.Spawn(Kind.Loose,segmentData.maxHealth*.55f,1.15f,from);
            hazard.destination = landing;
            hazard.lifetime = Mathf.Max(launchTime+1.5f,hazardLife);
            hazard.Visual.sortingOrder = 65;
            Fx("Separation",from,from,.55f,1);
            Fx("Growth",landing,landing,launchTime,1.3f);
            Remove(p,true);
        }
        private void Hazards(TeniaPart[] pool,float dt)
        {
            foreach (TeniaPart p in pool)
            {
                if (!p.gameObject.activeSelf) continue;
                p.age += dt;
                if (p.age >= p.lifetime) { Cut(p); continue; }
                bool egg = p.Type == Kind.Egg;
                float flight = Mathf.Clamp01(p.age / Mathf.Max(.15f, launchTime));
                Vector2 pos = Vector2.Lerp(p.origin,p.destination,flight)+Vector2.up*(Mathf.Sin(flight*Mathf.PI)*1.25f);
                if (!egg && flight >= 1) pos.x += Mathf.Sin((p.age-launchTime)*2)*.4f;
                p.transform.position = Clamp(pos);
                string clip = egg ? (flight < 1 ? "Projectile" : "Egg") : flight < 1 ? "Shed" : "Wriggle";
                if (!egg && p.age > launchTime+.6f && p.age < launchTime+1.65f)
                {
                    clip = "EggRelease";
                    if (!p.released && p.age > launchTime+1.12f)
                    {
                        p.released = true;
                        sfx.Play("Huevo", pos, .7f);
                        Fx("Cluster",pos,pos+Vector2.up*.35f,.5f,.9f);
                        for (int j = -1; j <= 1; j++)
                        {
                            var e = Free(eggs);
                            if (e == null) break;
                            e.Spawn(Kind.Egg,eggHealth,.55f,pos);
                            e.Visual.sortingOrder = 66;
                            e.destination = Clamp(new Vector2(pos.x+j*1.65f,floor));
                            e.lifetime = hazardLife*.8f;
                        }
                    }
                }
                p.Visual.sprite = art.Frame(clip,p.age);
                if (egg || flight >= 1) Contact(pos,egg ? .25f : .45f,egg ? eggDamage : contactDamage);
            }
        }
        private void Fx(string clip,Vector2 from,Vector2 to,float life,float size)
        {
            for (int i = 0; i < effects.Length; i++)
            {
                if (effects[i].view.enabled) continue;
                ref Effect e = ref effects[i];
                e.clip = clip; e.from = from; e.to = to; e.life = life; e.age = 0;
                e.view.transform.position = from;
                e.view.transform.localScale = Vector3.one*size;
                e.view.color = new Color(1,1,1,.78f);
                e.view.sprite = art.Frame(clip,0);
                e.view.enabled = true;
                return;
            }
        }
        private void DrawEffects(float dt)
        {
            for (int i = 0; i < effects.Length; i++)
            {
                ref Effect e = ref effects[i];
                if (!e.view.enabled) continue;
                e.age += dt;
                float t = e.age/e.life;
                e.view.enabled = t < 1;
                e.view.transform.position = Vector2.Lerp(e.from,e.to,t);
                e.view.sprite = art.Frame(e.clip,t,false);
            }
        }
    }
}
