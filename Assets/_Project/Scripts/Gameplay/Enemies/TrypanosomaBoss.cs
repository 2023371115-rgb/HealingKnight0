using System.Collections.Generic;
using HealingKnight.Core.Combat;
using HealingKnight.Core.Damage;
using HealingKnight.Core.Pooling;
using HealingKnight.Gameplay.Audio;
using HealingKnight.Gameplay.Combat;
using HealingKnight.Gameplay.Effects;
using HealingKnight.Gameplay.Flight;
using HealingKnight.Gameplay.Hazards;
using HealingKnight.Gameplay.Level;
using HealingKnight.Gameplay.Movement;
using HealingKnight.Gameplay.Player;
using UnityEngine;
using HealingKnight.Gameplay.Dialogue;

namespace HealingKnight.Gameplay.Enemies
{
    /// <summary>
    /// JEFE del Corazón: T. CRUZI, EL DRAGÓN DE CHAGAS. El parásito (largo, con flagelo y membrana ondulante) convertido
    /// en dragón: la membrana es su ala, el flagelo su bigote-látigo y sus LLAMAS AZULES (no es fuego de verdad, es un
    /// ataque que lo parece) son la INFLAMACIÓN del músculo del corazón (miocarditis).
    /// - Vuela en ocho y se LANZA hacia ti (antes parpadea).
    /// - BOLAS DE FUEGO: escupe 3 (5 enojado) en arco a donde estás; al caer dejan fuego en el piso un rato.
    /// - LLAMARADA: sube a un lado, abre el hocico (brilla) y barre el piso con un lanzallamas. ¡Salta sobre el fuego!
    /// - PULSO DEL CINETOPLASTO: el punto morado de la cola brilla y suelta ondas violeta por el piso: ¡salta!
    /// - LÁTIGO FLAGELAR: si estás cerca, apunta con el flagelo (línea tenue) y latiguea en esa línea.
    /// - FASE 2 (≤50 %): se oscurece a tonos violeta, vuela más rápido, escupe 5 bolas y su llamarada se vuelve
    ///   blanca-cian y barre de ida y vuelta.
    /// - ARRITMIA (desde 65 % y luego cada rato): se mete al músculo del corazón (no le haces nada) y el latido se
    ///   vuelve DESORDENADO. En cada latido el piso da TOQUE: brilla justo antes, ¡salta! Hay que leer el ritmo nuevo.
    /// Se trata con antiparasitario. Biología: lo pasa la chinche besucona (triatomino); se esconde en el músculo del
    /// corazón y con los años causa arritmias y un corazón grande y débil.
    /// </summary>
    [RequireComponent(typeof(EnemyHealth))]
    public class TrypanosomaBoss : MonoBehaviour
    {
        private enum State { Swim, Aim, Lunge, Fireballs, BreathRise, BreathCharge, Breath, PulseCharge, WhipAim, Whip, Burrowed, Dead }

        [SerializeField] private string bossName = "CRUZI, EL DRAGÓN DE CHAGAS";
        [SerializeField] private Transform visual;
        [SerializeField] private Projectile projectilePrefab;
        [SerializeField] private float swimHeight = 4.2f;
        [SerializeField] private float lungeSpeed = 13f;
        [SerializeField] private float contactDamage = 13f;
        [SerializeField] private float shockDamage = 8f;
        [SerializeField] private float arrhythmiaEvery = 15f;
        [SerializeField] private float arrhythmiaTime = 8f;
        [Header("Fuego")]
        [SerializeField] private float fireballDamage = 10f;
        [SerializeField] private float breathDamage = 11f;
        [SerializeField] private float breathHeight = 6.5f;
        [SerializeField] private float breathSweepTime = 2.4f;
        [SerializeField] private float pulseDamage = 9f;
        [SerializeField] private float whipDamage = 12f;
        [SerializeField] private Vector2 kinetoplastOffset = new Vector2(-1.2f, -1.2f);
        [SerializeField] private Vector2 mouthOffset = new Vector2(2.05f, -0.15f);

        /// <summary>Carpeta de sus sonidos (Audio/Resources/SFX): dragón de verdad, con garganta, alas y fuego.</summary>
        private const string Bank = "Jefe_TCruzi";

