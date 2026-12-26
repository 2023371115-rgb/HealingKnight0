using System.Collections.Generic;
using HealingKnight.Core.Damage;
using HealingKnight.Gameplay.Audio;
using HealingKnight.Gameplay.CameraSystem;
using HealingKnight.Gameplay.Combat;
using HealingKnight.Gameplay.Level;
using HealingKnight.Gameplay.Movement;
using HealingKnight.Gameplay.Player;
using UnityEngine;
using HealingKnight.Gameplay.Dialogue;

namespace HealingKnight.Gameplay.Enemies
{
    /// <summary>
    /// PERSECUCIÓN de la lombriz (Ascaris) en el íleon: la lombriz va escarbando bajo el piso hacia la válvula ileocecal
    /// (la puerta al intestino grueso). Sale del piso en un brinco (como delfín): ahí es cuando le puedes pegar.
    /// Antes de salir se ve el montículo temblando: si estás encima, te pega al salir.
    /// La pantalla se CIERRA alrededor del punto donde está (no puedes adelantarte). Sale una y otra vez en ese punto
    /// hasta que le bajas un pedazo de vida; entonces huye al siguiente punto y la pantalla avanza con ella.
    /// En el último (la válvula) se escapa. No se muere aquí: la pelea final es en el intestino grueso.
    /// Si mueres, lo que le bajaste se queda: retomas desde el punto en que ibas.
    /// Este objeto es la CABEZA (tiene la vida y el Hurtbox); el cuerpo y el montículo se sueltan al empezar.
    /// </summary>
    [RequireComponent(typeof(EnemyHealth))]
    public class WormChase : MonoBehaviour, IBossPortrait
    {
        /// <summary>Cara para la barra de vida y los diálogos (con el arte nuevo).</summary>
        public Sprite Portrait => v2 ? WormArt.One("Retrato") : null;
        [SerializeField] private string bossName = "Lombriz";
        [SerializeField] private float startX = 160f;
        [Tooltip("Lugares (X) donde puede salir; el último es la válvula ileocecal, por donde se escapa.")]
        [SerializeField] private float[] emergePoints = { 164f, 169f, 174f, 179f };
        [SerializeField] private float emergeHeight = 4.8f;
        [SerializeField] private float emergeLength = 5.4f;
        [SerializeField] private float emergeTime = 2.1f;
        [SerializeField] private float warnTime = 0.85f;
        [SerializeField] private float buriedTime = 0.7f;
        [SerializeField] private float contactDamage = 14f;
        [Tooltip("No baja de esta vida aquí (0.4 = 40 %): la pelea final es en el intestino grueso.")]
        [SerializeField, Range(0f, 1f)] private float healthFloor = 0.7f;

        [Header("Tamaño y ataques")]
        [Tooltip("Qué tan grande es (cabeza, cuerpo, montículo y golpe).")]
        [SerializeField] private float sizeScale = 1.35f;
        [Tooltip("En lo alto del brinco escupe ácido hacia ti (gotas).")]
        [SerializeField] private int acidDrops = 3;
        [SerializeField] private float acidDamage = 12f;
        [Tooltip("Probabilidad de que, bajo tierra, asome la cola y te dispare taladros.")]
        [SerializeField, Range(0f, 1f)] private float drillChance = 0.55f;
        [SerializeField] private int drills = 3;
        [SerializeField] private float drillDamage = 10f;

        [Header("Arte nuevo (LombrizFinalV2)")]
        [Tooltip("Giro fijo de la cabeza nueva: el dibujo trae el cuello hacia abajo-atrás.")]
        [SerializeField] private float headTilt = -30f;
        private bool v2;
        private Sprite[] v2Idle, v2Acid, v2Tired, v2Charge;
        private float acidAnim;
        private bool cracking;   // la grieta animada hace el aviso (sin montículo)
        [SerializeField, TextArea] private string startMessage = "¡La lombriz huye hacia el intestino grueso! Pégale cada vez que salga del piso.";
        [SerializeField, TextArea] private string escapeMessage = "Se escapó por la válvula ileocecal... Te espera en el intestino grueso.";

        [SerializeField] private Transform bodyRoot;          // los pedazos del cuerpo (se sueltan al empezar)
        [SerializeField] private SpriteRenderer mound;         // montículo de tierra/tejido que tiembla
        [SerializeField] private SpriteRenderer[] headRenderers;

