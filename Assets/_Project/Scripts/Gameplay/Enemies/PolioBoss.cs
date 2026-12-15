using System.Collections.Generic;
using HealingKnight.Core.Damage;
using HealingKnight.Gameplay.Audio;
using HealingKnight.Gameplay.CameraSystem;
using HealingKnight.Gameplay.Combat;
using HealingKnight.Gameplay.Effects;
using HealingKnight.Gameplay.Flight;
using HealingKnight.Gameplay.Hazards;
using HealingKnight.Gameplay.Level;
using HealingKnight.Gameplay.Movement;
using HealingKnight.Gameplay.Player;
using UnityEngine;

namespace HealingKnight.Gameplay.Enemies
{
    /// <summary>
    /// POLIOVIRUS, EL USURPADOR NEURONAL (jefe de la Médula). Es el ÚNICO enemigo del nivel: te acompaña en TODA la
    /// carrera del surf, por las fibras de al lado, y le vas bajando vida mientras avanzas. La pelea final es en el
    /// tronco encefálico.
    ///
    /// Biología: el poliovirus sube a la médula por DENTRO de los nervios (transporte axonal retrógrado) y mata las
    /// NEURONAS MOTORAS del asta anterior: por eso causa parálisis. No hay medicamento que lo cure: se venció con la
    /// VACUNA (en el juego, la vacuna te hace inmune a la parálisis y tus disparos le pegan más).
    ///
    /// Carrera (por tramo, ver AxonSurf.Tramo):
    ///  - 1+: DISPAROS virales por la fibra donde vas (cámbiate o sáltalos). Se cambia de fibra seguido.
    ///  - 2+: MATA FIBRAS adelante (parpadean y se apagan: cámbiate) y lanza ONDAS PARALIZANTES en dos fibras (la
    ///        tercera queda libre): si te tocan, pierdes el salto, el disparo o el cambio de fibra unos segundos.
    ///  - 3+: PICADA: marca tu fibra y pasa de frente hacia atrás por ella.
    ///  - En cada tramo solo le puedes bajar hasta cierto punto (tramoFloors): luego se protege y te espera adelante.
    ///    Su vida se queda guardada aunque mueras.
    /// Pelea final (arena): 1) embestidas, tentáculos y disparos; 2) además golpe al piso (onda) y rayo paralizante
    /// (aparece una vacuna); 3) USURPADOR: se transforma y todo va más rápido.
    /// </summary>
    [RequireComponent(typeof(EnemyHealth))]
    public class PolioBoss : MonoBehaviour
    {
        [SerializeField] private string bossName = "Poliovirus, el usurpador neuronal";
        [SerializeField] private float arenaStartX, arenaEndX, floorY;
        [Tooltip("Hasta dónde le puedes bajar la vida en cada tramo de la carrera (1 a 5). La pelea final se lleva el resto.")]
        [SerializeField] private float[] tramoFloors = { 0.88f, 0.76f, 0.64f, 0.52f, 0.42f };
        [SerializeField] private float shotDamage = 10f, contactDamage = 14f, tentacleDamage = 12f, paralysisTime = 3f;
        [SerializeField, TextArea] private string raceMessage =
            "¡El POLIOVIRUS sube por las fibras hacia el cerebro! Dispárale mientras surfeas: le bajas vida en cada tramo.";
        [SerializeField, TextArea] private string arenaMessage =
            "TRONCO ENCEFÁLICO: aquí están los centros de la respiración. ¡Que no pase de aquí!";
        [SerializeField, TextArea] private string defeatMessage =
            "¡Venciste al poliovirus! En la vida real no hay medicamento que lo cure: lo venció la VACUNA y hoy casi desapareció del mundo.";

        private enum Mode { Hidden, Race, ArenaWait, Arena, Dead }
        private enum Act { Hover, ChargeAim, Charge, Tentacles, Slam, Recover }

        private EnemyHealth health;
        private Hurtbox hurtbox;
        private Mode mode = Mode.Hidden;
        private PlayerController player;
        private bool announced, subscribed, transformed;
        private int floorSaidTramo = -1, arenaPhase;

        // Carrera
        private AxonSurf lastSurf;
        private float grace, rel = 14f;
        private int bossLane = 1, swoopPhase, waveLow;
        private float laneY, shotTimer, shotWindup, laneTimer, fiberTimer, waveTimer, waveWindup, swoopTimer, swoopWarn, contactCooldown;

        // Arena
        private Act act = Act.Hover;
        private float actTimer, cooldown;
        private int chargesLeft;
        private Vector2 chargeDir, chargeFrom;

        // Dibujo
        private Transform art;
        private SpriteRenderer shell, facet, core, coreGlow, shieldRing, paralysisAura, immuneRing, warnBand;
        private readonly List<SpriteRenderer> nodes = new List<SpriteRenderer>();
        private readonly List<Transform> tentacles = new List<Transform>();
        private LightningBolt beam;
        private float beamTime;
        private readonly List<Wave> waves = new List<Wave>();

        private static readonly Color Purple = new Color(0.55f, 0.25f, 0.85f);
        private static readonly Color Gold = new Color(1f, 0.82f, 0.25f);
        private static readonly Color Magenta = new Color(0.95f, 0.2f, 0.65f);
        private static readonly Color Pink = new Color(1f, 0.55f, 0.75f);
        private static readonly Color ParalysisColor = new Color(0.75f, 0.4f, 1f);

        /// <summary>Dónde empieza la pelea final (para la Sala de jefes).</summary>
        public float ArenaStartX => arenaStartX;
        public float FloorY => floorY;

        public void Configure(float arenaFrom, float arenaTo, float floor)
        {
            arenaStartX = arenaFrom; arenaEndX = arenaTo; floorY = floor;
        }

        private float Floor(int tramo) =>
            tramoFloors == null || tramoFloors.Length == 0 ? 0f : tramoFloors[Mathf.Clamp(tramo - 1, 0, tramoFloors.Length - 1)];

        // ---------------------------------------------------------------- armado