        private EnemyHealth health;
        private BossSfx sfx;
        private ComponentPool<Projectile> pool;
        private State state = State.Swim;
        private float floorY, t, timer, contactCooldown, arrhythmiaTimer, shockCooldown;
        private Vector2 lungeDir, burrowSpot;
        private bool arrhythmia, toldArrhythmia, dead;
        private readonly List<Transform> segments = new List<Transform>();
        private readonly List<SpriteRenderer> floorGlow = new List<SpriteRenderer>();
        private int facing = -1;
        private int fireballsLeft, sweepsLeft;
        private float breathCooldown, breathTick, breathFrom, breathTo, breathEmit;
        private bool toldBreath, toldFireballs;
        private SpriteRenderer mouthGlow;
        private readonly List<SpriteRenderer> beam = new List<SpriteRenderer>();
        private const int BeamPieces = 9;
        private bool Angry => health.Health01 <= 0.5f;
        private bool phaseTwo, toldPulse, toldWhip, whipHit;
        private float pulseCooldown = 4f;
        private int pulsesLeft;
        private Vector2 whipFrom, whipTo;
        private SpriteRenderer kinetoGlow;
        private readonly List<SpriteRenderer> whip = new List<SpriteRenderer>();
        private const int WhipPieces = 12;
        private static readonly Color Violet = new Color(0.7f, 0.4f, 1f);

        private BossPoses poses;

        private void Awake()
        {
            health = GetComponent<EnemyHealth>();
            sfx = BossSfx.For(this, Bank);
            poses = GetComponent<BossPoses>();
            if (poses != null && !poses.HasArt) poses = null;
        }
        private void OnEnable() { health.Died += OnDied; Heartbeat.Beat += OnBeat; }
        private void OnDisable() { health.Died -= OnDied; Heartbeat.Beat -= OnBeat; }

        private void OnDestroy()
        {
            if (!dead) GameplayEvents.RaiseBossEnded();
            if (Heartbeat.Current != null) Heartbeat.Current.Irregular = 0f;
            pool?.Clear();
            foreach (SpriteRenderer r in beam) if (r != null) Destroy(r.gameObject);
            foreach (SpriteRenderer r in whip) if (r != null) Destroy(r.gameObject);
            foreach (SpriteRenderer r in floorGlow) if (r != null) Destroy(r.transform.parent != null ? r.transform.parent.gameObject : r.gameObject);
        }

        private void Start()
        {
            floorY = transform.position.y;
            if (projectilePrefab != null) pool = new ComponentPool<Projectile>(projectilePrefab, 8, 30);
            if (visual != null)
                foreach (Transform c in visual) if (c.name.StartsWith("Segmento")) segments.Add(c);
            // Brillo del piso para el toque de la arritmia.
            for (float x = WalkableArea.MinX + 0.8f; x < WalkableArea.MaxX; x += 1.6f)
            {
                var g = new GameObject("ToquePiso");
                g.transform.position = new Vector3(x, floorY + 0.15f, 0f);
                SpriteRenderer r = CodeSprites.Add(g.transform, CodeSprites.Glow, new Color(1f, 0.95f, 0.4f, 0f), 45, Vector2.zero, new Vector2(2.2f, 1f), "Toque");
                floorGlow.Add(r);
            }
            // Fuego del hocico y del lanzallamas (se prenden solo al usarlos).
            mouthGlow = CodeSprites.Add(transform, CodeSprites.Glow, new Color(0.35f, 0.75f, 1f, 0f), 49, Vector2.zero, Vector2.one * 2.2f, "Hocico");
            for (int i = 0; i < BeamPieces; i++)
            {
                var g = new GameObject("Llamarada");
                SpriteRenderer r = CodeSprites.Add(g.transform, CodeSprites.Glow, new Color(0.3f, 0.65f, 1f, 0f), 48, Vector2.zero, Vector2.one, "Llama");
                beam.Add(r);
            }
            breathCooldown = 5f;
            kinetoGlow = CodeSprites.Add(transform, CodeSprites.Glow, new Color(Violet.r, Violet.g, Violet.b, 0f), 49, kinetoplastOffset, Vector2.one * 1.6f, "Cinetoplasto");
            for (int i = 0; i < WhipPieces; i++)
            {
                var g = new GameObject("Latigo");
                whip.Add(CodeSprites.Add(g.transform, CodeSprites.Glow, new Color(0.8f, 0.6f, 1f, 0f), 49, Vector2.zero, Vector2.one * 0.5f, "Flagelo"));
            }
            GameplayEvents.RaiseBossStarted(bossName, health);
            GameplayEvents.RaiseMessage("¡T. CRUZI se volvió DRAGÓN! Sus llamas azules son la INFLAMACIÓN que el Chagas causa en el corazón. " +
                "Esquiva sus bolas de llama y salta su llamarada. ANTIPARASITARIO.");
            timer = 1.5f;
            transform.position = new Vector3(transform.position.x, floorY + swimHeight, 0f);
            sfx.Play("Ruge");
        }

