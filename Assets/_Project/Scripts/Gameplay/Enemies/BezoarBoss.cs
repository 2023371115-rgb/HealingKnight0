using System;
using System.Collections.Generic;
using HealingKnight.Core.Damage;
using HealingKnight.Core.Pooling;
using HealingKnight.Gameplay.Audio;
using HealingKnight.Gameplay.CameraSystem;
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
    /// Jefe del Estómago: el BEZOAR. En la vida real es una bola de comida (o pelo, o chicle) que no se digiere,
    /// se queda atorada y puede tapar la salida del estómago (el píloro). Este está hecho de comida chatarra
    /// y lleno de H. pylori viviendo encima.
    ///
    /// Tres fases:
    ///  1. Normal: alterna RODAR (de orilla a orilla; brinca por encima) y LANZAR comida en arco.
    ///     Tras unos ataques se cansa y DESCANSA un ratito (ahí recibe más daño).
    ///  2. Enojado: más rápido y casi puro AZOTÓN (salta alto, a veces dos seguidos), la pantalla tiembla
    ///     fuerte y en el celular vibra. Descansa poco.
    ///  3. Agotado: casi no se mueve; jadea y avienta DULCES más seguido (dos rondas por ataque),
    ///     con un brinquito flojo de vez en cuando. Sus últimos golpes.
    /// </summary>
    [RequireComponent(typeof(EnemyHealth))]
    public class BezoarBoss : MonoBehaviour, IBossPortrait
    {
        private enum State { Intro, Idle, WindRoll, Roll, Brake, Throw, WarnSlam, Jump, Slam, Exposed, Dead }
        private enum Attack { Roll, Throw, Slam }

        /// <summary>Carpeta de sus sonidos (Audio/Resources/SFX): bola de comida pesada, blanda por fuera y dura por dentro.</summary>
        private const string Bank = "Jefe_Bezoar";
        private const float RollWindup = 0.7f;
        /// <summary>De aquí para arriba (u/s) el choque cuenta como FUERTE: retumba y tiembla el escenario.</summary>
        private const float StrongImpactSpeed = 8.5f;
        private static readonly Color ImpactColor = new Color(1f, 0.66f, 0.29f);

        [Header("Identidad")]
        [SerializeField] private string bossName = "BEZOAR";
        [SerializeField, TextArea] private string introMessage = "NODO: ¡Un bezoar! Una bola de comida que no se digiere tapa el píloro. Antibiótico contra las H. pylori que lo mantienen pegado.";
        [SerializeField, TextArea] private string defeatMessage = "NODO: ¡El bezoar se deshizo! El píloro está libre.";

        [Header("Partes")]
        [SerializeField] private Transform visual;
        [Tooltip("Caras: 0 normal, 1 enojado, 2 derrotado (si hay sprites; si no, se ignoran).")]
        [SerializeField] private GameObject[] faces;
        [SerializeField] private float radius = 1.8f;

        [Header("Rodar")]
        [SerializeField] private float rollSpeed = 7f;
        [SerializeField] private int rollPasses = 2;

        [Header("Lanzar")]
        [SerializeField] private Projectile projectilePrefab;
        [SerializeField] private LayerMask groundMask = 1 << 6;
        [SerializeField] private float projectileDamage = 10f;
        [SerializeField] private Color projectileColor = new Color(0.95f, 0.75f, 0.35f);
        [SerializeField] private int chunks = 4;
        [Tooltip("Dibujos de los pedazos que avienta (papa, dona, chicle, dulce). Vacío = bolita de color.")]
        [SerializeField] private Sprite[] chunkSprites;
        [SerializeField] private float chunkSize = 0.8f;

        [Header("Azotón (fase 2+)")]
        [SerializeField] private float jumpHeight = 6f;
        [SerializeField] private EnemyHealth minionPrefab;
        [SerializeField] private EnemyData minionData;
        [SerializeField] private int maxMinionsAlive = 3;

        [Header("Contacto")]
        [SerializeField] private float contactDamage = 16f;

        [Header("Fases (por % de vida)")]
        [SerializeField] private float phase2At = 0.66f;
        [SerializeField] private float phase3At = 0.33f;

        private EnemyHealth health;
        private BossSfx sfx;
        private ComponentPool<Projectile> pool;
        private readonly List<EnemyHealth> minions = new List<EnemyHealth>();
        private State state = State.Intro;
        private float timer, stateAge, groundY, rollDir, spin, contactCooldown, jumpOriginX, jumpTargetX;
        private float facing = 1f;   // los dibujos miran a la DERECHA: -1 = voltearlos para que mire a la izquierda
        private Sprite portrait;

        /// <summary>Su cara para la barra y los diálogos: el primer cuadro de reposo (o la pose de ataque si no hay).</summary>
        public Sprite Portrait
        {
            get
            {
                if (portrait != null) return portrait;
                Sprite[] idle = Resources.LoadAll<Sprite>("Bezoar/Reposo");
                if (idle != null && idle.Length > 0)
                {
                    Array.Sort(idle, (a, b) => string.CompareOrdinal(a.name, b.name));
                    portrait = idle[0];
                }
                else if (attackPoses != null && attackPoses.Length > 0) portrait = attackPoses[0];
                return portrait;
            }
        }
        private int passesLeft;
        private Attack lastAttack = Attack.Throw;
        private bool cracked, rollIntoSlam;
        private Sprite[] attackPoses, impactPoses;
        // Poses OPCIONALES (carpetas de PNG sueltos en Resources/Bezoar/...): si existen, se usan; si no, queda lo de siempre.
        //  Reposo   = respiración/burbujeo en bucle (fase 1)       Rodando = rodada en bucle (además del giro)
        //  Lanzando = secuencia al aventar pedazos de comida
        private Sprite[] idleLoop, rollLoop, throwLoop;
        private float sheetScale = 1f, idleScale = 1f, rollScale = 1f, throwScale = 1f;
        private SpriteRenderer poseArt, landingMark;
        private GroundPulseWave leftWave, rightWave;

        private int Phase => health.Health01 <= phase3At ? 3 : health.Health01 <= phase2At ? 2 : 1;
        private float Speed => Phase == 3 ? 0.8f : Phase == 2 ? 1.45f : 1f;
        // Ritmo de cada fase: cuántos ataques aguanta antes de descansar, cuánto descansa y la pausa entre ataques.
        private int RestEvery => Phase == 3 ? 4 : Phase == 2 ? 5 : 3;
        private float RestTime => Phase == 3 ? 1.3f : Phase == 2 ? 0.9f : 1.6f;
        private float IdleTime => Phase == 3 ? 0.45f : Phase == 2 ? 0.3f : 0.6f;
        private int attacksSinceRest, slamChain, volleysLeft, lastPhase = 1, landings;
        private float jumpTime = 1.28f, jumpPower = 1f;
        private Vector2 Center => (Vector2)transform.position + Vector2.up * radius;

        private void Awake()
        {
            health = GetComponent<EnemyHealth>();
            sfx = BossSfx.For(this, Bank);
        }
        private void OnEnable() => health.Died += OnDied;
        private void OnDisable() => health.Died -= OnDied;

        private void OnDestroy()
        {
            if (state != State.Dead) GameplayEvents.RaiseBossEnded();
            ClearSlamEffects();
            pool?.Clear();
        }

        private void Start()
        {
            groundY = transform.position.y;
            SetPos(Mathf.Clamp(transform.position.x, WalkableArea.MinX + radius, WalkableArea.MaxX - radius), groundY);
            LoadPoses();
            var previousScale = health.DamageScale;
            health.DamageScale = info => (previousScale?.Invoke(info) ?? 1f) * (state == State.Exposed ? 1.5f : 1f);
            if (projectilePrefab != null) pool = new ComponentPool<Projectile>(projectilePrefab, 8, 24);
            GameplayEvents.RaiseBossStarted(bossName, health);
            if (!string.IsNullOrEmpty(introMessage)) GameplayEvents.RaiseMessage(introMessage);
            sfx.Play("Ruge");
            Shake(0.3f, 0.6f);
            Enter(State.Intro, 1.6f);
            UpdatePose();
        }

        private void Enter(State next, float duration = 0f)
        {
            state = next;
            stateAge = 0f;
            timer = duration;
        }

        private void Update()
        {
            if (state == State.Dead) return;
            float dt = Time.deltaTime;
            stateAge += dt;
            timer -= dt;
            if (contactCooldown > 0f) contactCooldown -= dt;
            PlayerController player = PlayerController.Current;
            bool alive = player != null && player.Health != null && player.Health.IsAlive;
            if (Phase != lastPhase && state != State.Intro) OnPhaseChanged(Phase);

            switch (state)
            {
                case State.Intro:
                case State.Idle:
                    // En la fase 3 jadea (se infla y desinfla más lento y más hondo).
                    Wobble(state == State.Intro ? 0.06f : Phase == 3 ? 0.06f : 0.03f, Phase == 3 ? 5f : 9f);
                    if (state == State.Idle) sfx.Idle(Phase == 3 ? "Jadea" : "Burbujea", Phase == 3 ? 2.2f : 4f, Phase == 3 ? 3.4f : 7f);
                    if (timer <= 0f)
                    {
                        if (state == State.Intro) GoIdle();
                        else if (alive) ChooseAttack(player);
                    }
                    break;

                case State.WindRoll:
                    spin -= rollDir * 90f * dt;
                    Wobble(0.07f);
                    if (timer <= 0f)
                    {
                        Enter(State.Roll);
                        sfx.Play("Arranca", Center, 0.9f, Phase == 2 ? 1.12f : 1f);
                    }
                    break;

                case State.Roll:
                    UpdateRoll(dt);
                    break;

                case State.Brake:
                    if (timer <= 0f)
                    {
                        if (rollIntoSlam && alive) WarnSlam(player);
                        else EndAttack();
                    }
                    break;

                case State.Throw:
                    Wobble(0.04f);
                    if (timer <= 0f)
                    {
                        if (volleysLeft > 0 && alive)
                        {
                            ThrowChunks(player);
                            volleysLeft--;
                            timer = volleysLeft > 0 ? 0.38f : 0.27f;
                            if (volleysLeft > 0) sfx.Charge("CargaLanza", timer, 0.6f);
                        }
                        else EndAttack();
                    }
                    break;

                case State.WarnSlam:
                    Wobble(0.08f);
                    if (timer <= 0f)
                    {
                        jumpOriginX = transform.position.x;
                        Enter(State.Jump, jumpTime);
                        sfx.Play("Salta", Center, 0.6f + 0.3f * jumpPower, 1.25f - 0.2f * jumpPower);
                    }
                    break;

                case State.Jump:
                    UpdateJump();
                    break;

                case State.Slam:
                    if (timer <= 0f)
                    {
                        // Enojado: a veces cae y vuelve a saltar en seguida.
                        if (Phase == 2 && slamChain < 2 && alive && UnityEngine.Random.value < 0.6f) { slamChain++; WarnSlam(player); }
                        else EndAttack();
                    }
                    break;

                case State.Exposed:
                    if (timer <= 0f) GoIdle();
                    break;
            }

            RefreshLandingMark();
            if (state != State.Roll && state != State.WindRoll)
                spin = Mathf.MoveTowardsAngle(spin, 0f, 540f * dt);
            if (visual != null) visual.localRotation = Quaternion.Euler(0f, 0f, spin);
            if (state != State.Exposed && state != State.Brake) TryContactDamage(player);
            UpdateFacing(player, alive);
            UpdatePose();
        }

        private void UpdateRoll(float dt)
        {
            float min = WalkableArea.MinX + radius, max = WalkableArea.MaxX - radius;
            float x = transform.position.x + rollDir * rollSpeed * Speed * dt;
            spin -= rollDir * rollSpeed * Speed * dt / radius * Mathf.Rad2Deg;
            SetPos(Mathf.Clamp(x, min, max), groundY);
            sfx.Hold("Rueda", 0.8f, Phase == 2 ? 1.25f : 1f);
            if (x > min && x < max) return;

            HitSurface(Center + Vector2.right * rollDir * radius, rollSpeed * Speed);
            rollDir = -rollDir;
            passesLeft--;
            if (passesLeft > 0) return;

            cracked = true;
            spin = 0f;
            Effects.ParticleFX.Play(Effects.ParticleFX.Kind.Burst, Center, ImpactColor, 12);
            Enter(State.Brake, 0.28f);
        }

        /// <summary>
        /// Choca contra una superficie. Normal: un golpe seco y pesado. A gran velocidad: más fuerte, con un retumbo grave
        /// y temblor del escenario (y del celular).
        /// </summary>
        private void HitSurface(Vector2 at, float impactSpeed)
        {
            if (impactSpeed < StrongImpactSpeed)
            {
                sfx.Play("Rebota", at, 0.95f);
                Shake(0.15f, 0.25f);
                return;
            }
            sfx.Play("RebotaFuerte", at);
            sfx.Play("Temblor", at, 0.9f);
            Rumble(0.45f, 0.45f);
        }

        private void ChooseAttack(PlayerController player)
        {
            minions.RemoveAll(m => m == null || !m.IsAlive);
            slamChain = 0;
            switch (Phase)
            {
                case 3:
                    // Agotado: casi no se mueve. Dulces y más dulces; de vez en cuando un brinquito flojo.
                    if (lastAttack == Attack.Throw && attacksSinceRest == RestEvery - 1) WarnSlam(player);
                    else StartThrow(2, 0.35f);
                    return;
                case 2:
                    // Enojado: casi todo azotones; a veces rueda y remata con un azotón.
                    if (lastAttack == Attack.Slam && UnityEngine.Random.value < 0.35f) StartRoll(player, followedBySlam: true);
                    else WarnSlam(player);
                    return;
                default:
                    if (lastAttack == Attack.Roll) StartThrow(1, 0.55f);
                    else StartRoll(player, followedBySlam: false);
                    return;
            }
        }

        private void StartThrow(int volleys, float windup)
        {
            lastAttack = Attack.Throw;
            volleysLeft = volleys;
            Enter(State.Throw, windup);
            sfx.Charge("CargaLanza", windup, 0.85f);
        }

        /// <summary>Al terminar un ataque: si ya hizo varios seguidos, se cansa y descansa; si no, una pausa cortita.</summary>
        private void EndAttack()
        {
            attacksSinceRest++;
            if (attacksSinceRest >= RestEvery)
            {
                attacksSinceRest = 0;
                BeginExposure();
            }
            else GoIdle();
        }

        private void OnPhaseChanged(int phase)
        {
            lastPhase = phase;
            attacksSinceRest = 0;
            if (phase == 2)
            {
                // Se enoja: rugido, temblor fuerte y vibración.
                sfx.Play("Enfurece");
                Rumble(0.5f, 0.8f);
            }
            else if (phase == 3) sfx.Play("SeAgota");
        }

        private void StartRoll(PlayerController player, bool followedBySlam)
        {
            lastAttack = Attack.Roll;
            rollIntoSlam = followedBySlam;
            float x = transform.position.x;
            float min = WalkableArea.MinX + radius, max = WalkableArea.MaxX - radius;
            rollDir = player.Position.x >= x ? 1f : -1f;
            if ((rollDir < 0f && x <= min + 0.15f) || (rollDir > 0f && x >= max - 0.15f)) rollDir = -rollDir;
            passesLeft = followedBySlam ? 1 : Mathf.Max(1, rollPasses);
            DialogueEvents.Raise(health, "rodar");
            Enter(State.WindRoll, RollWindup);
            sfx.Charge("CargaRueda", RollWindup, 0.9f);
        }

        private void WarnSlam(PlayerController player)
        {
            lastAttack = Attack.Slam;
            // Fase 2: brinco alto y rápido (más fuerte). Fase 3: brinquito flojo y lento.
            jumpPower = Phase == 2 ? 1.3f : Phase == 3 ? 0.55f : 1f;
            jumpTime = Phase == 2 ? 1.0f : Phase == 3 ? 1.1f : 1.28f;
            float min = WalkableArea.MinX + radius, max = WalkableArea.MaxX - radius;
            jumpTargetX = Mathf.Clamp(player.Position.x, min, max);
            if (landingMark == null)
            {
                landingMark = CodeSprites.Add(transform, CodeSprites.Circle, ImpactColor, 38, Vector2.zero,
                    new Vector2(radius * 2f, 0.24f), "Aviso de impacto del Bezoar");
                landingMark.transform.SetParent(null, true);
            }
            landingMark.transform.position = new Vector2(jumpTargetX, groundY + 0.1f);
            landingMark.gameObject.SetActive(true);
            Enter(State.WarnSlam, Phase == 2 ? 0.42f : 0.55f);
            sfx.Charge("CargaSalto", timer, 0.55f + 0.35f * jumpPower);
        }

        private void UpdateJump()
        {
            float k = Mathf.Clamp01(stateAge / jumpTime);
            float lateral = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(k / 0.82f));
            float y = groundY + 4f * jumpHeight * jumpPower * k * (1f - k);
            SetPos(Mathf.Lerp(jumpOriginX, jumpTargetX, lateral), y);
            if (timer <= 0f)
            {
                SetPos(jumpTargetX, groundY);
                Landed();
            }
        }

        private void RefreshLandingMark()
        {
            if (landingMark == null || !landingMark.gameObject.activeSelf) return;
            float alpha = state == State.Jump && stateAge >= jumpTime * 0.5f
                ? 0.8f
                : 0.38f + 0.32f * Mathf.Abs(Mathf.Sin(Time.time * 16f));
            landingMark.color = new Color(ImpactColor.r, ImpactColor.g, ImpactColor.b, alpha);
        }

        private void GoIdle() => Enter(State.Idle, IdleTime);

        /// <summary>Se cansa y descansa (recibe más daño mientras).</summary>
        private void BeginExposure()
        {
            if (visual != null) visual.localScale = Vector3.one;
            Enter(State.Exposed, RestTime);
            sfx.Play("Descansa", 0.8f);
        }

        private void Landed()
        {
            if (landingMark != null) landingMark.gameObject.SetActive(false);
            ClearWaves();
            // Las ondas nacen en las orillas de su cuerpo: si te cayó encima ya te pegó el aplastón,
            // no te pegan también las dos ondas en el mismo instante.
            float waveSpeed = Phase == 2 ? 11f : Phase == 3 ? 5.5f : 8.5f;
            float edge = radius * 0.9f;
            leftWave = GroundPulseWave.Spawn(new Vector2(jumpTargetX - edge, groundY), -1f, waveSpeed, projectileDamage, ImpactColor, Bank);
            rightWave = GroundPulseWave.Spawn(new Vector2(jumpTargetX + edge, groundY), 1f, waveSpeed, projectileDamage, ImpactColor, Bank);
            cracked = true;
            // Enojado: el golpe es tan fuerte que tiembla toda la pantalla (y el celular vibra).
            var impact = new Vector2(jumpTargetX, groundY);
            if (Phase == 2)
            {
                Rumble(0.7f, 0.55f);
                sfx.Play("Azota", impact);
                sfx.Play("Temblor", impact);
            }
            else
            {
                Shake(Phase == 3 ? 0.2f : 0.35f, 0.4f);
                sfx.Play("Rebota", impact, Phase == 3 ? 0.7f : 1f, 0.9f);
            }
            // Suelta H. pylori (las que lo mantienen pegado), pero solo cada DOS caídas: si no, se llena la pantalla.
            minions.RemoveAll(m => m == null || !m.IsAlive);
            landings++;
            if (minionPrefab != null && landings % 2 == 0 && minions.Count < maxMinionsAlive)
            {
                sfx.Play("Suelta", Center, 0.7f);
                for (int i = 0; i < 2 && minions.Count < maxMinionsAlive; i++)
                {
                    Vector3 pos = (Vector3)Center + new Vector3(i == 0 ? -radius : radius, 0.3f, 0f);
                    EnemyHealth m = Instantiate(minionPrefab, pos, Quaternion.identity);
                    if (minionData != null) m.Configure(minionData, null);
                    EnemyBrain brain = m.GetComponent<EnemyBrain>();
                    if (brain != null) { if (minionData != null) brain.Configure(minionData); brain.MarkOffspring(); }
                    CharacterMotor2D motor = m.GetComponent<CharacterMotor2D>();
                    if (motor != null) motor.SetVelocity(new Vector2(i == 0 ? -5f : 5f, 6f));
                    ArenaZone.Adopt(m);
                    minions.Add(m);
                }
            }
            Enter(State.Slam, 0.26f);
        }

        private void ClearWaves()
        {
            if (leftWave != null) Destroy(leftWave.gameObject);
            if (rightWave != null) Destroy(rightWave.gameObject);
        }

        private void ClearSlamEffects()
        {
            ClearWaves();
            if (landingMark != null) Destroy(landingMark.gameObject);
        }

        private void ThrowChunks(PlayerController player)
        {
            if (pool == null) return;
            sfx.Play("Lanza", Center, 0.9f, Phase == 3 ? 0.92f : 1f);
            int n = Phase == 3 ? chunks + 3 : chunks + (Phase - 1);
            float dx = player.Position.x - Center.x;
            for (int i = 0; i < n; i++)
            {
                // Arcos de distinto largo alrededor del jugador: obliga a moverse.
                float spread = (i - (n - 1) * 0.5f) * (Phase == 3 ? 1.1f : 1.4f) + (Phase == 3 && volleysLeft % 2 == 0 ? 0.7f : 0f);
                float targetDx = dx + spread;
                float vx = Mathf.Clamp(targetDx / 1.1f, -11f, 11f);
                float vy = 9f + (i % 2) * 1.5f;
                Vector2 v = new Vector2(vx, vy);
                Projectile p = pool.Get();
                bool art = chunkSprites != null && chunkSprites.Length > 0;
                if (art) DressChunk(p, chunkSprites[UnityEngine.Random.Range(0, chunkSprites.Length)]);
                p.Launch(new ProjectileShot
                {
                    origin = Center + Vector2.up * (radius * 0.6f),
                    direction = v.normalized,
                    speed = v.magnitude,
                    range = 30f,
                    damage = projectileDamage,
                    knockback = 4f,
                    radius = 0.3f,
                    sourceTeam = Team.Enemy,
                    targetTeam = Team.Player,
                    medication = null,
                    color = art ? Color.white : projectileColor,
                    groundMask = groundMask,
                    gravity = 18f,
                    soundBank = Bank,
                    impactSound = "Pedazo_Cae"
                }, finished => pool.Release(finished));
            }
        }

        /// <summary>Le pone al proyectil el dibujo de un pedazo de comida (el pool es solo del Bezoar, así que no afecta a otros).</summary>
        private void DressChunk(Projectile p, Sprite sprite)
        {
            if (sprite == null) return;
            SpriteRenderer sr = p.GetComponentInChildren<SpriteRenderer>();
            if (sr == null) return;
            sr.sprite = sprite;
            float w = Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y);
            if (w > 0.001f) sr.transform.localScale = Vector3.one * (chunkSize / w);
        }

        private void TryContactDamage(PlayerController player)
        {
            if (player == null || contactCooldown > 0f) return;
            Hurtbox box = player.GetComponent<Hurtbox>();
            if (box == null || !box.IsAlive || !box.OverlapsCircle(Center, radius * 0.9f)) return;
            // Que te caiga encima duele, pero no tanto como para quitarte media vida de un golpe.
            bool falling = state == State.Jump || state == State.Slam;
            DamageInfo info = DamageInfo.Create(falling ? contactDamage * 0.6f : contactDamage, DamageKind.Contact, Team.Enemy, Center);
            info.knockback = 9f;
            if (box.Damageable.ApplyDamage(info).outcome == HitOutcome.Damaged) sfx.Play("Golpea", box.Center);
            contactCooldown = 1f;
        }

        private void SetPos(float x, float y) => transform.position = new Vector3(x, y, 0f);

        private void Wobble(float amount, float rate = 9f)
        {
            if (visual == null) return;
            float s = 1f + Mathf.Sin(Time.time * rate) * amount;
            visual.localScale = new Vector3(s, 2f - s, 1f);
        }

        private void LoadPoses()
        {
            if (visual == null) return;
            attackPoses = Resources.LoadAll<Sprite>("Bezoar/Atacando");
            impactPoses = Resources.LoadAll<Sprite>("Bezoar/Impactos");
            if (attackPoses.Length != 5 || impactPoses.Length != 5) return;
            Array.Sort(attackPoses, (a, b) => string.CompareOrdinal(a.name, b.name));
            Array.Sort(impactPoses, (a, b) => string.CompareOrdinal(a.name, b.name));
            poseArt = CodeSprites.AddArt(visual, attackPoses[0], radius * 2.45f, 1, Vector2.zero, "Poses del Bezoar");
            sheetScale = poseArt.transform.localScale.x;
            idleLoop = LoadLoop("Bezoar/Reposo", out idleScale);
            rollLoop = LoadLoop("Bezoar/Rodando", out rollScale);
            throwLoop = LoadLoop("Bezoar/Lanzando", out throwScale);
            health.SetFlashRenderers(visual.GetComponentsInChildren<SpriteRenderer>(true));
        }

        /// <summary>Frames sueltos de una carpeta, ordenados por nombre, escalados para medir lo mismo que las demás poses.</summary>
        private Sprite[] LoadLoop(string folder, out float scale)
        {
            scale = sheetScale;
            Sprite[] frames = Resources.LoadAll<Sprite>(folder);
            if (frames == null || frames.Length == 0) return null;
            Array.Sort(frames, (a, b) => string.CompareOrdinal(a.name, b.name));
            float w = Mathf.Max(0.01f, frames[0].bounds.size.x);
            scale = radius * 2.45f / w;
            return frames;
        }

        /// <summary>Mira hacia donde rueda; si no está rodando, hacia el caballero.</summary>
        private void UpdateFacing(PlayerController player, bool alive)
        {
            if (state == State.Dead) return;
            if (state == State.Roll || state == State.WindRoll || state == State.Brake) { if (rollDir != 0f) facing = Mathf.Sign(rollDir); }
            else if (alive && Mathf.Abs(player.Position.x - transform.position.x) > 0.3f) facing = Mathf.Sign(player.Position.x - transform.position.x);
        }

        private void UpdatePose()
        {
            int fallback = state == State.Dead ? 2 : state == State.Intro || state == State.Idle ? 0 : 1;
            if (poseArt == null)
            {
                SetFace(fallback);
                return;
            }

            float scale = sheetScale;
            Sprite pose = state switch
            {
                State.WindRoll => attackPoses[stateAge < RollWindup * 0.5f ? 0 : 1],
                State.Roll => attackPoses[2 + Mathf.FloorToInt(stateAge * 11f) % 2],
                State.Throw => attackPoses[4],
                State.WarnSlam or State.Jump => impactPoses[0],
                State.Slam => impactPoses[1],
                State.Exposed => impactPoses[4],
                State.Dead => null,
                _ => Phase == 3 ? impactPoses[3] : (cracked || Phase == 2) ? impactPoses[2] : null
            };
            // Poses opcionales nuevas, si las hay.
            if (rollLoop != null && state == State.Roll) { pose = rollLoop[Mathf.FloorToInt(stateAge * 12f) % rollLoop.Length]; scale = rollScale; }
            else if (throwLoop != null && state == State.Throw) { pose = throwLoop[Mathf.Min(throwLoop.Length - 1, Mathf.FloorToInt(stateAge * 12f))]; scale = throwScale; }
            else if (idleLoop != null && (state == State.Idle || state == State.Intro) && Phase == 1 && !cracked)
            { pose = idleLoop[Mathf.FloorToInt(stateAge * 7f) % idleLoop.Length]; scale = idleScale; }
            poseArt.enabled = pose != null;
            SetFace(pose != null ? -1 : fallback);
            if (pose == null) return;
            poseArt.sprite = pose;
            poseArt.transform.localScale = new Vector3(scale * facing, scale, 1f);
            float drop = state == State.Slam || state == State.Exposed ? radius * 0.34f : 0f;
            poseArt.transform.localPosition = Vector2.down * drop;
        }

        private void SetFace(int index)
        {
            if (faces == null) return;
            for (int i = 0; i < faces.Length; i++)
                if (faces[i] != null) faces[i].SetActive(i == index);
        }

        /// <summary>Temblor fuerte de pantalla + vibración del celular (si está activada en Opciones).</summary>
        private static void Rumble(float strength, float duration)
        {
            Shake(strength, duration);
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            if (MobileSettings.Vibrate) Handheld.Vibrate();
#endif
        }

        private static void Shake(float strength, float duration)
        {
            Camera cam = Camera.main;
            if (cam != null && cam.TryGetComponent(out GameCamera gameCamera)) gameCamera.Shake(strength, duration);
        }

        private void OnDied(EnemyHealth _)
        {
            Enter(State.Dead);
            ClearSlamEffects();
            UpdatePose();
            if (visual != null) { visual.localRotation = Quaternion.identity; visual.localScale = Vector3.one; }
            foreach (EnemyHealth m in minions)
                if (m != null) Destroy(m.gameObject);
            minions.Clear();
            GameplayEvents.RaiseBossEnded();
            if (!string.IsNullOrEmpty(defeatMessage)) GameplayEvents.RaiseMessage(defeatMessage);
            Shake(0.4f, 0.8f);
        }
    }
}