        private void Awake()
        {
            health = GetComponent<EnemyHealth>();
            hurtbox = GetComponent<Hurtbox>();
            if (hurtbox != null) hurtbox.SetBox(Vector2.zero, new Vector2(2f, 2f));
            BuildArt();
            health.SetFlashRenderers(shell, facet, core);
            // Vacunado: tus anticuerpos lo marcan y tus disparos le pegan más.
            health.DamageScale = hit => MotorParalysis.Immune ? 1.5f : 1f;
            health.Died += OnDied;
            MotorParalysis.Applied += OnParalysis;
            AxonSurf.RunFinished += OnRunFinished;
            SetVisible(false);
        }

        private void OnDestroy()
        {
            MotorParalysis.Applied -= OnParalysis;
            AxonSurf.RunFinished -= OnRunFinished;
            if (player != null) player.Respawned -= OnPlayerRespawned;
            if (paralysisAura != null) Destroy(paralysisAura.gameObject);
            if (immuneRing != null) Destroy(immuneRing.gameObject);
            if (warnBand != null) Destroy(warnBand.gameObject);
            foreach (Wave w in waves) if (w != null) Destroy(w.gameObject);
        }

        private void BuildArt()
        {
            art = new GameObject("Dibujo").transform;
            art.SetParent(transform, false);
            // Tentáculos nerviosos rosados (atrás, hacia la derecha y abajo: mira a la izquierda, hacia ti).
            float[] angles = { -10f, -35f, -60f, -85f, -110f };
            foreach (float a in angles)
            {
                var pivot = new GameObject("Tentaculo").transform;
                pivot.SetParent(art, false);
                pivot.localPosition = new Vector3(0.35f, -0.25f, 0f);
                pivot.localRotation = Quaternion.Euler(0f, 0f, a);
                // (la cápsula mide 1 x 0.5: el 0.84 / 0.6 de alto da 0.42 / 0.3 de grueso)
                CodeSprites.Add(pivot, CodeSprites.Capsule, new Color(0.45f, 0.12f, 0.3f), 3, new Vector2(1.05f, 0f), new Vector2(1.9f, 0.84f), "Borde");
                CodeSprites.Add(pivot, CodeSprites.Capsule, Pink, 4, new Vector2(1.05f, 0f), new Vector2(1.75f, 0.6f), "Tentaculo");
                CodeSprites.Add(pivot, CodeSprites.Circle, Gold, 5, new Vector2(1.85f, 0f), new Vector2(0.22f, 0.22f), "Punta");
                tentacles.Add(pivot);
            }
            // Cápside icosaédrica morada (círculo con caras más claras).
            CodeSprites.Add(art, CodeSprites.Glow, new Color(0.7f, 0.35f, 1f, 0.35f), 5, Vector2.zero, Vector2.one * 3.6f, "Aura");
            CodeSprites.Add(art, CodeSprites.Circle, new Color(0.2f, 0.05f, 0.3f), 6, Vector2.zero, Vector2.one * 2.36f, "Contorno");
            shell = CodeSprites.Add(art, CodeSprites.Circle, Purple, 7, Vector2.zero, Vector2.one * 2.2f, "Capside");
            facet = CodeSprites.Add(art, CodeSprites.Circle, new Color(0.7f, 0.45f, 0.98f), 8, new Vector2(-0.3f, 0.38f), new Vector2(1f, 0.85f), "Cara");
            CodeSprites.Add(art, CodeSprites.Ring, new Color(0.35f, 0.12f, 0.5f, 0.8f), 9, Vector2.zero, Vector2.one * 1.55f, "Arista");
            // Seis nodos dorados.
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f * Mathf.Deg2Rad;
                Vector2 p = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 1.02f;
                CodeSprites.Add(art, CodeSprites.Circle, new Color(0.35f, 0.2f, 0.05f), 10, p, Vector2.one * 0.46f, "NodoBorde");
                nodes.Add(CodeSprites.Add(art, CodeSprites.Circle, Gold, 11, p, Vector2.one * 0.36f, "Nodo"));
            }
            // Núcleo magenta (el ARN del virus).
            coreGlow = CodeSprites.Add(art, CodeSprites.Glow, new Color(1f, 0.25f, 0.8f, 0.6f), 12, new Vector2(0.2f, -0.25f), Vector2.one * 1.3f, "NucleoBrillo");
            core = CodeSprites.Add(art, CodeSprites.Circle, Magenta, 13, new Vector2(0.2f, -0.25f), Vector2.one * 0.62f, "Nucleo");
            CodeSprites.Add(art, CodeSprites.Circle, new Color(1f, 0.85f, 0.95f, 0.8f), 14, new Vector2(0.1f, -0.15f), Vector2.one * 0.18f, "Brillito");
            // Cara: ojos enojados mirando a la izquierda (hacia ti).
            for (int e = 0; e < 2; e++)
            {
                Vector2 p = new Vector2(-0.62f + e * 0.48f, 0.3f);
                CodeSprites.Add(art, CodeSprites.Circle, new Color(0.15f, 0.03f, 0.2f), 14, p, Vector2.one * 0.46f, "OjoBorde");
                CodeSprites.Add(art, CodeSprites.Circle, Color.white, 15, p, Vector2.one * 0.38f, "Ojo");
                CodeSprites.Add(art, CodeSprites.Circle, Color.black, 16, p + new Vector2(-0.07f, -0.02f), Vector2.one * 0.17f, "Pupila");
                SpriteRenderer brow = CodeSprites.Add(art, CodeSprites.Square, new Color(0.15f, 0.03f, 0.2f), 17, p + new Vector2(0f, 0.25f), new Vector2(0.46f, 0.09f), "Ceja");
                brow.transform.localRotation = Quaternion.Euler(0f, 0f, e == 0 ? -18f : 18f);
            }
            shieldRing = CodeSprites.Add(art, CodeSprites.Ring, new Color(0.8f, 0.95f, 1f, 0.8f), 18, Vector2.zero, Vector2.one * 3.1f, "Protegido");
            shieldRing.enabled = false;