        private void Update()
        {
            if (dead) return;
            float dt = Time.deltaTime;
            t += phaseTwo ? dt * 1.4f : dt;   // en fase 2 vuela más rápido
            if (contactCooldown > 0f) contactCooldown -= dt;
            if (shockCooldown > 0f) shockCooldown -= dt;
            if (breathCooldown > 0f) breathCooldown -= dt;
            if (pulseCooldown > 0f) pulseCooldown -= dt;
            if (!phaseTwo && Angry) StartPhaseTwo();
            PlayerController player = PlayerController.Current;
            bool alive = player != null && player.Health.IsAlive;
            float minX = WalkableArea.MinX + 2f, maxX = WalkableArea.MaxX - 2f;

            // La arritmia llega a partir del 65 % y luego cada rato.
            if (state != State.Burrowed && !Breathing && health.Health01 <= 0.65f)
            {
                arrhythmiaTimer -= dt;
                if (!toldArrhythmia || arrhythmiaTimer <= 0f) StartArrhythmia();
            }

            timer -= dt;
            Vector2 pos = transform.position;
            switch (state)
            {
                case State.Swim:
                {
                    float x = Mathf.Lerp(minX, maxX, 0.5f + 0.5f * Mathf.Sin(t * 0.55f));
                    float y = floorY + swimHeight + Mathf.Sin(t * 1.1f) * 1.6f;
                    Vector2 next = Vector2.Lerp(pos, new Vector2(x, y), 1f - Mathf.Exp(-2f * dt));
                    facing = next.x < pos.x ? -1 : 1;
                    pos = next;
                    sfx.Idle("Grune", phaseTwo ? 2.6f : 3.5f, phaseTwo ? 4.5f : 6.5f, phaseTwo ? 0.75f : 0.6f);
                    if (timer <= 0f && alive) ChooseAttack();
                    break;
                }
                case State.Fireballs:
                    // Se queda flotando y escupe la ráfaga de bolas, una tras otra.
                    pos = Vector2.Lerp(pos, new Vector2(pos.x, floorY + swimHeight + 0.5f), 1f - Mathf.Exp(-3f * dt));
                    if (alive) facing = player.Position.x < pos.x ? -1 : 1;
                    if (timer <= 0f)
                    {
                        if (fireballsLeft > 0 && alive) { ShootFireball(player); fireballsLeft--; timer = 0.25f; }
                        else { state = State.Swim; timer = Random.Range(1.4f, 2.2f); }
                    }
                    break;
                case State.BreathRise:
                {
                    // Sube a un lado de la arena, viendo hacia el centro.
                    Vector2 spot = new Vector2(breathFrom < breathTo ? minX : maxX, floorY + breathHeight);
                    pos = Vector2.Lerp(pos, spot, 1f - Mathf.Exp(-4f * dt));
                    facing = breathFrom < breathTo ? 1 : -1;
                    if (timer <= 0f || (pos - spot).sqrMagnitude < 0.05f)
                    {
                        state = State.BreathCharge;
                        timer = 1f;
                        if (poses != null) { poses.Show(BossPoses.Pose.Attack, 1f + breathSweepTime * sweepsLeft); poses.HoldIntro = true; }   // toma aire
                        sfx.Charge("CargaLlamarada", timer);
                    }
                    break;
                }
                case State.BreathCharge:
                {
                    // Aviso: el hocico se pone al rojo y echa humo.
                    Vector2 mouth = Mouth(pos);
                    SetMouthGlow(1f - timer, mouth);
                    if (Random.value < 0.4f) ParticleFX.Fire(mouth, 1);
                    if (timer <= 0f)
                    {
                        state = State.Breath; timer = breathSweepTime; breathTick = 0f; ScreenFeedback.Blast(0.4f);
                        sfx.Play("Llamarada", mouth);
                        if (poses != null) poses.HoldIntro = false;   // ¡suelta el fuego!
                    }
                    break;
                }
                case State.Breath:
                {
                    float k = 1f - Mathf.Clamp01(timer / breathSweepTime);
                    float hitX = Mathf.Lerp(breathFrom, breathTo, Mathf.SmoothStep(0f, 1f, k));
                    Vector2 mouth = Mouth(pos);
                    SetMouthGlow(1f, mouth);
                    sfx.Hold("Llamas", 0.85f, phaseTwo ? 1.12f : 1f);
                    DrawBeam(mouth, new Vector2(hitX, floorY));
                    BreathDamage(player, hitX);
                    if (timer <= 0f)
                    {
                        sweepsLeft--;
                        if (sweepsLeft > 0)
                        {
                            // De regreso (enojado).
                            float a = breathFrom; breathFrom = breathTo; breathTo = a;
                            timer = breathSweepTime;
                            sfx.Play("Llamarada", mouth, 0.8f, 1.12f);
                        }
                        else EndBreath();
                    }
                    break;
                }
                case State.Aim:
                    // Parpadea apuntando: luego se lanza en línea recta.
                    if (visual != null) visual.gameObject.SetActive(Mathf.Sin(Time.time * 30f) > -0.3f);
                    if (alive) lungeDir = (player.Position + Vector2.up * 0.8f - pos).normalized;
                    if (timer <= 0f)
                    {
                        if (visual != null) visual.gameObject.SetActive(true);
                        state = State.Lunge;
                        timer = 0.65f;
                        sfx.Play("Embiste", 1f, phaseTwo ? 1.08f : 1f);
                    }
                    break;
                case State.Lunge:
                    pos += lungeDir * lungeSpeed * dt;
                    pos.x = Mathf.Clamp(pos.x, minX, maxX);
                    pos.y = Mathf.Clamp(pos.y, floorY + 0.8f, floorY + 8f);
                    facing = lungeDir.x < 0f ? -1 : 1;
                    if (timer <= 0f) { state = State.Swim; timer = Random.Range(1.6f, 2.6f); }
                    break;
                case State.PulseCharge:
                {
                    // El cinetoplasto brilla cada vez más; al llenarse suelta dos ondas por el piso.
                    pos = Vector2.Lerp(pos, new Vector2(pos.x, floorY + 3.2f), 1f - Mathf.Exp(-4f * dt));
                    SetKinetoGlow(1f - Mathf.Clamp01(timer / 0.8f));
                    if (timer <= 0f)
                    {
                        Vector2 at = new Vector2(Mathf.Clamp(pos.x, WalkableArea.MinX, WalkableArea.MaxX), floorY);
                        float speed = phaseTwo ? 10f : 8f;
                        GroundPulseWave.Spawn(at, -1f, speed, pulseDamage, Violet, Bank);
                        GroundPulseWave.Spawn(at, 1f, speed, pulseDamage, Violet, Bank);
                        ParticleFX.Explosion(Kinetoplast(pos), Violet);
                        ScreenFeedback.Blast(0.35f);
                        sfx.Play("Pulso", at);
                        pulsesLeft--;
                        if (pulsesLeft > 0) { timer = 0.8f; sfx.Charge("CargaPulso", timer); }
                        else { state = State.Swim; timer = Random.Range(1.2f, 1.8f); }
                    }
                    break;
                }
                case State.WhipAim:
                    // Apunta con el flagelo: línea tenue hacia donde estás. Luego latiguea en esa línea.
                    if (alive) { facing = player.Position.x < pos.x ? -1 : 1; whipTo = WhipEnd(pos, player); }
                    whipFrom = Mouth(pos) + Vector2.up * 0.6f;
                    DrawWhip(0.3f, 0.35f);
                    if (timer <= 0f)
                    {
                        state = State.Whip; timer = 0.3f; whipHit = false;
                        sfx.Play("Latigo");
                        if (poses != null) poses.Show(BossPoses.Pose.Attack, 0.4f);
                    }
                    break;
                case State.Whip:
                    whipFrom = Mouth(pos) + Vector2.up * 0.6f;
                    DrawWhip(Mathf.Clamp01(timer / 0.3f) * 0.95f, 0.8f);
                    WhipDamage(player);
                    if (timer <= 0f) { HideWhip(); state = State.Swim; timer = Random.Range(1f, 1.6f); }
                    break;
                case State.Burrowed:
                    pos = Vector2.Lerp(pos, burrowSpot, 1f - Mathf.Exp(-3f * dt));
                    if (timer <= 0f) EndArrhythmia();
                    break;
            }
            transform.position = new Vector3(pos.x, pos.y, 0f);
            if (!Breathing) { HideBeam(); SetMouthGlow(0f, Mouth(pos)); }
            if (state != State.PulseCharge) SetKinetoGlow(phaseTwo ? 0.35f + Mathf.Sin(Time.time * 6f) * 0.15f : 0f);   // en fase 2 late
            if (state != State.WhipAim && state != State.Whip) HideWhip();
            Animate();
            UpdateFloorGlow();
            if (state != State.Burrowed) TryContact(player);
        }

