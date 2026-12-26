using System;
using HealingKnight.Gameplay.Audio;
using HealingKnight.Gameplay.Effects;
using System.Collections.Generic;
using HealingKnight.Core.Damage;
using HealingKnight.Core.Pooling;
using HealingKnight.Gameplay.Combat;
using HealingKnight.Gameplay.Level;
using HealingKnight.Gameplay.Movement;
using HealingKnight.Gameplay.Player;
using UnityEngine;
using HealingKnight.Gameplay.Dialogue;

namespace HealingKnight.Gameplay.Enemies
{
    /// <summary>
    /// Jefe volador de los Pulmones: la nave de tuberculosis (estilo nave de Metal Slug), blindada con cera como la bacteria real.
    /// Flota arriba de la arena siguiendo al jugador y alterna ataques:
    ///  - Ráfaga: abre sus celdas (brillan como aviso) y dispara un abanico apuntado al jugador.
    ///  - Bombardeo: cruza la arena soltando esporas que caen en línea recta. Se esquivan moviéndote o con la burbuja.
    ///  - Enjambre (fase 2): abre la compuerta y suelta bacterias.
    ///  - Misil (fase 3): sigue al jugador con una marca, fija el objetivo y dispara una sola vez.
    /// Tras el bombardeo o el misil se abre el núcleo durante la recuperación.
    /// </summary>
    [RequireComponent(typeof(EnemyHealth))]
    public class HiveBoss : MonoBehaviour
    {
        private enum State { Intro, Patrol, SprayWarning, Spray, BombWarning, Bombing, Swarm, MissileWarning, MissileFlight, Recover, Dead }
        private enum Attack { Spray, Bombing, Swarm }

        private const int ShipPoseCount = 12;
        private const float BombWarningTime = 0.8f;
        private const float MissileWarningTime = 1.25f;
        private const float MissileLockTime = 0.45f;
        private const float MissileRadius = 1.45f;
        private const float RecoveryTime = 1.65f;
        private static readonly Color BombMarkColor = new Color(1f, 0.67f, 0.23f, 0.65f);
        private static readonly Color MissileMarkColor = new Color(1f, 0.27f, 0.2f, 0.8f);

        [Header("Identidad")]
        [SerializeField] private string bossName = "NAVE DE TUBERCULOSIS";
        [SerializeField, TextArea] private string introMessage = "NODO: ¡El foco! Una nave nodriza de M. tuberculosis, blindada con su capa de cera. Antibiótico, y no dejes de moverte.";
        [SerializeField, TextArea] private string defeatMessage = "NODO: Nave derribada. Despeja el último bloqueo.";

        [Header("Partes")]
        [SerializeField] private Transform visual;
        [Tooltip("Celdas que brillan antes de disparar (el aviso).")]
        [SerializeField] private SpriteRenderer[] cellRenderers;
        [Header("Dibujo (opcional): poses de la nave")]
        [SerializeField] private SpriteRenderer art;
        [SerializeField] private Sprite idleSprite, attackSprite, hurtSprite, deadSprite;
        private float hurtTimer;
        [SerializeField] private Color cellIdleColor = new Color(0.25f, 0.1f, 0.15f);
        [SerializeField] private Color cellWarnColor = new Color(1f, 0.85f, 0.3f);

        [Header("Vuelo")]
        [SerializeField] private float patrolSpeed = 2.5f;
        [SerializeField] private float bobAmplitude = 0.35f;
        [SerializeField] private float patrolTime = 1.8f;

        [Header("Disparos")]
        [SerializeField] private Projectile projectilePrefab;
        [SerializeField] private LayerMask groundMask = 1 << 6;
        [SerializeField] private float projectileDamage = 10f;
        [SerializeField] private Color projectileColor = new Color(0.95f, 0.8f, 0.35f);

        [Header("Ráfaga")]
        [SerializeField] private float telegraphTime = 0.7f;
        [SerializeField] private int sprayShots = 5;
        [SerializeField] private float spraySpreadDegrees = 50f;
        [SerializeField] private float spraySpeed = 7f;