            // Lo que va sobre el jugador (no es hijo del jefe): parálisis (morado) y vacuna (aro azul).
            paralysisAura = CodeSprites.Add(null, CodeSprites.Glow, new Color(0.75f, 0.4f, 1f, 0.55f), 62, Vector2.zero, Vector2.one * 2.6f, "Paralisis");
            immuneRing = CodeSprites.Add(null, CodeSprites.Ring, new Color(0.55f, 0.85f, 1f, 0.85f), 62, Vector2.zero, Vector2.one * 2.4f, "Vacunado");
            paralysisAura.enabled = immuneRing.enabled = false;
            // Franja de aviso (para la picada y la onda).
            warnBand = CodeSprites.Add(null, CodeSprites.Square, new Color(1f, 0.3f, 0.5f, 0f), 2, Vector2.zero, Vector2.one, "Aviso");
            beam = LightningBolt.Create(null, ParalysisColor, 20, 8, 1, 0.3f, 0.5f, 0.08f);
            beam.Show(false);
        }

        private void SetVisible(bool on)
        {
            if (art != null) art.gameObject.SetActive(on);
            if (hurtbox != null) hurtbox.enabled = on;
        }

        // ---------------------------------------------------------------- ciclo

        private void Update()
        {
            float dt = Time.deltaTime;
            if (player == null || player != PlayerController.Current)
            {
                if (player != null && subscribed) player.Respawned -= OnPlayerRespawned;
                player = PlayerController.Current;
                subscribed = false;
                if (player != null) { player.Respawned += OnPlayerRespawned; subscribed = true; }
            }
            UpdatePlayerAuras();
            if (beamTime > 0f) { beamTime -= dt; if (beamTime <= 0f) beam.Show(false); }
            for (int i = waves.Count - 1; i >= 0; i--) if (waves[i] == null) waves.RemoveAt(i);
            if (mode == Mode.Dead || player == null) return;
            bool alive = player.Health.IsAlive;
            if (contactCooldown > 0f) contactCooldown -= dt;

            AnimateArt(dt);

            if (mode == Mode.Arena) { UpdateArena(dt, alive); return; }

            // ¿Ya llegaste al tronco encefálico?
            if (alive && AxonSurf.Active == null && player.Position.x >= arenaStartX + 0.5f && player.Position.x < arenaEndX)
            {
                BeginArena();
                return;
            }
            if (mode == Mode.ArenaWait) { HoverInArena(dt); return; }
            UpdateRace(dt, alive);
        }

        // ---------------------------------------------------------------- carrera

        private void UpdateRace(float dt, bool alive)
        {
            AxonSurf surf = AxonSurf.Active;
            bool riding = surf != null && surf.IsRiding;
            if (riding) { lastSurf = surf; grace = 3f; }
            else if (grace > 0f) grace -= dt;

            if (lastSurf == null || grace <= 0f || !alive)
            {
                if (mode == Mode.Race) { mode = Mode.Hidden; SetVisible(false); ClearWarn(); }
                return;
            }

            if (mode == Mode.Hidden)
            {
                // Aparece desde adelante.
                mode = Mode.Race;
                SetVisible(true);
                rel = 16f;
                swoopPhase = 0;
                bossLane = Mathf.Clamp(lastSurf.Lanes / 2, 0, lastSurf.Lanes - 1);
                laneY = lastSurf.LaneY(bossLane, player.Position.x + rel) + 1.25f;
                ResetRaceTimers(lastSurf.Tramo);
                if (!announced)
                {
                    announced = true;
                    GameplayEvents.RaiseBossStarted(bossName, health);
                    GameplayEvents.RaiseMessage(raceMessage);
                    Sfx.Effect("Lombriz_Ruge", 0.7f);
                }
            }

            int tramo = Mathf.Max(1, lastSurf.Tramo);
            float floor = Floor(tramo);
            health.HealthFloor01 = floor;
            health.Invulnerable = !riding;
            bool atFloor = health.Health01 <= floor + 0.002f;
            shieldRing.enabled = atFloor;
            if (atFloor && floorSaidTramo != tramo)
            {
                floorSaidTramo = tramo;
                GameplayEvents.RaiseMessage("¡El poliovirus se protege! En este tramo ya no le bajas más: síguelo hasta la siguiente neurona.");
            }

            float bx = riding ? surf.BoardX : player.Position.x;
            float t = Time.time;

            // Distancia: casi siempre adelante (8 a 10.5); en la picada pasa de frente hacia atrás.
            if (swoopPhase == 2)
            {
                rel = Mathf.MoveTowards(rel, -8f, 22f * dt);
                if (rel <= -7.9f) swoopPhase = 3;
                SwoopContact(bx);
            }
            else if (swoopPhase == 3)
            {
                rel = Mathf.MoveTowards(rel, 9f, 9f * dt);
                if (rel >= 8.9f) swoopPhase = 0;
                SwoopContact(bx);
            }
            else rel = Mathf.MoveTowards(rel, 9.2f + Mathf.Sin(t * 0.7f) * 1.3f, 4f * dt);

            float x = bx + rel;
            float targetY = lastSurf.LaneY(bossLane, x) + 1.25f + Mathf.Sin(t * 3f) * 0.12f;
            laneY = Mathf.MoveTowards(laneY, targetY, 9f * dt);
            transform.position = new Vector3(x, laneY, 0f);
            Face(-1f);

            if (!riding) return;
            float speed = surf.BoardSpeed;
            float k = (tramo - 1) / 4f;

            // Se cambia de fibra seguido.
            laneTimer -= dt;
            if (laneTimer <= 0f && swoopPhase == 0)
            {
                laneTimer = Random.Range(2.2f, 3.4f);
                int next = Random.Range(0, surf.Lanes);
                if (next == bossLane) next = (next + 1) % surf.Lanes;
                bossLane = next;
            }

            // Disparos por la fibra donde vas (a partir del tramo 3, también por otra).
            if (shotWindup > 0f)
            {
                shotWindup -= dt;
                core.transform.localScale = Vector3.one * (0.62f + (0.45f - shotWindup) * 0.8f);
                if (shotWindup <= 0f) { FireRaceShots(surf, bx, speed, tramo); core.transform.localScale = Vector3.one * 0.62f; }
            }
            else if ((shotTimer -= dt) <= 0f && swoopPhase == 0)
            {
                shotTimer = Mathf.Lerp(2.3f, 1.4f, k) + Random.Range(-0.2f, 0.3f);
                shotWindup = 0.45f;
            }

            if (tramo >= 2)
            {
                // Mata una fibra adelante.
                if ((fiberTimer -= dt) <= 0f)
                {
                    fiberTimer = Mathf.Lerp(4.8f, 3.4f, k) + Random.Range(-0.4f, 0.4f);
                    int lane = Random.value < 0.65f ? surf.PlayerLane : Random.Range(0, surf.Lanes);
                    float at = bx + Random.Range(16f, 21f);
                    float len = Random.Range(6f, 8.5f);
                    surf.KillFiberAhead(at, lane, len, 1.2f);
                    beam.SetEnds(transform.position, new Vector2(at + len * 0.5f, surf.LaneY(lane, at) - 0.5f));
                    beam.Show(true);
                    beamTime = 0.35f;
                    Sfx.EffectAt("Rayo_Cae", transform.position, 0.35f);
                }
                // Onda paralizante en dos fibras (la otra queda libre), con aviso.
                if (waveWindup > 0f)
                {
                    waveWindup -= dt;
                    ShowWarnBand(surf, waveLow, Mathf.Min(surf.Lanes - 1, waveLow + 1), x, 1.6f, waveWindup);
                    if (waveWindup <= 0f) { ClearWarn(); LaunchWave(surf, x, speed, tramo); }
                }
                else if ((waveTimer -= dt) <= 0f && swoopPhase == 0)
                {
                    waveTimer = Mathf.Lerp(6.5f, 4.5f, k) + Random.Range(-0.5f, 0.5f);
                    waveWindup = 0.8f;
                    waveLow = surf.Lanes > 2 ? Random.Range(0, surf.Lanes - 1) : 0;
                }
            }

            if (tramo >= 3)
            {
                // Picada: marca tu fibra y pasa de frente.
                if (swoopWarn > 0f)
                {
                    swoopWarn -= dt;
                    ShowWarnBand(surf, bossLane, bossLane, (bx + x) * 0.5f, Mathf.Abs(x - bx) + 4f, swoopWarn);
                    if (swoopWarn <= 0f) { ClearWarn(); swoopPhase = 2; Sfx.Effect("Jugador_Dash", 0.7f); }
                }
                else if (swoopPhase == 0 && waveWindup <= 0f && (swoopTimer -= dt) <= 0f)
                {
                    swoopTimer = Mathf.Lerp(10f, 7f, k) + Random.Range(-1f, 1f);
                    swoopWarn = 0.9f;
                    bossLane = surf.PlayerLane;
                }
            }
        }