        /// <summary>El cuerpo ondula como una serpiente (la membrana ondulante) y mira hacia donde nada.</summary>
        private void Animate()
        {
            if (visual == null) return;
            // El dragón (figura y dibujo) mira a la derecha: vuela con la cabeza por delante para escupir fuego.
            visual.localScale = new Vector3(facing, 1f, 1f);
            if (poses != null) poses.SetAngry(arrhythmia || Angry);
            for (int i = 0; i < segments.Count; i++)
            {
                Vector3 p = segments[i].localPosition;
                p.y = Mathf.Sin(t * 9f - i * 0.8f) * 0.28f;
                segments[i].localPosition = p;
            }
        }

        private void UpdateFloorGlow()
        {
            if (floorGlow.Count == 0) return;
            float a = 0f;
            if (arrhythmia && Heartbeat.Current != null)
            {
                float left = Heartbeat.Current.SecondsToNextBeat;
                a = left < 0.4f ? (1f - left / 0.4f) * 0.75f : 0f;
            }
            foreach (SpriteRenderer r in floorGlow)
            {
                if (r == null) continue;
                Color c = r.color;
                c.a = Mathf.MoveTowards(c.a, a, Time.deltaTime * 6f);
                r.color = c;
            }
        }

        private void OnBeat(int count)
        {
            if (!arrhythmia || dead) return;
            // ¡Toque! en el piso con cada latido desordenado.
            foreach (SpriteRenderer r in floorGlow) if (r != null) { Color c = r.color; c.a = 1f; r.color = c; }
            BossSfx.At(Bank, "Toque", new Vector2(PlayerController.Current != null ? PlayerController.Current.Position.x : transform.position.x, floorY), 0.7f);
            PlayerController player = PlayerController.Current;
            if (player == null || !player.Health.IsAlive || shockCooldown > 0f) return;
            if (player.Motor.IsGrounded && player.Position.y < floorY + 0.6f)
            {
                shockCooldown = 0.4f;
                DamageInfo info = DamageInfo.Create(shockDamage, DamageKind.Environment, Team.Neutral, player.Position);
                info.blockable = false;
                player.Health.ApplyDamage(info);
            }
        }