        [Header("Bombardeo")]
        [SerializeField] private float bombingSpeed = 6f;
        [SerializeField] private float sporeInterval = 0.35f;
        [SerializeField] private float sporeSpeed = 5.5f;

        [Header("Enjambre (fase 2+)")]
        [SerializeField] private EnemyHealth minionPrefab;
        [SerializeField] private EnemyData minionData;
        [SerializeField] private int minionsPerSwarm = 2;
        [SerializeField] private int maxMinionsAlive = 4;

        [Header("Contacto")]
        [SerializeField] private float contactRadius = 1.4f;
        [SerializeField] private float contactDamage = 15f;

        [Header("Fases (por % de vida)")]
        [SerializeField] private float phase2At = 0.6f;
        [SerializeField] private float phase3At = 0.3f;

        /// <summary>Carpeta de sus sonidos (Audio/Resources/SFX): nave viva, mitad enjambre y mitad máquina.</summary>
        private const string Bank = "Jefe_Colmena";

        private EnemyHealth health;
        private BossSfx sfx;
        private int soundPhase = 1;
        private ComponentPool<Projectile> pool;
        private readonly List<EnemyHealth> minions = new List<EnemyHealth>();

        private State state = State.Intro;
        private Attack lastAttack = Attack.Swarm;
        private float timer;
        private float hoverY;
        private float bobPhase;
        private float bombingTargetX;
        private readonly List<SpriteRenderer> bombMarkers = new List<SpriteRenderer>();
        private int nextBomb;
        private float bombDirection, sprayAngle, stateAge;
        private bool swarmUsed, missileUsed, missileLocked, sprayLocked, followBombWithSpray, recoverAfterSpray;
        private Vector2 missileTarget, missileOrigin;
        private float missileTravelTime, recoveryStartY, blastTime;
        private Sprite[] shipPoses;
        private Sprite missileSprite, flameSprite, explosionSprite;
        private SpriteRenderer missileRack, missileMark, blast;
        private Transform missileInFlight;
        private int spraysLeft;
        private float contactCooldown;

        private int Phase => health.Health01 <= phase3At ? 3 : health.Health01 <= phase2At ? 2 : 1;
        private float Speed => Phase == 3 ? 1.4f : Phase == 2 ? 1.2f : 1f;
        private Vector2 Position => transform.position;

        private void Awake()
        {
            health = GetComponent<EnemyHealth>();
            sfx = BossSfx.For(this, Bank);
        }

        private void OnEnable() { health.Died += OnDied; health.Hit += OnHit; }
        private void OnDisable() { health.Died -= OnDied; health.Hit -= OnHit; }

        private void OnHit(DamageInfo info, HitResult result) => hurtTimer = 0.25f;

        private void LoadArt()
        {
            Sprite[] poses = Resources.LoadAll<Sprite>("NaveTuberculosis/Nave");
            if (poses.Length == ShipPoseCount)
            {
                Array.Sort(poses, (a, b) => string.CompareOrdinal(a.name, b.name));
                shipPoses = poses;
                if (art != null) art.transform.localScale = Vector3.one * (4.65f / poses[0].bounds.size.x);
            }

            foreach (Sprite sprite in Resources.LoadAll<Sprite>("NaveTuberculosis/Efectos"))
            {
                switch (sprite.name)
                {
                    case "Misil": missileSprite = sprite; break;
                    case "Llama": flameSprite = sprite; break;
                    case "Explosion": explosionSprite = sprite; break;
                }
            }

            Transform mount = visual != null ? visual : transform;
            missileRack = missileSprite != null
                ? CodeSprites.AddArt(mount, missileSprite, 0.44f, 5, new Vector2(0f, -1.15f), "Misil en el soporte")
                : CodeSprites.Add(mount, CodeSprites.Capsule, projectileColor, 5, new Vector2(0f, -1.15f), new Vector2(0.4f, 0.72f), "Misil en el soporte");
        }