        private void ResetRaceTimers(int tramo)
        {
            shotTimer = 1.5f; shotWindup = 0f;
            laneTimer = 2f;
            fiberTimer = 3f;
            waveTimer = 4.5f; waveWindup = 0f;
            swoopTimer = 6f; swoopWarn = 0f;
        }

        private void FireRaceShots(AxonSurf surf, float bx, float speed, int tramo)
        {
            var lanes = new List<int> { surf.PlayerLane };
            if (tramo >= 3 && surf.Lanes > 1)
            {
                int other = Random.Range(0, surf.Lanes);
                if (other == surf.PlayerLane) other = (other + 1) % surf.Lanes;
                lanes.Add(other);
            }
            float closing = 10f + tramo;   // qué tan rápido se acercan a ti
            foreach (int lane in lanes)
            {
                Vector2 from = (Vector2)transform.position + Vector2.left * 0.9f;
                float time = Mathf.Max(0.4f, (from.x - bx) / closing);
                float targetY = surf.LaneY(lane, bx) + 0.95f;
                var velocity = new Vector2(speed - closing, (targetY - from.y) / time);
                Shot.Spawn(from, velocity, shotDamage, false, 0.3f);
            }
            Sfx.EffectAt("Virus_Poliovirus_Disparo", transform.position, 0.5f);
        }

        private void LaunchWave(AxonSurf surf, float x, float speed, int tramo)
        {
            int high = Mathf.Min(surf.Lanes - 1, waveLow + 1);
            Wave w = Wave.Spawn(this, surf, x - 1f, waveLow, high, speed - (8f + tramo));
            waves.Add(w);
            Sfx.EffectAt("Neurona_Infecta", transform.position, 0.6f);
        }

        private void SwoopContact(float bx)
        {
            AxonSurf surf = AxonSurf.Active;
            if (surf == null || contactCooldown > 0f) return;
            if (surf.PlayerLane != bossLane || Mathf.Abs(transform.position.x - player.Position.x) > 1.2f) return;
            HitPlayer(contactDamage, transform.position, 7f);
        }

        private void OnRunFinished(AxonSurf surf)
        {
            if (mode != Mode.Race && mode != Mode.Hidden) return;
            // Al final de cada tramo grande, el virus escapa adelante.
            if (surf.Tramo >= 1 && surf.Tramo < 4)
                GameplayEvents.RaiseMessage("El poliovirus escapó a la siguiente neurona... ¡síguelo!");
        }

        // ---------------------------------------------------------------- avisos y ondas

        private void ShowWarnBand(AxonSurf surf, int low, int high, float centerX, float width, float left)
        {
            float y0 = surf.LaneY(low, centerX) - 0.6f, y1 = surf.LaneY(high, centerX) + 2.2f;
            warnBand.transform.position = new Vector3(centerX, (y0 + y1) * 0.5f, 0f);
            warnBand.transform.localScale = new Vector3(width, y1 - y0, 1f);
            warnBand.color = new Color(1f, 0.3f, 0.6f, Mathf.Abs(Mathf.Sin(Time.time * 20f)) * 0.35f);
        }

        private void ClearWarn()
        {
            if (warnBand != null) warnBand.color = new Color(1f, 0.3f, 0.5f, 0f);
        }