        [Header("Dibujo de la cabeza (opcional)")]
        [SerializeField] private SpriteRenderer headArt;
        [SerializeField] private Sprite headOut;
        [SerializeField] private Sprite headRoar;
        [SerializeField] private Sprite headHurt;
        [Tooltip("Cuánto se inclina la cabeza siguiendo el arco (grados máximos). El dibujo trae el cuerpo doblado.")]
        [SerializeField] private float maxTilt = 90f;
        [Tooltip("Distancia de la cara al primer anillo (el dibujo de la cabeza ya trae un pedazo de cuerpo).")]
        [SerializeField] private float bodyStart = 0.75f;
        [SerializeField] private float ringGap = 0.55f;

        [Header("Pantalla cerrada")]
        [SerializeField] private float lockBehind = 15f;
        [SerializeField] private float lockAhead = 5f;
        [SerializeField, TextArea] private string fleeMessage = "¡Se mete más adelante! Síguela.";

        private enum State { Waiting, Warn, Emerge, Buried, Escaped }
        private State state = State.Waiting;
        private BossSfx sfx;
        private EnemyHealth health;
        private Hurtbox hurtbox;
        private Transform[] segs;
        private SpriteRenderer[] segRenderers;
        private readonly List<Vector2> trail = new List<Vector2>();
        private float floorY, timer, centerX, contactCooldown;
        private bool lastEmergence, started, spat;
        private int pointIndex;
        private float hurtTimer;

        private void Awake()
        {
            health = GetComponent<EnemyHealth>();
            hurtbox = GetComponent<Hurtbox>();
            sfx = BossSfx.For(this, LombrizBoss.Bank);
        }

        private void OnEnable()
        {
            health.Hit += OnHit;
            GameplayEvents.PlayerDefeated += OnPlayerDefeated;
        }

        private void OnDestroy() => LevelManager.Unblock(this);

        private void OnDisable()
        {
            health.Hit -= OnHit;
            GameplayEvents.PlayerDefeated -= OnPlayerDefeated;
        }

        /// <summary>Moriste: se esconde y suelta la pantalla; al regresar empieza otra vez desde el punto en que iban.</summary>
        private void OnPlayerDefeated()
        {
            if (state == State.Escaped || state == State.Waiting) return;
            state = State.Waiting;
            Hide();
            WalkableArea.Unlock();
        }
        private void OnHit(DamageInfo info, HitResult result) => hurtTimer = 0.3f;

        public void Configure(float fromX, float[] points)
        {
            startX = fromX;
            emergePoints = points;
        }