        private void UpdateArt(float dt)
        {
            if (art == null) return;
            hurtTimer -= dt;
            int alternating = Mathf.FloorToInt(stateAge * 6f) % 2;
            int pose = state switch
            {
                State.SprayWarning => 2,
                State.Spray => 3,
                State.BombWarning => 4,
                State.Bombing => 5,
                State.Swarm => stateAge < 0.4f ? 6 : 7,
                State.MissileWarning => missileLocked ? 7 : 6,
                State.MissileFlight => 8,
                State.Recover => stateAge < 0.35f ? 8 : 9,
                State.Dead => 11,
                _ => hurtTimer > 0f ? 10 : alternating
            };
            Sprite next = shipPoses != null ? shipPoses[pose] : pose switch
            {
                0 or 1 or 9 => idleSprite,
                10 => hurtSprite,
                11 => deadSprite,
                _ => attackSprite
            };
            if (next != null && art.sprite != next) art.sprite = next;
        }

        private void EnterState(State next, float duration = 0f)
        {
            state = next;
            stateAge = 0f;
            timer = duration;
        }

        private void OnDestroy()
        {
            if (state != State.Dead) GameplayEvents.RaiseBossEnded();
            ClearAttackVisuals();
            pool?.Clear();
            foreach (EnemyHealth m in minions)
                if (m != null) Destroy(m.gameObject);
        }

        private void Start()
        {
            hoverY = transform.position.y;
            LoadArt();
            var previousScale = health.DamageScale;
            health.DamageScale = info => (previousScale?.Invoke(info) ?? 1f) * (state == State.Recover ? 1.5f : 1f);
            if (projectilePrefab != null) pool = new ComponentPool<Projectile>(projectilePrefab, 12, 40);
            SetCells(false);

            GameplayEvents.RaiseBossStarted(bossName, health);
            if (!string.IsNullOrEmpty(introMessage)) GameplayEvents.RaiseMessage(introMessage);

            // Entra volando desde arriba.
            transform.position = new Vector3(transform.position.x, hoverY + 4f, 0f);
            EnterState(State.Intro, 1.5f);
            sfx.Play("Entra");
        }

        private void Update()
        {
            if (state == State.Dead) return;
            float dt = Time.deltaTime;
            stateAge += dt;
            timer -= dt;
            bobPhase += dt * 2f;
            if (contactCooldown > 0f) contactCooldown -= dt;
            UpdateBlast(dt);

            PlayerController player = PlayerController.Current;
            bool playerAlive = player != null && player.Health != null && player.Health.IsAlive;
            if (Phase > soundPhase) { soundPhase = Phase; sfx.Play("Enfurece", 0.95f, Phase == 3 ? 1.12f : 1f); }

            switch (state)
            {
                case State.Intro:
                    MoveTowards(new Vector2(Position.x, hoverY), 4f, dt);
                    if (timer <= 0f) BeginPatrol();
                    break;

                case State.Patrol:
                    if (playerAlive) MoveTowards(new Vector2(player.Position.x, hoverY), patrolSpeed * Speed, dt);
                    sfx.Idle("Zumba", 2.8f, 4.8f, 0.55f);
                    if (timer <= 0f && playerAlive) ChooseAttack(player);
                    break;

                case State.SprayWarning:
                    Hover(dt);
                    if (!sprayLocked && timer <= 0.24f)
                    {
                        LockSprayAim(player);
                        sprayLocked = true;
                    }
                    if (timer <= 0f) EnterState(State.Spray);
                    break;

                case State.Spray:
                    Hover(dt);
                    if (timer <= 0f)
                    {
                        if (spraysLeft > 0)
                        {
                            FireSpray();
                            spraysLeft--;
                            timer = spraysLeft > 0 ? 0.45f : 0.24f;
                        }
                        else if (recoverAfterSpray) BeginRecovery();
                        else BeginPatrol();
                    }
                    break;

                case State.BombWarning:
                    Hover(dt);
                    if (timer <= 0f) EnterState(State.Bombing);
                    break;

                case State.Bombing:
                    UpdateBombing(player, dt);
                    break;

                case State.Swarm:
                    Hover(dt);
                    if (timer <= 0f) { SpawnMinions(); BeginPatrol(); }
                    break;

                case State.MissileWarning:
                    UpdateMissileWarning(player, dt);
                    break;

                case State.MissileFlight:
                    UpdateMissileFlight(player, dt);
                    break;

                case State.Recover:
                    UpdateRecovery(dt);
                    break;
            }

            TryContactDamage(player);
            Tilt();
            UpdateArt(dt);
        }