        private void OnParalysis(MotorParalysis.Ability ability, float seconds)
        {
            SpeedBanner.Show($"¡PARÁLISIS: SIN {MotorParalysis.Name(ability)}!", ParalysisColor, 1.1f);
        }

        /// <summary>Te paraliza una acción al azar (salto, disparo o cambio de fibra / dash).</summary>
        private void Paralyze()
        {
            MotorParalysis.Ability ability;
            float r = Random.value;
            bool surfing = AxonSurf.Active != null;
            if (r < 0.34f) ability = MotorParalysis.Ability.Jump;
            else if (r < 0.67f) ability = MotorParalysis.Ability.Shoot;
            else ability = surfing ? MotorParalysis.Ability.Lanes : MotorParalysis.Ability.Dash;
            MotorParalysis.Apply(ability, paralysisTime);
        }

        private void UpdatePlayerAuras()
        {
            bool alive = player != null && player.Health.IsAlive;
            bool paralyzed = alive && MotorParalysis.Any;
            bool immune = alive && MotorParalysis.Immune;
            paralysisAura.enabled = paralyzed;
            immuneRing.enabled = immune;
            if (!alive) return;
            Vector2 c = player.Motor.Center;
            if (paralyzed)
            {
                paralysisAura.transform.position = c;
                paralysisAura.transform.localScale = Vector3.one * (2.4f + Mathf.Sin(Time.time * 14f) * 0.2f);
                if (Random.value < 0.15f) ParticleFX.Play(ParticleFX.Kind.Sparkle, c + Random.insideUnitCircle * 0.6f, ParalysisColor, 1);
            }
            if (immune)
            {
                immuneRing.transform.position = c;
                immuneRing.transform.localScale = Vector3.one * (2.3f + Mathf.Sin(Time.time * 6f) * 0.12f);
                // Parpadea cuando ya se va a acabar.
                immuneRing.color = new Color(0.55f, 0.85f, 1f, MotorParalysis.ImmuneLeft < 2f && Mathf.Repeat(Time.time * 6f, 1f) < 0.5f ? 0.2f : 0.85f);
            }
        }

        private void HitPlayer(float damage, Vector2 from, float knockback, bool paralyze = false)
        {
            if (player == null || !player.Health.IsAlive) return;
            Hurtbox box = player.GetComponent<Hurtbox>();
            if (box == null || !box.IsAlive) return;
            contactCooldown = 0.8f;
            DamageInfo info = DamageInfo.Create(damage, DamageKind.Contact, Team.Enemy, from);
            info.knockback = knockback;
            box.Damageable.ApplyDamage(info);
            if (paralyze) Paralyze();
        }

        // ---------------------------------------------------------------- arena final

        private void BeginArena()
        {
            mode = Mode.Arena;
            SetVisible(true);
            ClearWarn();
            shieldRing.enabled = false;
            health.HealthFloor01 = 0f;
            health.Invulnerable = false;
            WalkableArea.Lock(arenaStartX, arenaEndX);
            if (!announced) { announced = true; GameplayEvents.RaiseBossStarted(bossName, health); }
            if (arenaPhase == 0)
            {
                GameplayEvents.RaiseMessage(arenaMessage);
                transform.position = new Vector3(arenaEndX + 3f, floorY + 3.4f, 0f);
            }
            arenaPhase = Mathf.Max(arenaPhase, 1);
            act = Act.Hover;
            cooldown = 1.4f;
            Sfx.Effect("Lombriz_Ruge", 0.8f);
            Shake(0.35f, 0.4f);
        }