        private void Start()
        {
            floorY = transform.position.y;
            health.HealthFloor01 = healthFloor;
            // Más grande: el cuerpo y el montículo son hijos, así que crecen con ella.
            transform.localScale *= sizeScale;
            bodyStart *= sizeScale;
            ringGap *= sizeScale;
            if (hurtbox != null)
            {
                Rect box = hurtbox.WorldRect;
                hurtbox.SetBox((box.center - (Vector2)transform.position) * sizeScale, box.size * sizeScale);
            }
            // El nivel no se termina hasta que la lombriz huya (aunque llegues a la salida).
            LevelManager.Block(this);
            if (bodyRoot != null)
            {
                bodyRoot.SetParent(transform.parent, true);
                segs = new Transform[bodyRoot.childCount];
                segRenderers = new SpriteRenderer[segs.Length];
                for (int i = 0; i < segs.Length; i++)
                {
                    segs[i] = bodyRoot.GetChild(i);
                    segRenderers[i] = segs[i].GetComponentInChildren<SpriteRenderer>();
                }
            }
            if (mound != null) mound.transform.SetParent(transform.parent, true);
            LoadV2();
            Hide();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (contactCooldown > 0f) contactCooldown -= dt;
            PlayerController player = PlayerController.Current;
            bool alive = player != null && player.Health != null && player.Health.IsAlive;

            switch (state)
            {
                case State.Waiting:
                    if (!alive || player.Position.x < startX) return;
                    if (!started)
                    {
                        started = true;
                        GameplayEvents.RaiseBossStarted(bossName, health);
                        GameplayEvents.RaiseMessage(startMessage);
                        sfx.Play("Entra", player.Position);   // (ella está bajo tierra, quizá fuera de la pantalla)
                    }
                    pointIndex = ProgressIndex();
                    LockScreen();
                    StartWarn();
                    break;

                case State.Warn:
                    timer -= dt;
                    if (mound != null && !cracking)
                    {
                        mound.enabled = true;
                        mound.transform.position = new Vector3(centerX + Mathf.Sin(Time.time * 45f) * 0.08f, floorY, 0f);
                    }
                    if (timer <= 0f)
                    {
                        state = State.Emerge;
                        timer = 0f;
                        spat = false;
                        acidAnim = 0f;
                        trail.Clear();
                        sfx.Play("Salta", new Vector2(centerX, floorY));
                        Shake(0.15f, 0.3f);
                        WormArt.Burst(new Vector2(centerX - emergeLength * 0.5f, floorY), 2.2f * sizeScale);
                    }
                    break;

                case State.Emerge:
                {
                    timer += dt / emergeTime;
                    float u = timer;   // pasa de 1: la cabeza sigue bajando y el cuerpo la sigue bajo el piso
                    // Arco de delfín: sale por la izquierda del montículo y se vuelve a meter por la derecha.
                    float x = centerX - emergeLength * 0.5f + emergeLength * u;
                    float y = Mathf.Max(floorY - 3f, floorY - 0.8f + 4f * (emergeHeight + 0.8f) * u * (1f - u));
                    Vector2 before = transform.position;
                    transform.position = new Vector2(x, y);
                    Vector2 dir = (Vector2)transform.position - before;
                    if (dir.sqrMagnitude > 1e-6f)
                    {
                        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
                        if (headArt != null) angle = Mathf.Clamp(angle, -maxTilt, maxTilt);
                        transform.rotation = Quaternion.Euler(0f, 0f, angle);
                    }
                    if (headArt != null)
                    {
                        hurtTimer -= dt;
                        Sprite face;
                        if (v2)
                        {
                            // Herida: entrecierra los ojos. Escupiendo: su animación de ácido. Saliendo: ruge con la boca abierta.
                            if (hurtTimer > 0f) face = WormArt.At(v2Tired, 0.55f);
                            else if (acidAnim > 0f) face = WormArt.At(v2Acid, 1f - acidAnim / 0.9f);
                            else if (u < 0.5f) face = v2Charge != null
                                ? WormArt.Loop(v2Charge, 0f, 1f, 10f * v2Charge.Length / 6f, Time.time)
                                : WormArt.Loop(v2Idle, 0.34f, 0.84f, 10f * v2Idle.Length / 6f, Time.time);
                            else face = WormArt.At(v2Idle, 0.95f);
                        }
                        else face = hurtTimer > 0f && headHurt != null ? headHurt : (u < 0.45f && headRoar != null ? headRoar : headOut);
                        if (face != null && headArt.sprite != face) headArt.sprite = face;
                    }
                    if (mound != null && u > 0.15f) mound.enabled = false;
                    // Subiendo, se le inflan los cachetes; en lo alto del brinco te escupe ácido (cuando abre la boca).
                    if (!spat && acidAnim <= 0f && u >= 0.25f && alive && acidDrops > 0) acidAnim = 0.9f;
                    if (acidAnim > 0f)
                    {
                        acidAnim -= dt;
                        if (!spat && acidAnim <= 0.45f)
                        {
                            spat = true;
                            if (alive) WormShot.SpitAt(transform.position, acidDrops, acidDamage, floorY);
                        }
                    }
                    trail.Insert(0, transform.position);
                    if (trail.Count > 240) trail.RemoveAt(trail.Count - 1);
                    LayoutBody();
                    bool exposed = transform.position.y > floorY - 0.1f;
                    SetHeadVisible(exposed);
                    if (alive && exposed) TryContact(player);
                    if (u >= 1f && BodyUnderground())
                    {
                        sfx.Play("Entierra", new Vector2(transform.position.x, floorY), 0.85f);
                        WormArt.Pop("Hoyo", new Vector2(centerX + emergeLength * 0.5f, floorY - 0.15f), 2f * sizeScale, 2f, 15);
                        if (lastEmergence && ReachedTarget()) Escape();
                        else
                        {
                            state = State.Buried;
                            timer = buriedTime;
                            Hide();
                            // Bajo tierra: a veces asoma la cola cerca de ti y te dispara taladros.
                            if (alive && drills > 0 && Random.value < drillChance)
                            {
                                float side = Random.value < 0.5f ? -1f : 1f;
                                float drillX = Mathf.Clamp(player.Position.x + side * Random.Range(2.5f, 4f), WalkableArea.MinX + 1f, WalkableArea.MaxX - 1f);
                                WormShot.TailVolley(drillX, floorY, drills, drillDamage);
                                timer += 1.1f;
                            }
                        }
                    }
                    break;
                }

                case State.Buried:
                    timer -= dt;
                    if (timer <= 0f && alive) NextEmergence();
                    break;
            }
        }