        private void StartArrhythmia()
        {
            arrhythmia = true;
            state = State.Burrowed;
            sfx.CancelAll();   // si estaba tomando aire o cargando, se corta
            sfx.Play("SeEntierra");
            DialogueEvents.Raise(health, "arritmia");
            timer = arrhythmiaTime;
            arrhythmiaTimer = arrhythmiaEvery;
            health.Shelled = true;
            burrowSpot = new Vector2(Random.value < 0.5f ? WalkableArea.MinX + 1f : WalkableArea.MaxX - 1f, floorY + 7.5f);
            if (Heartbeat.Current != null) Heartbeat.Current.Irregular = 1f;
            SpeedBanner.Show("¡ARRITMIA!", new Color(1f, 0.9f, 0.4f), 1.4f);
            if (!toldArrhythmia)
            {
                toldArrhythmia = true;
                GameplayEvents.RaiseMessage("¡ARRITMIA! Se metió a una célula del músculo del corazón (ahí el parásito de verdad se vuelve AMASTIGOTE y se multiplica) y el corazón late DESORDENADO. El piso da TOQUE en cada latido: " +
                    "cuando BRILLE, ¡SALTA! (o súbete a las cuerdas).");
            }
        }

        private void EndArrhythmia()
        {
            arrhythmia = false;
            state = State.Swim;
            timer = 1.2f;
            sfx.Play("Ruge", 0.9f, 1.08f);
            health.Shelled = false;
            if (Heartbeat.Current != null) Heartbeat.Current.Irregular = 0f;
        }

        private bool Breathing => state == State.BreathRise || state == State.BreathCharge || state == State.Breath;