        private void UpdateArena(float dt, bool alive)
        {
            float h = health.Health01;
            int phase = h > 0.28f ? 1 : h > 0.14f ? 2 : 3;
            if (phase > arenaPhase)
            {
                arenaPhase = phase;
                if (phase == 2)
                {
                    GameplayEvents.RaiseMessage("¡Ahora lanza descargas al piso y rayos que paralizan! Toma la VACUNA.");
                    VaccineDrop.Spawn(new Vector2((arenaStartX + arenaEndX) * 0.5f, floorY + 1.2f));
                }
                if (phase == 3) Transform3();
            }
            if (!alive) return;
            float pace = arenaPhase == 3 ? 0.6f : arenaPhase == 2 ? 0.8f : 1f;
            Vector2 p = transform.position;
            Face(player.Position.x < p.x ? -1f : 1f);

            switch (act)
            {
                case Act.Hover:
                {
                    HoverInArena(dt);
                    if ((cooldown -= dt) > 0f) break;
                    float r = Random.value;
                    if (arenaPhase >= 2 && r < 0.25f) { act = Act.Slam; actTimer = 0.55f; break; }
                    if (r < 0.55f)
                    {
                        act = Act.ChargeAim;
                        actTimer = 0.75f * pace;
                        chargesLeft = arenaPhase == 3 ? 2 : 1;
                        break;
                    }
                    if (r < 0.8f) { StartTentacles(); break; }
                    ArenaShots();
                    cooldown = 1.1f * pace;
                    break;
                }
                case Act.ChargeAim:
                {
                    // Apunta (tiembla y marca la línea), luego se lanza.
                    Vector2 target = player.Motor.Center;
                    chargeDir = (target - p).normalized;
                    if (chargeDir.sqrMagnitude < 0.01f) chargeDir = Vector2.left;
                    art.localPosition = Random.insideUnitCircle * 0.08f;
                    beam.SetEnds(p, p + chargeDir * 18f);
                    beam.Show(Mathf.Repeat(Time.time * 12f, 1f) < 0.5f);
                    beamTime = 0.05f;
                    if ((actTimer -= dt) <= 0f)
                    {
                        art.localPosition = Vector3.zero;
                        act = Act.Charge;
                        chargeFrom = p;
                        Sfx.Effect("Jugador_Dash", 0.8f);
                    }
                    break;
                }
                case Act.Charge:
                {
                    p += chargeDir * 18f * dt;
                    p.y = Mathf.Max(p.y, floorY + 1f);
                    transform.position = p;
                    if (contactCooldown <= 0f && Vector2.Distance(p, player.Motor.Center) < 1.3f) HitPlayer(contactDamage, p, 9f);
                    if (Vector2.Distance(p, chargeFrom) > 16f || p.x < arenaStartX - 1f || p.x > arenaEndX + 1f || p.y <= floorY + 1.01f)
                    {
                        transform.position = new Vector3(Mathf.Clamp(p.x, arenaStartX + 1.5f, arenaEndX - 1.5f), p.y, 0f);
                        if (--chargesLeft > 0) { act = Act.ChargeAim; actTimer = 0.45f; }
                        else { act = Act.Recover; actTimer = 0.6f * pace; }
                    }
                    break;
                }
                case Act.Tentacles:
                    HoverInArena(dt);
                    if ((actTimer -= dt) <= 0f) { act = Act.Hover; cooldown = 0.9f * pace; }
                    break;
                case Act.Slam:
                {
                    // Se deja caer al piso y manda una descarga por el suelo hacia los dos lados (sáltala).
                    p.y = Mathf.MoveTowards(p.y, floorY + 1.1f, 16f * dt);
                    transform.position = p;
                    if (p.y <= floorY + 1.11f)
                    {
                        Vector2 floorPoint = new Vector2(p.x, floorY);
                        GroundPulseWave.Spawn(floorPoint, -1f, 9f, tentacleDamage, ParalysisColor);
                        GroundPulseWave.Spawn(floorPoint, 1f, 9f, tentacleDamage, ParalysisColor);
                        ParticleFX.Electric(floorPoint + Vector2.up * 0.3f, 24);
                        Shake(0.4f, 0.35f);
                        Sfx.EffectAt("Rayo_Cae", floorPoint, 0.8f);
                        // Y un rayo paralizante hacia ti.
                        Vector2 dir = (player.Motor.Center - (Vector2)transform.position).normalized;
                        Shot.Spawn((Vector2)transform.position + dir, dir * 9f, shotDamage, true, 0.4f);
                        act = Act.Recover;
                        actTimer = 0.7f * pace;
                    }
                    break;
                }
                case Act.Recover:
                {
                    // Vuelve a flotar arriba.
                    p.y = Mathf.MoveTowards(p.y, floorY + 3.4f, 6f * dt);
                    transform.position = p;
                    if ((actTimer -= dt) <= 0f) { act = Act.Hover; cooldown = 0.8f * pace; }
                    break;
                }
            }

            if (act != Act.Charge && contactCooldown <= 0f && Vector2.Distance(transform.position, player.Motor.Center) < 1.15f)
                HitPlayer(contactDamage * 0.7f, transform.position, 7f);
        }

        private void HoverInArena(float dt)
        {
            if (player == null) return;
            float center = (arenaStartX + arenaEndX) * 0.5f;
            float targetX = player.Position.x < center ? arenaEndX - 4f : arenaStartX + 4f;
            Vector2 p = transform.position;
            p.x = Mathf.MoveTowards(p.x, targetX, (arenaPhase == 3 ? 6f : 4f) * dt);
            p.y = Mathf.MoveTowards(p.y, floorY + 3.4f + Mathf.Sin(Time.time * 2.2f) * 0.35f, 5f * dt);
            transform.position = p;
            if (mode == Mode.ArenaWait) Face(player.Position.x < p.x ? -1f : 1f);
        }

        private void StartTentacles()
        {
            act = Act.Tentacles;
            int count = arenaPhase == 3 ? 5 : 3;
            float baseX = player.Position.x;
            for (int i = 0; i < count; i++)
            {
                float offset = (i - (count - 1) * 0.5f) * 2.6f;
                float x = Mathf.Clamp(baseX + offset, arenaStartX + 0.6f, arenaEndX - 0.6f);
                Tentacle.Spawn(this, new Vector2(x, floorY), arenaPhase == 3 ? 0.6f : 0.8f, tentacleDamage);
            }
            actTimer = 1.4f;
            Sfx.Effect("Lombriz_Retumbo", 0.6f);
        }

        private void ArenaShots()
        {
            int count = arenaPhase == 3 ? 5 : 3;
            Vector2 from = transform.position;
            Vector2 aim = (player.Motor.Center - from).normalized;
            float baseAngle = Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg;
            for (int i = 0; i < count; i++)
            {
                float a = (baseAngle + (i - (count - 1) * 0.5f) * 13f) * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                Shot.Spawn(from + dir, dir * 8f, shotDamage, false, 0.3f);
            }
            Sfx.EffectAt("Virus_Poliovirus_Disparo", from, 0.6f);
        }

        /// <summary>Fase 3: USURPADOR. Se hincha, el núcleo se pone rojo y todo va más rápido.</summary>
        private void Transform3()
        {
            if (transformed) return;
            transformed = true;
            GameplayEvents.RaiseMessage("¡EL USURPADOR se transforma! Tomó el control de las neuronas: más rápido y más tentáculos.");
            shell.color = new Color(0.42f, 0.08f, 0.48f);
            facet.color = new Color(0.6f, 0.2f, 0.7f);
            core.color = new Color(1f, 0.15f, 0.2f);
            coreGlow.color = new Color(1f, 0.2f, 0.25f, 0.7f);
            foreach (SpriteRenderer n in nodes) n.color = new Color(1f, 0.35f, 0.3f);
            ParticleFX.Explosion(transform.position, ParalysisColor);
            Shake(0.5f, 0.6f);
            Sfx.Effect("Lombriz_Ruge", 1f);
        }

        private void OnPlayerRespawned(Vector2 at)
        {
            MotorParalysis.Clear();
            ClearWarn();
            foreach (Wave w in waves) if (w != null) Destroy(w.gameObject);
            waves.Clear();
            if (mode == Mode.Arena)
            {
                // Moriste en la pelea final: se suelta la arena y te espera (su vida se queda como estaba).
                mode = Mode.ArenaWait;
                WalkableArea.Unlock();
                act = Act.Hover;
            }
        }

