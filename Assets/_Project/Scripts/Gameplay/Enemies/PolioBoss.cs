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
    ///  - 2+: MATA FIBRAS adelante (parpadean y se apagan: cámbiate) y lanza ONDAS PARALIZANTES en dos de las cuatro
    ///        fibras (tres desde el tramo 4): si te tocan, pierdes el salto, el disparo o el cambio de fibra unos segundos.
    ///  - 3+: PICADA: marca tu fibra y pasa de frente hacia atrás por ella (al regresar ya no pega).
    ///  - JUSTICIA: antes de cada ataque pregunta si te queda por dónde pasar con lo que ya viene (AxonSurf.RouteOpen);
    ///    si no, lo cambia de fibra o se espera. La parálisis tampoco te quita la única acción que te salva.
    ///  - Le puedes bajar vida durante todo el tramo: su tope (tramoFloors) va bajando conforme avanzas. Si te
    ///    adelantas, se protege un momento (aro blanco) y tus cápsulas rebotan. Su vida se guarda aunque mueras.
    /// Pelea final (arena): flota cerca de ti y a la altura de tus disparos. 1) embestidas, tentáculos y disparos;
    /// 2) además golpe al piso (onda) y rayo paralizante (aparece una vacuna); 3) USURPADOR: se transforma y va más rápido.
    /// Su caja de golpes es lo que se ve: la cápside y los tentáculos (y crece con él en la fase 3).
    /// </summary>
    [RequireComponent(typeof(EnemyHealth))]
    public class PolioBoss : MonoBehaviour
    {
        [SerializeField] private string bossName = "Poliovirus, el usurpador neuronal";
        [SerializeField] private float arenaStartX, arenaEndX, floorY;
        [Tooltip("Hasta dónde le puedes bajar la vida en cada tramo de la carrera (1 a 5). La pelea final se lleva el resto.")]
        [SerializeField] private float[] tramoFloors = { 0.88f, 0.76f, 0.64f, 0.52f, 0.42f };
        [SerializeField] private float shotDamage = 10f, contactDamage = 14f, tentacleDamage = 12f, paralysisTime = 3f;
        [Tooltip("Qué parte del daño recibe durante la carrera (su cápside lo cubre mientras corre): así aguanta los cinco tramos y cada cápsula cuenta.")]
        [SerializeField, Range(0.05f, 1f)] private float raceDamageTaken = 0.25f;
        [Tooltip("Qué parte recibe en la pelea final (ahora que está siempre a tiro, un poco menos que completo).")]
        [SerializeField, Range(0.05f, 1.5f)] private float arenaDamageTaken = 0.8f;
        [SerializeField, TextArea] private string raceMessage =
            "¡El POLIOVIRUS sube por las fibras hacia el cerebro! Dispárale mientras surfeas: le bajas vida en cada tramo.";
        [SerializeField, TextArea] private string arenaMessage =
            "TRONCO ENCEFÁLICO: aquí están los centros de la respiración. ¡Que no pase de aquí!";
        [SerializeField, TextArea] private string defeatMessage =
            "¡Venciste al poliovirus! En la vida real no hay medicamento que lo cure: lo venció la VACUNA y hoy casi desapareció del mundo.";

        private enum Mode { Hidden, Race, ArenaWait, Arena, Dead }
        private enum Act { Hover, ChargeAim, Charge, Tentacles, ShotAim, Slam, Recover }

        /// <summary>Carpeta de sus sonidos (Audio/Resources/SFX): cristal de veinte caras lleno de electricidad.</summary>
        private const string Bank = "Jefe_Poliovirus";
        private BossSfx sfx;

        private EnemyHealth health;
        private Hurtbox hurtbox;
        private Mode mode = Mode.Hidden;
        private PlayerController player;
        private bool announced, subscribed, transformed;
        private int floorSaidTramo = -1, arenaPhase;

        // Carrera
        private AxonSurf lastSurf;
        private float grace, rel = 14f;
        private int bossLane = 1, swoopPhase, waveLow, waveHigh, waveRetries;
        private float laneY, shotTimer, shotWindup, laneTimer, fiberTimer, waveTimer, waveWindup, swoopTimer, swoopWarn, contactCooldown;
        private float raceFloor = 1f, nextShieldSound;
        private float capsidBonus;   // vida de más que le puedes bajar en la carrera por los ANTICÁPSIDE recogidos
        private bool shielded;
        private readonly List<SurfHazard> threats = new List<SurfHazard>();
        private readonly List<SurfHazard> flying = new List<SurfHazard>();   // sus disparos que siguen en camino

        // Arena
        private Act act = Act.Hover;
        private float actTimer, cooldown, hoverSide = 1f, standHeight;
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
        private const float GrownScale = 1.3f;   // tamaño en la fase 3
        private const float FiberWarning = 1.5f, WaveWarning = 1.1f, SwoopWarning = 1.1f;   // avisos más largos: daba poco tiempo

        /// <summary>El poliovirus del nivel (null si no hay). Lo usa el ANTICÁPSIDE que recoges surfeando.</summary>
        public static PolioBoss Current { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { Current = null; }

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
            Current = this;
            health = GetComponent<EnemyHealth>();
            sfx = BossSfx.For(this, Bank);
            hurtbox = GetComponent<Hurtbox>();
            FitHurtbox();
            BuildArt();
            health.SetFlashRenderers(shell, facet, core);
            health.DamageScale = DamageTaken;
            health.Died += OnDied;
            MotorParalysis.Applied += OnParalysis;
            AxonSurf.RunFinished += OnRunFinished;
            SetVisible(false);
        }

        private void OnDestroy()
        {
            if (Current == this) Current = null;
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

        /// <summary>
        /// Caja de golpes = el dibujo completo: la cápside (radio 1.25) y los tentáculos que le cuelgan (hasta 2.25 abajo).
        /// Antes medía 2 x 2 y no crecía en la fase 3: las cápsulas atravesaban las orillas y los tentáculos.
        /// </summary>
        private void FitHurtbox()
        {
            if (hurtbox == null) return;
            float s = transformed ? GrownScale : 1f;
            hurtbox.SetBox(new Vector2(0f, -0.5f * s), new Vector2(2.5f * s, 3.5f * s));
        }

        /// <summary>Vacunado: tus anticuerpos lo marcan y tus disparos le pegan más. Protegido: rebotan.</summary>
        private float DamageTaken(DamageInfo hit)
        {
            float k = MotorParalysis.Immune ? 1.5f : 1f;
            if (mode != Mode.Race) return k * arenaDamageTaken;
            return shielded ? 0f : k * raceDamageTaken;
        }

        /// <summary>
        /// ANTICÁPSIDE (como el pleconaril de verdad, que se mete en la cápside de los picornavirus): se le cae el
        /// escudo y le puedes bajar otro tanto de vida en la carrera. No se acaba con el tiempo: se acaba cuando le
        /// quitas esa vida de más, así que siempre sirve de algo.
        /// </summary>
        public void BreakCapsid(float bonus)
        {
            capsidBonus += Mathf.Max(0f, bonus);
            shielded = false;
            if (shieldRing != null) shieldRing.enabled = false;
            nextShieldSound = Time.time + 3f;
            sfx.Play("Protege", transform.position, 0.7f, 0.65f);   // el mismo sonido, grave: se le rompe
            ParticleFX.Play(ParticleFX.Kind.Burst, transform.position, Gold, 26);
            ScreenFeedback.Blast(0.25f);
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
                    sfx.Play("Entra", player.Position + Vector2.right * 7f);
                }
            }

            int tramo = Mathf.Max(1, lastSurf.Tramo);
            raceFloor = Mathf.Min(raceFloor, Mathf.Max(0f, RaceFloor(tramo) - capsidBonus));   // nunca vuelve a subir (le regresaría vida)
            health.HealthFloor01 = raceFloor;
            health.Invulnerable = !riding;
            bool wasShielded = shielded;
            shielded = health.Health01 <= raceFloor + 0.001f;
            shieldRing.enabled = shielded;
            if (shielded && !wasShielded && Time.time >= nextShieldSound)
            {
                nextShieldSound = Time.time + 4f;   // el tope baja poquito a poco: que no suene cada vez que lo alcanzas
                sfx.Play("Protege", 0.8f);
            }
            if (shielded && floorSaidTramo != tramo)
            {
                floorSaidTramo = tramo;
                GameplayEvents.RaiseMessage("¡El poliovirus se protege! Mientras tenga el aro blanco tus cápsulas rebotan: sigue avanzando y se le cae.");
            }

            float bx = riding ? surf.BoardX : player.Position.x;
            float t = Time.time;

            // Distancia: casi siempre adelante (8 a 10.5); en la picada pasa de frente hacia atrás.
            if (swoopPhase == 2)
            {
                rel = Mathf.MoveTowards(rel, -8f, 22f * dt);
                if (rel <= -7.9f)
                {
                    // Regresa por la fibra más lejos de la tuya y sin pegar: por la espalda no lo verías venir.
                    swoopPhase = 3;
                    int mine = lastSurf.PlayerLane;
                    bossLane = mine >= lastSurf.Lanes - 1 - mine ? 0 : lastSurf.Lanes - 1;
                }
                else SwoopContact();
            }
            else if (swoopPhase == 3)
            {
                rel = Mathf.MoveTowards(rel, 9f, 11f * dt);
                if (rel >= 8.9f) swoopPhase = 0;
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
                sfx.Play("Cruza", 0.4f, 0.85f + 0.12f * bossLane);   // más agudo entre más arriba se va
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
                shotTimer = Mathf.Lerp(2.8f, 1.7f, k) + Random.Range(-0.2f, 0.4f);   // antes 2.3 a 1.4: encimado con las trampas no se podía
                shotWindup = 0.45f;
                sfx.Charge("CargaDisparo", shotWindup, 0.75f);
            }

            if (tramo >= 2)
            {
                // Mata una fibra adelante.
                if ((fiberTimer -= dt) <= 0f)
                    fiberTimer = KillFiber(surf, bx) ? Mathf.Lerp(5.5f, 4f, k) + Random.Range(-0.4f, 0.6f) : 0.5f;
                // Onda paralizante en dos fibras (o tres), con aviso.
                if (waveWindup > 0f)
                {
                    waveWindup -= dt;
                    ShowWarnBand(surf, waveLow, waveHigh, x, 1.6f, waveWindup);
                    if (waveWindup <= 0f)
                    {
                        // Si mientras avisaba te quedaste sin salida (un pasillo, una parálisis), se espera un poco.
                        if (Fair(surf, WaveHazard(x, speed, tramo, 0f))) { ClearWarn(); LaunchWave(surf, x, speed, tramo); }
                        else if (waveRetries++ < 5) waveWindup = 0.25f;
                        else { ClearWarn(); waveWindup = 0f; }
                    }
                }
                else if ((waveTimer -= dt) <= 0f && swoopPhase == 0)
                    waveTimer = AimWave(surf, x, speed, tramo) ? Mathf.Lerp(7.6f, 5.4f, k) + Random.Range(-0.5f, 0.8f) : 0.5f;
            }

            if (tramo >= 3)
            {
                // Picada: marca tu fibra y pasa de frente.
                if (swoopWarn > 0f)
                {
                    swoopWarn -= dt;
                    ShowWarnBand(surf, bossLane, bossLane, (bx + x) * 0.5f, Mathf.Abs(x - bx) + 4f, swoopWarn);
                    if (swoopWarn <= 0f) { ClearWarn(); swoopPhase = 2; sfx.Play("Picada"); }
                }
                else if (swoopPhase == 0 && waveWindup <= 0f && (swoopTimer -= dt) <= 0f)
                {
                    int lane = surf.PlayerLane;
                    var pass = new SurfHazard
                    {
                        laneLow = lane, laneHigh = lane, from = x + speed * SwoopWarning - 1.4f, to = x + speed * SwoopWarning + 1.4f,
                        speed = speed - 22f, timeRef = t + SwoopWarning, activeAt = t + SwoopWarning
                    };
                    if (Fair(surf, pass))
                    {
                        swoopTimer = Mathf.Lerp(11.5f, 8f, k) + Random.Range(-1f, 1.5f);
                        swoopWarn = SwoopWarning;
                        sfx.Charge("CargaPicada", swoopWarn);
                        bossLane = lane;
                    }
                    else swoopTimer = 0.5f;
                }
            }
        }

        /// <summary>Hasta dónde le puedes bajar la vida ahora: va del tope del tramo anterior al de este conforme avanzas.</summary>
        private float RaceFloor(int tramo)
        {
            float top = tramo <= 1 ? 1f : Floor(tramo - 1);
            float done = Mathf.InverseLerp(lastSurf.StartX, lastSurf.EndX, player.Position.x);
            return Mathf.Lerp(top, Floor(tramo), Mathf.Clamp01(0.2f + done * 1.1f));
        }

        // ---------------------------------------------------------------- justicia: siempre queda una salida

        /// <summary>¿Queda por dónde pasar con lo que ya viene (nivel, ondas y disparos en camino) y además 'extra'?</summary>
        private bool Fair(AxonSurf surf, SurfHazard extra, float seconds = 3.6f, bool anyLane = false)
        {
            Threats();
            threats.Add(extra);
            return surf.RouteOpen(threats, !MotorParalysis.Blocks(MotorParalysis.Ability.Lanes), !MotorParalysis.Blocks(MotorParalysis.Ability.Jump), seconds, anyLane);
        }

        private void Threats()
        {
            threats.Clear();
            foreach (Wave w in waves) if (w != null) threats.Add(w.Hazard);
            for (int i = flying.Count - 1; i >= 0; i--)
            {
                if (Time.time - flying[i].timeRef > 2f) flying.RemoveAt(i);
                else threats.Add(flying[i]);
            }
        }

        /// <summary>Apaga una fibra adelante: de preferencia la tuya; si eso te dejara sin salida, otra.</summary>
        private bool KillFiber(AxonSurf surf, float bx)
        {
            int lane = Random.value < 0.65f ? surf.PlayerLane : Random.Range(0, surf.Lanes);
            float at = bx + Random.Range(18f, 24f);
            float len = Random.Range(5f, 7f);   // antes 6 a 8.5: una fibra muerta larga tapaba demasiado tiempo
            // Si el nivel ya tiene un bloqueo o una fibra muerta por ahí, no pone otra: juntar dos de estas (que no se
            // saltan y duran) era lo que dejaba sin salida.
            foreach (SurfHazard busy in surf.HazardsBetween(bx + 3f, at + len + 8f))
                if (busy.period <= 0f && !busy.needsJump) return false;
            for (int i = 0; i < surf.Lanes; i++, lane = (lane + 1) % surf.Lanes)
            {
                var dead = new SurfHazard { laneLow = lane, laneHigh = lane, from = at, to = at + len, activeAt = Time.time + FiberWarning };
                // Dura mucho: tiene que quedar salida vengas en la fibra que vengas (antes solo se miraba la tuya).
                if (!Fair(surf, dead, 5f, true)) continue;
                surf.KillFiberAhead(at, lane, len, FiberWarning);
                beam.SetEnds(transform.position, new Vector2(at + len * 0.5f, surf.LaneY(lane, at) - 0.5f));
                beam.Show(true);
                beamTime = 0.35f;
                sfx.Play("MataFibra", 0.75f);
                return true;
            }
            return false;
        }

        private float WaveSpeed(float speed, int tramo) => speed - (8f + tramo);

        private SurfHazard WaveHazard(float x, float speed, int tramo, float delay)
        {
            float at = x - 1f + speed * delay;
            return new SurfHazard
            {
                laneLow = waveLow, laneHigh = waveHigh, from = at - 0.8f, to = at + 0.8f, speed = WaveSpeed(speed, tramo),
                timeRef = Time.time + delay, activeAt = Time.time + delay
            };
        }

        /// <summary>Escoge en qué fibras va la onda (dos vecinas; a veces tres desde el tramo 4) y empieza el aviso.</summary>
        private bool AimWave(AxonSurf surf, float x, float speed, int tramo)
        {
            // La onda te persigue varios segundos: si además hay un bloqueo o una fibra muerta adelante, no la lanza
            // (es la mezcla que dejaba sin salida). La guarda para cuando el camino esté limpio.
            foreach (SurfHazard busy in surf.HazardsBetween(x, x + 30f))
                if (busy.period <= 0f && !busy.needsJump) return false;
            int cover = surf.Lanes <= 2 ? 1 : tramo >= 4 && surf.Lanes > 3 && Random.value < 0.4f ? 3 : 2;
            for (; cover >= 1; cover--)
            {
                int places = surf.Lanes - cover + 1, low = Random.Range(0, places);
                for (int i = 0; i < places; i++, low = (low + 1) % places)
                {
                    waveLow = low;
                    waveHigh = low + cover - 1;
                    if (!Fair(surf, WaveHazard(x, speed, tramo, WaveWarning), 5f)) continue;   // dura mucho: se mira más adelante
                    waveWindup = WaveWarning;
                    sfx.Charge("CargaOnda", waveWindup, 0.9f);
                    waveRetries = 0;
                    return true;
                }
            }
            return false;
        }

        private void ResetRaceTimers(int tramo)
        {
            shotTimer = 1.5f; shotWindup = 0f;
            laneTimer = 2f;
            fiberTimer = 3f;
            waveTimer = 4.5f; waveWindup = 0f;
            swoopTimer = 6f; swoopWarn = 0f;
            flying.Clear();
        }

        private void FireRaceShots(AxonSurf surf, float bx, float speed, int tramo)
        {
            var lanes = new List<int> { surf.PlayerLane };
            if (tramo >= 3 && surf.Lanes > 2)
            {
                // El segundo no va a la fibra de arriba de la tuya: te pegaría justo cuando saltas el primero.
                int other = Random.Range(0, surf.Lanes);
                while (other == surf.PlayerLane || other == surf.PlayerLane + 1) other = (other + 1) % surf.Lanes;
                lanes.Add(other);
            }
            float closing = 10f + tramo;   // qué tan rápido se acercan a ti
            bool fired = false;
            foreach (int lane in lanes)
            {
                Vector2 from = (Vector2)transform.position + Vector2.left * 0.9f;
                var shot = new SurfHazard
                {
                    laneLow = lane, laneHigh = lane, from = from.x - 0.7f, to = from.x + 0.7f, speed = speed - closing,
                    timeRef = Time.time, activeAt = Time.time, needsJump = true
                };
                if (!Fair(surf, shot)) continue;
                flying.Add(shot);
                float time = Mathf.Max(0.4f, (from.x - bx) / closing);
                float targetY = surf.LaneY(lane, bx) + 0.95f;
                var velocity = new Vector2(speed - closing, (targetY - from.y) / time);
                Shot.Spawn(from, velocity, shotDamage, false, 0.3f);
                fired = true;
            }
            if (fired) sfx.Play("Dispara", 0.8f, lanes.Count > 1 ? 1.08f : 1f);
        }

        private void LaunchWave(AxonSurf surf, float x, float speed, int tramo)
        {
            Wave w = Wave.Spawn(this, surf, x - 1f, waveLow, waveHigh, WaveSpeed(speed, tramo));
            waves.Add(w);
            sfx.Play("OndaParaliza", 0.95f);
        }

        /// <summary>Solo te pega si estás en su fibra y de verdad te toca (con doble salto le pasas por encima).</summary>
        private void SwoopContact()
        {
            AxonSurf surf = AxonSurf.Active;
            if (surf == null || contactCooldown > 0f || surf.PlayerLane != bossLane) return;
            Hurtbox box = player.GetComponent<Hurtbox>();
            if (box == null || !box.OverlapsCircle(transform.position, 1.05f)) return;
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
            if (player != null) sfx.Play("Paraliza", player.Position, 0.9f);
        }

        /// <summary>
        /// Te paraliza una acción (salto, disparo o cambio de fibra). Si con lo que viene necesitas saltar o cambiarte de
        /// fibra para salvarte, esa no: te quita el disparo.
        /// </summary>
        private void Paralyze()
        {
            var ability = MotorParalysis.Ability.Shoot;
            float r = Random.value;
            AxonSurf surf = AxonSurf.Active;
            if (surf == null) { if (r < 0.5f) ability = MotorParalysis.Ability.Dash; }
            else if (r < 0.67f)
            {
                bool jump = r < 0.34f;
                Threats();
                bool canSwitch = jump && !MotorParalysis.Blocks(MotorParalysis.Ability.Lanes);
                bool canJump = !jump && !MotorParalysis.Blocks(MotorParalysis.Ability.Jump);
                if (surf.RouteOpen(threats, canSwitch, canJump, paralysisTime + 1f))
                    ability = jump ? MotorParalysis.Ability.Jump : MotorParalysis.Ability.Lanes;
            }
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
            if (box.Damageable.ApplyDamage(info).outcome == HitOutcome.Damaged) sfx.Play("Golpea", box.Center, 0.9f);
            if (paralyze) Paralyze();
        }

        // ---------------------------------------------------------------- arena final

        private void BeginArena()
        {
            mode = Mode.Arena;
            SetVisible(true);
            ClearWarn();
            shielded = false;
            shieldRing.enabled = false;
            standHeight = 0f;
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
            sfx.Play("Entra", player.Position, 1f, 0.92f);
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
                    sfx.Play("Enfurece");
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
                    if (arenaPhase >= 2 && r < 0.25f) { act = Act.Slam; actTimer = 0.55f; sfx.Charge("CargaAzote", actTimer + 0.15f); break; }
                    if (r < 0.55f)
                    {
                        act = Act.ChargeAim;
                        actTimer = 0.75f * pace;
                        sfx.Charge("CargaEmbestida", actTimer, 0.9f);
                        chargesLeft = arenaPhase == 3 ? 2 : 1;
                        break;
                    }
                    if (r < 0.8f) { StartTentacles(); break; }
                    act = Act.ShotAim;
                    actTimer = 0.45f * pace;
                    sfx.Charge("CargaDisparo", actTimer, 0.8f);
                    break;
                }
                case Act.ShotAim:
                {
                    // Se le hincha el núcleo (como en la carrera) y dispara en abanico.
                    HoverInArena(dt);
                    actTimer -= dt;
                    core.transform.localScale = Vector3.one * (0.62f + Mathf.Max(0f, 0.45f - actTimer) * 0.8f);
                    if (actTimer > 0f) break;
                    core.transform.localScale = Vector3.one * 0.62f;
                    ArenaShots();
                    act = Act.Hover;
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
                        sfx.Play("Embiste", 1f, transformed ? 1.1f : 1f);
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
                        sfx.Play("Choca", 0.85f);
                        if (--chargesLeft > 0) { act = Act.ChargeAim; actTimer = 0.45f; sfx.Charge("CargaEmbestida", actTimer, 0.9f); }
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
                    // Se eleva cargándose (aviso), se deja caer y manda una descarga por el suelo hacia los dos lados (sáltala).
                    if (actTimer > 0f)
                    {
                        actTimer -= dt;
                        p.y = Mathf.MoveTowards(p.y, floorY + 3.6f, 5f * dt);
                        transform.position = p;
                        art.localPosition = Random.insideUnitCircle * 0.07f;
                        if (actTimer <= 0f) art.localPosition = Vector3.zero;
                        break;
                    }
                    p.y = Mathf.MoveTowards(p.y, floorY + 1.1f, 16f * dt);
                    transform.position = p;
                    if (p.y <= floorY + 1.11f)
                    {
                        Vector2 floorPoint = new Vector2(p.x, floorY);
                        GroundPulseWave.Spawn(floorPoint, -1f, 9f, tentacleDamage, ParalysisColor, Bank);
                        GroundPulseWave.Spawn(floorPoint, 1f, 9f, tentacleDamage, ParalysisColor, Bank);
                        ParticleFX.Electric(floorPoint + Vector2.up * 0.3f, 24);
                        Shake(0.4f, 0.35f);
                        sfx.Play("Azota", floorPoint);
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
                    // Se queda un momento donde cayó (aprovecha) y vuelve a flotar.
                    p.y = Mathf.MoveTowards(p.y, floorY + 2.05f, 6f * dt);
                    transform.position = p;
                    if ((actTimer -= dt) <= 0f) { act = Act.Hover; cooldown = 0.8f * pace; }
                    break;
                }
            }

            if (act != Act.Charge && contactCooldown <= 0f && Vector2.Distance(transform.position, player.Motor.Center) < 1.15f)
                HitPlayer(contactDamage * 0.7f, transform.position, 7f);
        }

        /// <summary>
        /// Flota a unas 7 u de ti y a la altura de tu cañón: parado en el piso (o en una plataforma) tus disparos de
        /// frente le dan. Antes se iba a la orilla contraria, más lejos de lo que llegan las cápsulas, y más arriba.
        /// Si lo arrinconas, te pasa por encima al otro lado.
        /// </summary>
        private void HoverInArena(float dt)
        {
            if (player == null) return;
            const float margin = 2.2f, distance = 6.8f;
            Vector2 p = transform.position;
            float px = player.Position.x, dx = p.x - px;
            float right = arenaEndX - margin - px, left = px - (arenaStartX + margin);
            // Se queda del lado donde está si ahí cabe; si lo arrinconas, cruza al otro.
            if (Mathf.Abs(dx) > 1f && (dx > 0f ? right : left) >= 4f) hoverSide = Mathf.Sign(dx);
            else if ((hoverSide > 0f ? right : left) < 4f) hoverSide = right > left ? 1f : -1f;
            float targetX = Mathf.Clamp(px + hoverSide * distance, arenaStartX + margin, arenaEndX - margin);
            if (player.Motor.IsGrounded) standHeight = Mathf.Clamp(player.Position.y - floorY, 0f, 5f);
            float speed = Mathf.Lerp(14f, arenaPhase == 3 ? 7.5f : 5.5f, Mathf.Abs(dx) / distance);   // encimado, se aparta rápido
            p.x = Mathf.MoveTowards(p.x, targetX, speed * dt);
            float over = Mathf.Abs(p.x - px) < 2.2f ? 2.4f : 0f;   // cruzando por encima de ti
            float height = 2.05f + standHeight * 0.85f + over + Mathf.Sin(Time.time * 2.2f) * 0.4f;
            p.y = Mathf.MoveTowards(p.y, floorY + height, 7f * dt);
            transform.position = p;
            if (mode == Mode.ArenaWait) Face(player.Position.x < p.x ? -1f : 1f);
        }

        private void StartTentacles()
        {
            act = Act.Tentacles;
            int count = arenaPhase == 3 ? 5 : 3;
            float warn = arenaPhase == 3 ? 0.6f : 0.8f;
            float baseX = player.Position.x;
            for (int i = 0; i < count; i++)
            {
                float offset = (i - (count - 1) * 0.5f) * 2.6f;
                float x = Mathf.Clamp(baseX + offset, arenaStartX + 0.6f, arenaEndX - 0.6f);
                Tentacle.Spawn(this, new Vector2(x, floorY), warn, tentacleDamage);
            }
            actTimer = 1.4f;
            sfx.Charge("CargaTentaculos", warn, 0.9f);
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
            sfx.Play("Dispara", from, 0.9f, count > 3 ? 1.1f : 1f);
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
            health.SetFlashRenderers(shell, facet, core);   // que el parpadeo de daño regrese a estos colores
            FitHurtbox();
            ParticleFX.Explosion(transform.position, ParalysisColor);
            Shake(0.5f, 0.6f);
            sfx.Play("Usurpa");
        }

        private void OnPlayerRespawned(Vector2 at)
        {
            MotorParalysis.Clear();
            sfx.CancelAll();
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
            float s = transformed ? GrownScale : 1f;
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
                    BossSfx.At(Bank, "Disparo_Choca", p, 0.75f, paralyze ? 0.85f : 1f);
                    if (paralyze && result.outcome != HitOutcome.Ignored) ParalyzeRandom();
                    ParticleFX.Hit(p, paralyze ? ParalysisColor : Magenta);
                    Destroy(gameObject);
                    return;
                }
                Camera cam = Camera.main;
                bool far = cam != null && Mathf.Abs(p.x - cam.transform.position.x) > 22f;
                if (life <= 0f || far) Destroy(gameObject);
            }

            /// <summary>El salto no: junto con el rayo viene la descarga del piso, que solo se esquiva saltando.</summary>
            private static void ParalyzeRandom() =>
                MotorParalysis.Apply(Random.value < 0.5f ? MotorParalysis.Ability.Shoot : MotorParalysis.Ability.Dash, 3f);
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

            /// <summary>Vista como regla, para saber si te queda por dónde pasar.</summary>
            public SurfHazard Hazard => new SurfHazard
            {
                laneLow = low, laneHigh = high, from = transform.position.x - 0.8f, to = transform.position.x + 0.8f, speed = vx, timeRef = Time.time
            };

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
            private bool hit, emerged;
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
                if (!emerged) { emerged = true; BossSfx.At(Bank, "Tentaculos", transform.position); }   // salen todos juntos: suena uno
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
                        if (box.Damageable.ApplyDamage(info).outcome == HitOutcome.Damaged) BossSfx.At(Bank, "Golpea", box.Center, 0.9f);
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