        private Vector2 Mouth(Vector2 pos) => pos + new Vector2(mouthOffset.x * facing, mouthOffset.y);

        /// <summary>Elige ataque: embestida, bolas de fuego o llamarada (esta no más de una vez cada 6 s).</summary>
        private void ChooseAttack()
        {
            PlayerController pl = PlayerController.Current;
            bool near = pl != null && Mathf.Abs(pl.Position.x - transform.position.x) < 7f;
            if (near && Random.value < 0.4f) { StartWhip(); return; }
            if (pulseCooldown <= 0f && Random.value < 0.3f) { StartPulse(); return; }
            float r = Random.value;
            bool canBreath = breathCooldown <= 0f;
            if (canBreath && r < 0.3f) { StartBreath(); return; }
            if (r < (canBreath ? 0.65f : 0.5f)) { state = State.Aim; timer = 0.7f; sfx.Charge("CargaEmbestida", timer); if (poses != null) poses.Show(BossPoses.Pose.Attack, 1.4f); return; }
            state = State.Fireballs;
            fireballsLeft = Angry ? 5 : 3;
            timer = 0.45f;
            sfx.Charge("CargaFuego", timer, 0.9f);
            if (poses != null) poses.Show(BossPoses.Pose.Attack, 0.45f + fireballsLeft * 0.25f);
            if (!toldFireballs)
            {
                toldFireballs = true;
                GameplayEvents.RaiseMessage("¡BOLAS DE LLAMA AZUL! Caen donde estabas y dejan el piso ardiendo un rato: ¡muévete o cúbrete con el escudo!");
            }
        }

        private void ShootFireball(PlayerController player)
        {
            Vector2 from = Mouth(transform.position);
            // Apunta adelantándose un poco a donde vas; las últimas caen más lejos para cerrarte el paso.
            Vector2 target = new Vector2(player.Position.x + player.Motor.Velocity.x * 0.35f + Random.Range(-1.2f, 1.2f), floorY);
            target.x = Mathf.Clamp(target.x, WalkableArea.MinX + 0.5f, WalkableArea.MaxX - 0.5f);
            DragonFireball.Launch(from, target, Random.Range(0.95f, 1.2f), floorY, fireballDamage, Angry, Bank);
            ParticleFX.Fire(from, 6);
            sfx.Play("EscupeFuego", from, 0.85f);
        }

        /// <summary>Fase 2: el cuerpo se oscurece a violeta (el núcleo y el cinetoplasto "arden") y todo va más fuerte.</summary>
        private void StartPhaseTwo()
        {
            phaseTwo = true;
            sfx.Play("Enfurece");
            DialogueEvents.Raise(health, "final");
            SpriteRenderer art = poses != null ? poses.Target : null;
            if (art != null)
            {
                art.color = new Color(0.78f, 0.68f, 1f);
                health.SetFlashRenderers(art);   // que el parpadeo de daño regrese a este color
            }
            ParticleFX.Explosion(transform.position, new Color(0.6f, 0.4f, 1f));
            ScreenFeedback.Blast(0.6f);
            SpeedBanner.Show("¡FASE 2!", new Color(0.75f, 0.55f, 1f), 1.4f);
            GameplayEvents.RaiseMessage("¡CRUZI se enfurece! Su llamarada ahora es BLANCA y barre de ida y vuelta. ¡No te quedes en el piso!");
        }

        private Vector2 Kinetoplast(Vector2 pos) => pos + new Vector2(kinetoplastOffset.x * facing, kinetoplastOffset.y);

        private void SetKinetoGlow(float amount)
        {
            if (kinetoGlow == null) return;
            kinetoGlow.transform.localPosition = new Vector3(kinetoplastOffset.x * facing, kinetoplastOffset.y, 0f);
            kinetoGlow.transform.localScale = Vector3.one * (0.8f + amount * 1.6f);
            Color c = kinetoGlow.color; c.a = Mathf.Clamp01(amount) * 0.95f; kinetoGlow.color = c;
        }

        private void StartPulse()
        {
            state = State.PulseCharge;
            timer = 0.8f;
            sfx.Charge("CargaPulso", timer);
            pulsesLeft = phaseTwo ? 2 : 1;
            pulseCooldown = 7f;
            if (!toldPulse)
            {
                toldPulse = true;
                GameplayEvents.RaiseMessage("¡PULSO! Cuando su punto MORADO (el cinetoplasto, donde guarda su ADN) brille, suelta ondas por el piso: ¡SALTA!");
            }
        }