        private void OnDied(EnemyHealth _)
        {
            mode = Mode.Dead;
            health.DeathAnimTime = 1.2f;
            WalkableArea.Unlock();
            MotorParalysis.Clear();
            ClearWarn();
            beam.Show(false);
            GameplayEvents.RaiseBossEnded();
            GameplayEvents.RaiseMessage(defeatMessage);
            ParticleFX.Explosion(transform.position, Magenta);
            Shake(0.6f, 0.8f);
        }

        // ---------------------------------------------------------------- dibujo

        private void Face(float dir)
        {
            if (art == null) return;
            float s = transformed ? 1.3f : 1f;
            art.localScale = new Vector3(dir < 0f ? s : -s, s, 1f);
        }

        private void AnimateArt(float dt)
        {
            float t = Time.time * (transformed ? 1.8f : 1f);
            for (int i = 0; i < tentacles.Count; i++)
            {
                float baseAngle = -10f - i * 25f;
                tentacles[i].localRotation = Quaternion.Euler(0f, 0f, baseAngle + Mathf.Sin(t * 4f + i) * 12f);
            }
            coreGlow.transform.localScale = Vector3.one * (1.3f + Mathf.Sin(t * 6f) * 0.15f);
            for (int i = 0; i < nodes.Count; i++)
                nodes[i].transform.localScale = Vector3.one * (0.36f + Mathf.Max(0f, Mathf.Sin(t * 5f + i * 1.05f)) * 0.1f);
        }

        private static void Shake(float strength, float duration)
        {
            Camera cam = Camera.main;
            if (cam != null && cam.TryGetComponent(out GameCamera gameCamera)) gameCamera.Shake(strength, duration);
        }

        // ================================================================ piezas sueltas

        /// <summary>Bola viral: va recta; la de rayo (paralyze) además te paraliza una acción.</summary>
        private class Shot : MonoBehaviour
        {
            private Vector2 velocity;
            private float damage, radius, life = 5f;
            private bool paralyze;

            public static void Spawn(Vector2 from, Vector2 velocity, float damage, bool paralyze, float radius)
            {
                var go = new GameObject(paralyze ? "Rayo paralizante" : "Bola viral");
                go.transform.position = from;
                Shot s = go.AddComponent<Shot>();
                s.velocity = velocity; s.damage = damage; s.paralyze = paralyze; s.radius = radius;
                Color main = paralyze ? ParalysisColor : Magenta;
                CodeSprites.Add(go.transform, CodeSprites.Glow, new Color(main.r, main.g, main.b, 0.6f), 40, Vector2.zero, Vector2.one * (radius * 5f), "Brillo");
                CodeSprites.Add(go.transform, CodeSprites.Circle, new Color(0.2f, 0.05f, 0.3f), 41, Vector2.zero, Vector2.one * (radius * 2.4f), "Borde");
                CodeSprites.Add(go.transform, CodeSprites.Circle, main, 42, Vector2.zero, Vector2.one * (radius * 2f), "Bola");
                CodeSprites.Add(go.transform, CodeSprites.Ring, Gold, 43, Vector2.zero, Vector2.one * (radius * 2.6f), "Aro");
            }

            private void Update()
            {
                float dt = Time.deltaTime;
                life -= dt;
                Vector2 p = (Vector2)transform.position + velocity * dt;
                transform.position = p;
                transform.Rotate(0f, 0f, 360f * dt);
                PlayerController player = PlayerController.Current;
                Hurtbox box = player != null ? player.GetComponent<Hurtbox>() : null;
                if (box != null && box.IsAlive && box.OverlapsCircle(p, radius))
                {
                    DamageInfo info = DamageInfo.Create(damage, DamageKind.Contact, Team.Enemy, p);
                    info.knockback = 4f;
                    HitResult result = box.Damageable.ApplyDamage(info);
                    if (paralyze && result.outcome != HitOutcome.Ignored) ParalyzeRandom();
                    ParticleFX.Hit(p, paralyze ? ParalysisColor : Magenta);
                    Destroy(gameObject);
                    return;
                }
                Camera cam = Camera.main;
                bool far = cam != null && Mathf.Abs(p.x - cam.transform.position.x) > 22f;
                if (life <= 0f || far) Destroy(gameObject);
            }

            private static void ParalyzeRandom()
            {
                float r = Random.value;
                var ability = r < 0.34f ? MotorParalysis.Ability.Jump : r < 0.67f ? MotorParalysis.Ability.Shoot : MotorParalysis.Ability.Dash;
                MotorParalysis.Apply(ability, 3f);
            }
        }

        /// <summary>Onda paralizante: columna morada en dos fibras que viene hacia ti (la otra fibra queda libre).</summary>
        private class Wave : MonoBehaviour
        {
            private PolioBoss owner;
            private AxonSurf surf;
            private int low, high;
            private float vx;
            private bool hit;
            private LightningBolt bolt;
            private SpriteRenderer column;

            public static Wave Spawn(PolioBoss owner, AxonSurf surf, float x, int low, int high, float vx)
            {
                var go = new GameObject("Onda paralizante");
                go.transform.position = new Vector3(x, 0f, 0f);
                Wave w = go.AddComponent<Wave>();
                w.owner = owner; w.surf = surf; w.low = low; w.high = high; w.vx = vx;
                w.column = CodeSprites.Add(go.transform, CodeSprites.Square, new Color(0.75f, 0.4f, 1f, 0.35f), 30, Vector2.zero, Vector2.one, "Columna");
                w.bolt = LightningBolt.Create(go.transform, ParalysisColor, 31, 8, 2, 0.4f, 0.6f, 0.1f);
                return w;
            }