        // ---------------------------------------------------------------- movimiento

        private void MoveTowards(Vector2 target, float speed, float dt)
        {
            Vector2 pos = Vector2.MoveTowards(Position, target, speed * dt);
            pos.x = Mathf.Clamp(pos.x, WalkableArea.MinX + 1.5f, WalkableArea.MaxX - 1.5f);
            pos.y += Mathf.Sin(bobPhase) * bobAmplitude * dt * 2f;
            transform.position = new Vector3(pos.x, pos.y, 0f);
        }

        private void Hover(float dt)
        {
            Vector2 p = Position;
            p.y = Mathf.MoveTowards(p.y, hoverY + Mathf.Sin(bobPhase) * bobAmplitude, 2f * dt);
            transform.position = new Vector3(p.x, p.y, 0f);
        }

        /// <summary>Se inclina un poco hacia donde avanza (se siente como nave).</summary>
        private void Tilt()
        {
            if (visual == null) return;
            float target = state == State.Bombing || state == State.BombWarning ? -10f * bombDirection
                : state == State.Recover ? -13f
                : 0f;
            float z = Mathf.LerpAngle(visual.localEulerAngles.z, target, 5f * Time.deltaTime);
            visual.localRotation = Quaternion.Euler(0f, 0f, z);
        }

        // ---------------------------------------------------------------- ataques

        private void BeginPatrol()
        {
            SetCells(false);
            EnterState(State.Patrol, patrolTime / Speed);
        }

        private void ChooseAttack(PlayerController player)
        {
            if (Phase >= 2 && !swarmUsed && minionPrefab != null)
            {
                swarmUsed = true;
                lastAttack = Attack.Swarm;
                EnterState(State.Swarm, 0.8f);
                sfx.Charge("CargaEnjambre", timer, 0.9f);
            }
            else if (Phase == 3 && !missileUsed) BeginMissileWarning(player);
            else if (Phase == 3 || lastAttack == Attack.Spray) BeginBombWarning(Phase == 3);
            else BeginSpray(player, false);
        }

        private void BeginSpray(PlayerController player, bool recover)
        {
            lastAttack = Attack.Spray;
            recoverAfterSpray = recover;
            sprayLocked = false;
            LockSprayAim(player);
            spraysLeft = Phase == 3 ? 3 : Phase == 2 ? 2 : 1;
            SetCells(true);
            EnterState(State.SprayWarning, telegraphTime);
            sfx.Charge("CargaRafaga", timer, 0.9f);
        }

        private void LockSprayAim(PlayerController player)
        {
            if (player == null || player.Health == null || !player.Health.IsAlive)
            {
                sprayAngle = -90f;
                return;
            }
            Vector2 aim = player.Position + Vector2.up * 0.9f - (Position + Vector2.down * 0.8f);
            sprayAngle = Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg;
        }