        private void StartWhip()
        {
            state = State.WhipAim;
            timer = phaseTwo ? 0.45f : 0.6f;
            sfx.Charge("CargaLatigo", timer, 0.8f);
            if (!toldWhip)
            {
                toldWhip = true;
                GameplayEvents.RaiseMessage("¡LÁTIGO! Con el FLAGELO (lo que usa para nadar) apunta una línea y latiguea: ¡quítate de la línea!");
            }
        }

        private Vector2 WhipEnd(Vector2 pos, PlayerController player)
        {
            Vector2 from = Mouth(pos) + Vector2.up * 0.6f;
            Vector2 to = player.Position + Vector2.up * 0.7f;
            Vector2 d = to - from;
            float len = Mathf.Clamp(d.magnitude + 1.5f, 3f, 9f);
            return from + d.normalized * len;
        }

        private void DrawWhip(float alpha, float size)
        {
            for (int i = 0; i < whip.Count; i++)
            {
                SpriteRenderer r = whip[i];
                if (r == null) continue;
                float k = (i + 1f) / whip.Count;
                Vector2 p = Vector2.Lerp(whipFrom, whipTo, k);
                r.transform.position = new Vector3(p.x, p.y, 0f);
                r.transform.localScale = Vector3.one * size * (1.2f - k * 0.5f);
                Color c = Color.Lerp(new Color(0.95f, 0.85f, 1f), Violet, k); c.a = alpha;
                r.color = c;
            }
        }

        private void HideWhip()
        {
            foreach (SpriteRenderer r in whip)
            {
                if (r == null || r.color.a <= 0f) continue;
                Color c = r.color; c.a = 0f; r.color = c;
            }
        }

        private void WhipDamage(PlayerController player)
        {
            if (whipHit || player == null || !player.Health.IsAlive) return;
            Hurtbox box = player.GetComponent<Hurtbox>();
            if (box == null || !box.IsAlive) return;
            for (int i = 0; i <= 10; i++)
            {
                Vector2 p = Vector2.Lerp(whipFrom, whipTo, i / 10f);
                if (!box.OverlapsCircle(p, 0.4f)) continue;
                DamageInfo info = DamageInfo.Create(whipDamage, DamageKind.Melee, Team.Enemy, p);
                info.knockback = 7f;
                if (box.Damageable.ApplyDamage(info).outcome == HitOutcome.Damaged) sfx.Play("Golpea", p);
                whipHit = true;
                ParticleFX.Play(ParticleFX.Kind.Hit, p, Violet, 10);
                return;
            }
        }

        private void StartBreath()
        {
            state = State.BreathRise;
            timer = 1.6f;
            sfx.Play("Aletea", 0.8f);
            DialogueEvents.Raise(health, "llamarada");
            sweepsLeft = Angry ? 2 : 1;
            breathCooldown = 6f + breathSweepTime * sweepsLeft;
            // Empieza en el lado más cercano y barre hacia el otro.
            bool fromLeft = transform.position.x < (WalkableArea.MinX + WalkableArea.MaxX) * 0.5f;
            float near = fromLeft ? WalkableArea.MinX + 3.5f : WalkableArea.MaxX - 3.5f;
            float far = fromLeft ? WalkableArea.MaxX - 0.8f : WalkableArea.MinX + 0.8f;
            breathFrom = near; breathTo = far;
            if (!toldBreath)
            {
                toldBreath = true;
                GameplayEvents.RaiseMessage("¡LLAMARADA AZUL! Va a barrer el piso con sus llamas: cuando el chorro llegue a ti, ¡SALTA sobre él!");
            }
            SpeedBanner.Show("¡LLAMARADA!", new Color(0.4f, 0.8f, 1f), 1.2f);
        }

        private void EndBreath()
        {
            state = State.Swim;
            timer = Random.Range(1.2f, 1.8f);
            HideBeam();
            if (poses != null) poses.HoldIntro = false;
        }

        private void SetMouthGlow(float amount, Vector2 at)
        {
            if (mouthGlow == null) return;
            mouthGlow.transform.position = new Vector3(at.x, at.y, 0f);
            float flicker = amount > 0f ? 0.85f + Mathf.Sin(Time.time * 30f) * 0.15f : 0f;
            mouthGlow.transform.localScale = Vector3.one * (1.2f + amount * 1.4f) * flicker;
            Color c = mouthGlow.color; c.a = Mathf.Clamp01(amount) * 0.9f; mouthGlow.color = c;
        }