            private void Update()
            {
                if (surf == null || owner == null) { Destroy(gameObject); return; }
                Vector3 pos = transform.position;
                pos.x += vx * Time.deltaTime;
                float y0 = surf.LaneY(low, pos.x) - 0.6f, y1 = surf.LaneY(high, pos.x) + 2.2f;
                pos.y = (y0 + y1) * 0.5f;
                transform.position = pos;
                column.transform.localScale = new Vector3(0.9f, y1 - y0, 1f);
                column.color = new Color(0.75f, 0.4f, 1f, 0.25f + Mathf.Abs(Mathf.Sin(Time.time * 15f)) * 0.2f);
                bolt.SetEnds(new Vector2(pos.x, y1), new Vector2(pos.x, y0));

                PlayerController player = PlayerController.Current;
                if (!hit && player != null && player.Health.IsAlive && AxonSurf.Active == surf)
                {
                    int lane = surf.PlayerLane;
                    if (lane >= low && lane <= high && Mathf.Abs(player.Position.x - pos.x) < 0.6f)
                    {
                        hit = true;
                        owner.HitPlayer(6f, pos, 0f, paralyze: true);
                    }
                }
                Camera cam = Camera.main;
                if (cam != null && pos.x < cam.transform.position.x - 16f) Destroy(gameObject);
                if (AxonSurf.Active != surf) Destroy(gameObject);
            }
        }

        /// <summary>Tentáculo nervioso que sale del piso: primero un círculo de aviso, luego el golpe.</summary>
        private class Tentacle : MonoBehaviour
        {
            private float warn, age, damage;
            private bool hit;
            private SpriteRenderer mark, pillar, tip;

            public static void Spawn(PolioBoss owner, Vector2 floorPoint, float warnTime, float damage)
            {
                var go = new GameObject("Tentaculo del poliovirus");
                go.transform.position = floorPoint;
                Tentacle t = go.AddComponent<Tentacle>();
                t.warn = warnTime; t.damage = damage;
                t.mark = CodeSprites.Add(go.transform, CodeSprites.Circle, new Color(1f, 0.3f, 0.6f, 0.5f), 20, new Vector2(0f, 0.05f), new Vector2(1.4f, 0.35f), "Aviso");
                t.pillar = CodeSprites.Add(go.transform, CodeSprites.Capsule, Pink, 21, Vector2.zero, new Vector2(0.1f, 1.5f), "Tentaculo");
                t.pillar.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                t.tip = CodeSprites.Add(go.transform, CodeSprites.Circle, Gold, 22, Vector2.zero, Vector2.one * 0.3f, "Punta");
                t.pillar.enabled = t.tip.enabled = false;
            }

            private void Update()
            {
                age += Time.deltaTime;
                if (age < warn)
                {
                    mark.color = new Color(1f, 0.3f, 0.6f, 0.3f + Mathf.Abs(Mathf.Sin(age * 18f)) * 0.4f);
                    return;
                }
                float k = Mathf.Clamp01((age - warn) / 0.12f);
                float fade = 1f - Mathf.Clamp01((age - warn - 0.45f) / 0.2f);
                float h = 3.6f * k * fade;
                pillar.enabled = tip.enabled = h > 0.05f;
                // La cápsula está girada 90°: su "largo" (X local) es el alto.
                pillar.transform.localScale = new Vector3(Mathf.Max(0.1f, h), 1.5f, 1f);   // cápsula de 1 x 0.5: 0.75 de grueso
                pillar.transform.localPosition = new Vector3(0f, h * 0.5f, 0f);
                tip.transform.localPosition = new Vector3(0f, h, 0f);
                mark.enabled = false;
                PlayerController player = PlayerController.Current;
                if (!hit && h > 0.5f && player != null && player.Health.IsAlive &&
                    Mathf.Abs(player.Position.x - transform.position.x) < 0.55f && player.Position.y < transform.position.y + h)
                {
                    hit = true;
                    Hurtbox box = player.GetComponent<Hurtbox>();
                    if (box != null && box.IsAlive)
                    {
                        DamageInfo info = DamageInfo.Create(damage, DamageKind.Contact, Team.Enemy, transform.position);
                        info.knockback = 6f;
                        box.Damageable.ApplyDamage(info);
                    }
                }
                if (age > warn + 0.7f) Destroy(gameObject);
            }
        }

        /// <summary>Vacuna que aparece en la pelea final (fase 2): inmune a la parálisis y más daño al virus.</summary>
        private class VaccineDrop : MonoBehaviour
        {
            private Vector2 basePos;

            public static void Spawn(Vector2 at)
            {
                var go = new GameObject("Vacuna");
                go.transform.position = at;
                go.AddComponent<VaccineDrop>().basePos = at;
                CodeSprites.Add(go.transform, CodeSprites.Glow, new Color(0.5f, 0.85f, 1f, 0.6f), 30, Vector2.zero, Vector2.one * 1.9f, "Brillo");
                CodeSprites.Add(go.transform, CodeSprites.Capsule, new Color(0.1f, 0.2f, 0.35f), 31, Vector2.zero, new Vector2(1.15f, 1.1f), "Borde");
                CodeSprites.Add(go.transform, CodeSprites.Capsule, new Color(0.95f, 0.98f, 1f), 32, Vector2.zero, new Vector2(1.02f, 0.88f), "Jeringa");
                CodeSprites.Add(go.transform, CodeSprites.Square, new Color(0.3f, 0.6f, 1f), 33, new Vector2(0.05f, 0f), new Vector2(0.22f, 0.44f), "Banda");
                CodeSprites.Add(go.transform, CodeSprites.Square, new Color(0.95f, 0.98f, 1f), 33, new Vector2(0.62f, 0f), new Vector2(0.3f, 0.06f), "Aguja");
            }

            private void Update()
            {
                transform.position = basePos + Vector2.up * Mathf.Sin(Time.time * 3f) * 0.2f;
                PlayerController player = PlayerController.Current;
                if (player == null || !player.Health.IsAlive) return;
                if (Vector2.Distance(player.Motor.Center, transform.position) > 1f) return;
                MotorParalysis.Immunize(12f);
                ParticleFX.Play(ParticleFX.Kind.Sparkle, transform.position, new Color(0.5f, 0.85f, 1f), 18);
                Sfx.Effect("Recoger_Vida", 0.7f);
                SpeedBanner.Show("¡VACUNA!", new Color(0.5f, 0.85f, 1f), 1f);
                GameplayEvents.RaiseMessage("VACUNA: 12 s sin parálisis y tus disparos le hacen más daño al poliovirus.");
                Destroy(gameObject);
            }
        }
    }
}