        private void FireSpray()
        {
            if (pool == null) return;
            Vector2 origin = Position + Vector2.down * 0.8f;
            int shots = Mathf.Max(1, sprayShots + Phase - 1);
            sfx.Play("Rafaga", origin, 0.95f, Mathf.Lerp(1f, Speed, 0.4f));
            for (int i = 0; i < shots; i++)
            {
                float offset = shots == 1 ? 0f : Mathf.Lerp(-spraySpreadDegrees * 0.5f, spraySpreadDegrees * 0.5f, i / (float)(shots - 1));
                float angle = (sprayAngle + offset) * Mathf.Deg2Rad;
                Shoot(origin, new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)), spraySpeed * Mathf.Lerp(1f, Speed, 0.5f), 0.22f, "Espora_Choca");
            }
        }

        private void BeginBombWarning(bool followWithSpray)
        {
            lastAttack = Attack.Bombing;
            followBombWithSpray = followWithSpray;
            float midpoint = (WalkableArea.MinX + WalkableArea.MaxX) * 0.5f;
            bombingTargetX = Position.x < midpoint ? WalkableArea.MaxX - 1.5f : WalkableArea.MinX + 1.5f;
            bombDirection = Mathf.Sign(bombingTargetX - Position.x);

            float distance = Mathf.Abs(bombingTargetX - Position.x);
            float spacing = Mathf.Max(2.8f, bombingSpeed * sporeInterval);
            int drops = Mathf.Max(1, Mathf.FloorToInt(distance / spacing));
            for (int i = 0; i < drops; i++)
            {
                if (drops >= 4 && i == drops / 2) continue; // abertura amplia para cruzar el bombardeo
                float dropX = Mathf.Lerp(Position.x, bombingTargetX, (i + 0.5f) / drops);
                bombMarkers.Add(MarkFloor("Aviso de bombardeo", dropX, 1.15f, BombMarkColor));
            }

            nextBomb = 0;
            DialogueEvents.Raise(health, "bombardeo");
            SetCells(false);
            EnterState(State.BombWarning, BombWarningTime);
            sfx.Charge("AvisoBombardeo", timer, 0.9f);
        }

        private void UpdateBombing(PlayerController player, float dt)
        {
            MoveTowards(new Vector2(bombingTargetX, hoverY + 0.6f), bombingSpeed * Speed, dt);
            sfx.Hold("Motor", 0.6f, Speed);
            while (nextBomb < bombMarkers.Count)
            {
                SpriteRenderer marker = bombMarkers[nextBomb];
                float x = marker.transform.position.x;
                if ((Position.x - x) * bombDirection < 0f) break;
                Shoot(new Vector2(x, Position.y - 1f), Vector2.down, sporeSpeed, 0.3f, "Espora_Revienta");
                sfx.Play("Espora_Cae", new Vector2(x, Position.y - 1f), 0.7f);
                marker.gameObject.SetActive(false);
                nextBomb++;
            }

            if (Mathf.Abs(Position.x - bombingTargetX) >= 0.16f) return;
            ClearBombMarkers();
            if (followBombWithSpray) BeginSpray(player, true);
            else BeginRecovery();
        }

        private Vector2 SurfaceAt(float x)
        {
            Vector2 origin = new Vector2(x, hoverY - 0.65f);
            RaycastHit2D hit = Physics2D.Raycast(origin, Vector2.down, 14f, groundMask);
            return hit.collider != null ? hit.point : new Vector2(x, hoverY - 4.5f);
        }

        private SpriteRenderer MarkFloor(string label, float x, float width, Color color)
        {
            SpriteRenderer marker = CodeSprites.Add(transform, CodeSprites.Circle, color, 36, Vector2.zero, new Vector2(width, 0.2f), label);
            marker.transform.SetParent(null, true);
            marker.transform.position = SurfaceAt(x) + Vector2.up * 0.09f;
            return marker;
        }

        private void BeginMissileWarning(PlayerController player)
        {
            missileUsed = true;
            missileLocked = false;
            missileTarget = SurfaceAt(player.Position.x);
            missileMark = MarkFloor("Marca del misil", missileTarget.x, MissileRadius * 2f, MissileMarkColor);
            GameplayEvents.RaiseMessage("NODO: ¡Misil! Muévete cuando la marca se detenga.");
            EnterState(State.MissileWarning, MissileWarningTime);
            sfx.Charge("Misil_Apunta", MissileWarningTime - MissileLockTime, 0.9f);   // los pitidos se apuran hasta que la marca se detiene
        }

        private void UpdateMissileWarning(PlayerController player, float dt)
        {
            Hover(dt);
            if (timer > MissileLockTime)
            {
                if (player != null && player.Health.IsAlive)
                {
                    float x = Mathf.Clamp(player.Position.x, WalkableArea.MinX + 0.2f, WalkableArea.MaxX - 0.2f);
                    missileTarget = SurfaceAt(x);
                    missileMark.transform.position = missileTarget + Vector2.up * 0.09f;
                }
                float blink = 0.35f + 0.45f * Mathf.Abs(Mathf.Sin(stateAge * 14f));
                missileMark.color = new Color(MissileMarkColor.r, MissileMarkColor.g, MissileMarkColor.b, blink);
                missileRack.color = Color.Lerp(Color.white, MissileMarkColor, blink);
            }
            else if (!missileLocked)
            {
                missileLocked = true;
                missileMark.color = MissileMarkColor;
                missileRack.color = MissileMarkColor;
                sfx.Charge("Misil_Fijo", MissileLockTime, 0.95f);
            }

            if (timer <= 0f) LaunchMissile();
        }

        private void LaunchMissile()
        {
            missileOrigin = missileRack.transform.position;
            missileRack.gameObject.SetActive(false);
            missileInFlight = new GameObject("Misil de la nave").transform;
            missileInFlight.position = missileOrigin;
            Sprite projectile = missileSprite != null ? missileSprite : CodeSprites.Capsule;
            CodeSprites.AddArt(missileInFlight, projectile, 0.44f, 38, Vector2.zero);
            if (flameSprite != null)
                CodeSprites.AddArt(missileInFlight, flameSprite, 0.42f, 37, new Vector2(0f, 0.48f), "Llama");
            missileTravelTime = Mathf.Clamp(Vector2.Distance(missileOrigin, missileTarget) / 15f, 0.34f, 0.78f);
            sfx.Play("Misil_Sale", missileOrigin);
            EnterState(State.MissileFlight, missileTravelTime);
        }

        private void UpdateMissileFlight(PlayerController player, float dt)
        {
            MoveTowards(new Vector2(Position.x, hoverY + 0.35f), 3f, dt);
            Vector2 bearing = missileTarget - missileOrigin;
            missileInFlight.rotation = Quaternion.Euler(0f, 0f, Vector2.SignedAngle(Vector2.down, bearing));
            missileInFlight.position = Vector2.Lerp(missileOrigin, missileTarget, Mathf.Clamp01(stateAge / missileTravelTime));
            if (timer > 0f) return;

            Destroy(missileInFlight.gameObject);
            missileInFlight = null;
            Destroy(missileMark.gameObject);
            missileMark = null;

            Vector2 center = missileTarget + Vector2.up * 0.25f;
            if (player != null && player.TryGetComponent(out Hurtbox box) && box.IsAlive && box.OverlapsCircle(center, MissileRadius))
            {
                DamageInfo info = DamageInfo.Create(18f, DamageKind.Projectile, Team.Enemy, center);
                info.knockback = 7f;
                box.Damageable.ApplyDamage(info);
            }

            Sprite sprite = explosionSprite != null ? explosionSprite : CodeSprites.Circle;
            blast = CodeSprites.AddArt(transform, sprite, MissileRadius * 2f, 41, Vector2.zero, "Estallido del misil");
            blast.transform.SetParent(null, true);
            blast.transform.position = center;
            blastTime = 0.28f;
            ParticleFX.Play(ParticleFX.Kind.Burst, center, new Color(1f, 0.66f, 0.26f), 14);
            sfx.Play("Misil_Explota", center);
            BeginRecovery();
        }

        private void UpdateBlast(float dt)
        {
            if (blast == null) return;
            blastTime -= dt;
            if (blastTime <= 0f)
            {
                Destroy(blast.gameObject);
                blast = null;
            }
            else blast.color = new Color(1f, 1f, 1f, Mathf.Clamp01(blastTime / 0.18f));
        }

        private void BeginRecovery()
        {
            SetCells(false);
            recoveryStartY = Position.y;
            EnterState(State.Recover, RecoveryTime);
            sfx.Play("Falla", 0.8f);   // se le ahoga el motor: aprovecha
        }

        private void UpdateRecovery(float dt)
        {
            float down = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 0.33f, stateAge));
            float up = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.22f, RecoveryTime, stateAge));
            float low = Mathf.Max(SurfaceAt(Position.x).y + 1.5f, hoverY - 1.8f);
            float y = Mathf.Lerp(Mathf.Lerp(recoveryStartY, low, down), hoverY, up);
            MoveTowards(new Vector2(Position.x, y), 12f, dt);
            if (timer <= 0f) BeginPatrol();
        }

        private void ClearBombMarkers()
        {
            foreach (SpriteRenderer marker in bombMarkers)
                if (marker != null) Destroy(marker.gameObject);
            bombMarkers.Clear();
        }

        private void ClearAttackVisuals()
        {
            ClearBombMarkers();
            if (missileMark != null) Destroy(missileMark.gameObject);
            if (missileInFlight != null) Destroy(missileInFlight.gameObject);
            if (blast != null) Destroy(blast.gameObject);
        }

        private void Shoot(Vector2 origin, Vector2 direction, float speed, float radius, string impactSound)
        {
            if (pool == null) return;
            Projectile p = pool.Get();
            p.Launch(new ProjectileShot
            {
                origin = origin,
                direction = direction,
                speed = speed,
                range = 18f,
                damage = projectileDamage,
                knockback = 4f,
                radius = radius,
                sourceTeam = Team.Enemy,
                targetTeam = Team.Player,
                medication = null,
                color = projectileColor,
                groundMask = groundMask,
                soundBank = Bank,
                impactSound = impactSound
            }, finished => pool.Release(finished));
        }

        private void SpawnMinions()
        {
            SetCells(false);
            if (minionPrefab == null) return;
            sfx.Play("Enjambre");
            DialogueEvents.Raise(health, "invoca");
            minions.RemoveAll(m => m == null || !m.IsAlive);
            int toSpawn = Mathf.Min(minionsPerSwarm, maxMinionsAlive - minions.Count);
            for (int i = 0; i < toSpawn; i++)
            {
                Vector3 pos = new Vector3(Position.x + (i - (toSpawn - 1) * 0.5f) * 1.2f, Position.y - 1.2f, 0f);
                EnemyHealth m = Instantiate(minionPrefab, pos, Quaternion.identity);
                if (minionData != null)
                {
                    m.Configure(minionData, null);
                    EnemyBrain brain = m.GetComponent<EnemyBrain>();
                    if (brain != null) brain.Configure(minionData);
                }
                minions.Add(m);
            }
        }

        private void TryContactDamage(PlayerController player)
        {
            if (player == null || contactCooldown > 0f) return;
            Hurtbox box = player.GetComponent<Hurtbox>();
            if (box == null || !box.IsAlive || !box.OverlapsCircle(Position, contactRadius)) return;

            DamageInfo info = DamageInfo.Create(contactDamage, DamageKind.Contact, Team.Enemy, Position);
            info.knockback = 7f;
            if (box.Damageable.ApplyDamage(info).outcome == HitOutcome.Damaged) sfx.Play("Golpea", box.Center);
            contactCooldown = 1f;
        }

        private void SetCells(bool warning)
        {
            if (cellRenderers == null) return;
            foreach (SpriteRenderer r in cellRenderers)
                if (r != null) r.color = warning ? cellWarnColor : cellIdleColor;
        }

        private void OnDied(EnemyHealth _)
        {
            EnterState(State.Dead);
            SetCells(false);
            ClearAttackVisuals();
            if (missileRack != null) missileRack.gameObject.SetActive(false);
            UpdateArt(0f);
            foreach (EnemyHealth m in minions)
                if (m != null) Destroy(m.gameObject);
            minions.Clear();
            GameplayEvents.RaiseBossEnded();
            if (!string.IsNullOrEmpty(defeatMessage)) GameplayEvents.RaiseMessage(defeatMessage);
        }
    }
}