        /// <summary>Si está el arte nuevo de la Gran Lombriz, lo usa: cabeza animada, anillos y cola (mismo tamaño que antes).</summary>
        private void LoadV2()
        {
            v2Idle = WormArt.Frames("Cabeza_Idle");
            v2Acid = WormArt.Frames("Cabeza_Acido");
            v2Tired = WormArt.Frames("Cabeza_Agotada");
            v2Charge = WormArt.Frames("Cabeza_Embestida");   // opcional
            Sprite[] tail = WormArt.Frames("Cola");
            Sprite ring = WormArt.One("Cuerpo_Normal");
            Sprite crackedMound = WormArt.One("Monticulo_Agrietado");
            if (headArt == null || headArt.sprite == null || v2Idle == null || v2Acid == null || v2Tired == null || tail == null || ring == null) return;

            // Cabeza: el dibujo nuevo trae cuello, así que se hace un poco más grande que la bola de antes.
            float oldWidth = headArt.sprite.bounds.size.x;
            headArt.sprite = v2Idle[0];
            float k = oldWidth * 1.45f / v2Idle[0].bounds.size.x;
            headArt.transform.localScale = new Vector3(k, k, 1f);
            Quaternion tilt = Quaternion.Euler(0f, 0f, headTilt);
            headArt.transform.localRotation = tilt;
            float w = v2Idle[0].bounds.size.x * k;
            headArt.transform.localPosition = tilt * new Vector3(w * 0.22f, w * 0.16f, 0f);
            headArt.color = Color.white;

            if (segRenderers != null)
                for (int i = 0; i < segRenderers.Length; i++)
                {
                    SpriteRenderer sr = segRenderers[i];
                    if (sr == null || sr.sprite == null) continue;
                    bool isTail = i == segRenderers.Length - 1;
                    Sprite art = isTail ? tail[0] : ring;
                    float oldHeight = sr.sprite.bounds.size.y * sr.transform.localScale.y;
                    sr.sprite = art;
                    sr.color = Color.white;
                    float s = oldHeight * (isTail ? 1.4f : 1.15f) / art.bounds.size.y;
                    sr.transform.localScale = new Vector3(s, s, 1f);
                }
            if (mound != null && mound.sprite != null && crackedMound != null)
            {
                float m = mound.sprite.bounds.size.x * mound.transform.localScale.x / crackedMound.bounds.size.x;
                mound.sprite = crackedMound;
                mound.transform.localScale = new Vector3(m, m, 1f);
            }
            v2 = true;
        }

        private int Points => emergePoints != null ? emergePoints.Length : 0;

        /// <summary>Vida a la que tiene que bajar para huir del punto 'index' (el último es el límite de vida).</summary>
        private float TargetHealth(int index) => 1f - (1f - healthFloor) * (index + 1) / Mathf.Max(1, Points);

        private bool ReachedTarget() => health.Health01 <= TargetHealth(pointIndex) + 0.001f;

        /// <summary>En qué punto va, según cuánta vida le has bajado (por si moriste y regresas).</summary>
        private int ProgressIndex()
        {
            for (int i = 0; i < Points; i++)
                if (health.Health01 > TargetHealth(i) + 0.001f) return i;
            return Mathf.Max(0, Points - 1);
        }

        private void LockScreen()
        {
            if (Points == 0) return;
            float x = emergePoints[pointIndex];
            WalkableArea.Lock(Mathf.Max(startX - 2f, x - lockBehind), x + lockAhead);
        }

        /// <summary>Si ya le bajaste suficiente, huye al siguiente punto; si no, vuelve a salir en el mismo.</summary>
        private void NextEmergence()
        {
            PlayerController player = PlayerController.Current;
            if (Points == 0) { Escape(); return; }
            if (ReachedTarget() && pointIndex < Points - 1)
            {
                DialogueEvents.Raise(health, "persecucion", new Vector2(centerX, floorY + 2.6f));
                pointIndex++;
                LockScreen();
                if (!string.IsNullOrEmpty(fleeMessage)) GameplayEvents.RaiseMessage(fleeMessage);
                sfx.Play("Huye", player != null ? player.Position : (Vector2)transform.position);
            }
            StartWarn();
        }