        /// <summary>El chorro de fuego: manchas de luz del hocico al piso que crecen hacia abajo, más partículas.</summary>
        private void DrawBeam(Vector2 mouth, Vector2 hit)
        {
            for (int i = 0; i < beam.Count; i++)
            {
                SpriteRenderer r = beam[i];
                if (r == null) continue;
                float k = (i + 0.5f) / beam.Count;
                Vector2 p = Vector2.Lerp(mouth, hit, k) + Random.insideUnitCircle * 0.12f;
                r.transform.position = new Vector3(p.x, p.y, 0f);
                float size = Mathf.Lerp(0.9f, 2.4f, k) * (0.85f + Mathf.Sin(Time.time * 35f + i) * 0.15f);
                r.transform.localScale = new Vector3(size, size, 1f);
                r.color = Color.Lerp(new Color(0.9f, 0.98f, 1f, 0.95f), phaseTwo ? new Color(0.55f, 0.95f, 1f, 0.9f) : new Color(0.2f, 0.5f, 1f, 0.85f), k);
            }
            breathEmit -= Time.deltaTime;
            if (breathEmit <= 0f)
            {
                breathEmit = 0.03f;
                ParticleFX.Fire(hit + new Vector2(Random.Range(-0.8f, 0.8f), 0.2f), 3);
                ParticleFX.Fire(Vector2.Lerp(mouth, hit, Random.value), 1);
            }
        }

        private void HideBeam()
        {
            foreach (SpriteRenderer r in beam)
            {
                if (r == null || r.color.a <= 0f) continue;
                Color c = r.color; c.a = 0f; r.color = c;
            }
        }

        private void BreathDamage(PlayerController player, float hitX)
        {
            breathTick -= Time.deltaTime;
            if (player == null || !player.Health.IsAlive || breathTick > 0f) return;
            Hurtbox box = player.GetComponent<Hurtbox>();
            var zone = new Rect(hitX - 1.1f, floorY, 2.2f, 2.4f);
            if (box == null || !box.IsAlive || !box.OverlapsRect(zone)) return;
            DamageInfo info = DamageInfo.Create(breathDamage, DamageKind.Projectile, Team.Enemy, new Vector2(hitX, floorY + 1f));
            info.knockback = 6f;
            if (box.Damageable.ApplyDamage(info).outcome == HitOutcome.Damaged) sfx.Play("Quema", box.Center);
            breathTick = 0.4f;
        }

        private void TryContact(PlayerController player)
        {
            if (player == null || contactCooldown > 0f) return;
            Hurtbox box = player.GetComponent<Hurtbox>();
            if (box == null || !box.IsAlive || !box.OverlapsCircle(transform.position, 1.1f)) return;
            DamageInfo info = DamageInfo.Create(contactDamage, DamageKind.Contact, Team.Enemy, transform.position);
            info.knockback = 7f;
            if (box.Damageable.ApplyDamage(info).outcome == HitOutcome.Damaged) sfx.Play("Golpea", box.Center);
            contactCooldown = 1f;
        }

        private void OnDied(EnemyHealth _)
        {
            dead = true;
            state = State.Dead;
            if (poses != null)
            {
                poses.HoldIntro = false;
                poses.Show(BossPoses.Pose.Defeated);
                health.DeathAnimTime = poses.DefeatedDuration;   // deja ver cómo se desintegra
            }
            HideWhip();
            SetKinetoGlow(0f);
            if (Heartbeat.Current != null) Heartbeat.Current.Irregular = 0f;
            foreach (SpriteRenderer r in floorGlow) if (r != null) Destroy(r.gameObject);
            foreach (SpriteRenderer r in beam) if (r != null) Destroy(r.gameObject);
            if (mouthGlow != null) mouthGlow.enabled = false;
            ParticleFX.Explosion(transform.position, new Color(0.35f, 0.75f, 1f));
            GameplayEvents.RaiseBossEnded();
            GameplayEvents.RaiseMessage("¡El dragón T. cruzi cayó y la inflamación se apaga: el corazón vuelve a su ritmo! El Chagas se previene sellando las grietas de la casa " +
                "(ahí se esconde la chinche) y usando pabellón. Se trata con medicinas que receta un médico.");
        }
    }
}