        private void StartWarn()
        {
            if (Points == 0) { Escape(); return; }
            centerX = emergePoints[pointIndex];
            lastEmergence = pointIndex == Points - 1;
            state = State.Warn;
            timer = warnTime;
            // El piso se agrieta donde va a salir (si hay cuadros de la grieta).
            cracking = WormArt.Crack(new Vector2(centerX - emergeLength * 0.5f + 0.6f, floorY), 2.1f * sizeScale, warnTime, warnTime + 1.2f);
            transform.position = new Vector3(centerX, transform.position.y, 0f);   // (bajo tierra) para que el crujido suene ahí
            sfx.Charge("Tiembla", warnTime);
        }

        private void LayoutBody()
        {
            if (segs == null) return;
            float gap = ringGap;
            int t = 0;
            float travelled = 0f;
            for (int i = 0; i < segs.Length; i++)
            {
                float want = bodyStart + gap * i;
                // Camina por la estela de la cabeza hasta la distancia de este pedazo.
                while (t + 1 < trail.Count && travelled + Vector2.Distance(trail[t], trail[t + 1]) < want)
                {
                    travelled += Vector2.Distance(trail[t], trail[t + 1]);
                    t++;
                }
                Vector2 p = trail.Count > 0 ? trail[Mathf.Min(t, trail.Count - 1)] : (Vector2)transform.position;
                if (t + 1 >= trail.Count) p = new Vector2(centerX - emergeLength * 0.5f, floorY - 1f);   // aún no sale este pedazo
                Vector2 ahead = i == 0 ? (Vector2)transform.position : (Vector2)segs[i - 1].position;
                Vector2 d = ahead - p;
                segs[i].position = p;
                if (d.sqrMagnitude > 1e-5f)
                {
                    float angle = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
                    segs[i].rotation = Quaternion.Euler(0f, 0f, angle);
                    if (v2 && segRenderers[i] != null) segRenderers[i].flipY = Mathf.Abs(angle) > 90f;   // panza abajo
                }
                if (segRenderers[i] != null) segRenderers[i].enabled = p.y > floorY - 0.15f;
            }
        }

        private bool BodyUnderground()
        {
            if (segs == null || segs.Length == 0) return true;
            return (trail.Count > 30 && segs[segs.Length - 1].position.y < floorY - 0.15f) || timer > 3f;
        }

        private void TryContact(PlayerController player)
        {
            if (contactCooldown > 0f) return;
            Hurtbox box = player.GetComponent<Hurtbox>();
            if (box == null || !box.IsAlive || !box.OverlapsCircle(transform.position, 0.65f * sizeScale)) return;
            DamageInfo info = DamageInfo.Create(contactDamage, DamageKind.Contact, Team.Enemy, transform.position);
            info.knockback = 8f;
            if (box.Damageable.ApplyDamage(info).outcome == HitOutcome.Damaged) sfx.Play("Golpea", box.Center);
            contactCooldown = 1f;
        }

        private void Escape()
        {
            state = State.Escaped;
            Hide();
            WalkableArea.Unlock();
            LevelManager.Unblock(this);
            GameplayEvents.RaiseBossEnded();
            if (!string.IsNullOrEmpty(escapeMessage)) GameplayEvents.RaiseMessage(escapeMessage);
            DialogueEvents.Raise(health, "escapa", new Vector2(centerX, floorY + 2.6f));
            sfx.Play("Huye", new Vector2(centerX, floorY));
            Shake(0.2f, 0.5f);
        }

        private void Hide()
        {
            SetHeadVisible(false);
            if (segRenderers != null) foreach (SpriteRenderer r in segRenderers) if (r != null) r.enabled = false;
            if (mound != null) mound.enabled = false;
            transform.position = new Vector3(transform.position.x, floorY - 2f * sizeScale, 0f);
        }

        private void SetHeadVisible(bool visible)
        {
            if (hurtbox != null && hurtbox.enabled != visible) hurtbox.enabled = visible;
            health.Invulnerable = !visible;
            if (headRenderers == null) return;
            foreach (SpriteRenderer r in headRenderers) if (r != null) r.enabled = visible;
        }

        private static void Shake(float strength, float duration)
        {
            Camera cam = Camera.main;
            if (cam != null && cam.TryGetComponent(out GameCamera gameCamera)) gameCamera.Shake(strength, duration);
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.6f, 0.5f, 0.8f);
            if (emergePoints == null) return;
            foreach (float x in emergePoints) Gizmos.DrawWireSphere(new Vector3(x, transform.position.y, 0f), 0.5f);
        }
    }
}
