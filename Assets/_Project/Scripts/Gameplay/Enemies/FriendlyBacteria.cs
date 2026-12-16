using System.Collections.Generic;
using HealingKnight.Core.Combat;
using HealingKnight.Core.Damage;
using HealingKnight.Gameplay.Audio;
using HealingKnight.Gameplay.Level;
using HealingKnight.Gameplay.Movement;
using HealingKnight.Gameplay.Player;
using UnityEngine;

namespace HealingKnight.Gameplay.Enemies
{
    /// <summary>
    /// FLORA INTESTINAL (bacterias buenas, como Lactobacillus y Bifidobacterium): viven en el colon, ayudan a digerir
    /// y no dejan espacio a las bacterias malas.
    /// RESCATE: están ATRAPADAS en burbujas de biopelícula (la baba que forman las bacterias malas como C. difficile)
    /// regadas por todo el nivel. Tócalas para LIBERARLAS. Ya libres, cuidan su zona: atacan a los enemigos que se les
    /// acercan. Si liberas a todas, la flora se recupera: te curas y todas se ponen bravas un rato.
    /// Son INMUNES: las balas las atraviesan y el linfocito aliado no las ataca (EnemyHealth.Friendly).
    /// Con el PROBIÓTICO (ProbioticPickup) se ponen bravas unos segundos y atacan con más fuerza y más lejos.
    /// Tiene EnemyHealth solo para el bestiario; no cuenta para las arenas.
    /// </summary>
    [RequireComponent(typeof(EnemyHealth))]
    public class FriendlyBacteria : MonoBehaviour
    {
        public static readonly List<FriendlyBacteria> All = new List<FriendlyBacteria>();
        private static float rallyUntil;
        private static int lastVariant = -1;
        private static bool warned;

        [SerializeField] private MedicationData killer;          // el antibiótico
        [SerializeField] private EnemyHealth replacementPrefab;   // C. difficile
        [SerializeField] private EnemyData replacementData;
        [SerializeField] private float wander = 1.1f;
        [Tooltip("Distancia mínima entre bacterias buenas (se separan si se juntan).")]
        [SerializeField] private float personalSpace = 1.6f;
        [SerializeField] private float speed = 0.8f;
        [SerializeField] private float rallySpeed = 3.6f;
        [SerializeField] private float rallyRange = 8f;
        [SerializeField] private float rallyDamage = 6f;
        [SerializeField] private Transform visual;
        [Tooltip("Dibujos de distintas bacterias buenas; cada una escoge uno según dónde está (así no se ven todas iguales).")]
        [SerializeField] private SpriteRenderer body;
        [SerializeField] private Sprite[] variants;
        [SerializeField, TextArea] private string killMessage = "¡Mataste flora buena con el antibiótico! En su lugar creció C. difficile. Apunta con cuidado.";

        [Header("Rescate")]
        [Tooltip("Empieza atrapada en una burbuja de biopelícula; se libera al tocarla.")]
        [SerializeField] private bool startsTrapped = true;
        [SerializeField] private float freeRadius = 1.2f;
        [Tooltip("Ya libre, ataca a los enemigos que se acerquen a esta distancia (sin probiótico).")]
        [SerializeField] private float guardRange = 4.5f;
        [SerializeField] private float guardDamage = 4f;
        [Tooltip("Qué tan lejos de su lugar puede ir persiguiendo (para no salirse de su plataforma).")]
        [SerializeField] private float leash = 2.2f;
        [SerializeField] private float allFreedHeal = 35f;

        private bool trapped;
        private float minX, maxX;   // hasta dónde hay piso a los lados de su lugar
        private Transform bubble;

        private EnemyHealth health;
        private Vector3 home;
        private float dir = 1f, hitTimer, seed;
        private bool killedByAntibiotic;

        public static bool Rallying => Time.time < rallyUntil;

        /// <summary>¿Ya la liberaste? (las que empiezan atrapadas y ya no lo están).</summary>
        public bool IsFreed => startsTrapped && !trapped;

        /// <summary>Cuántas bacterias buenas atrapadas has liberado en el nivel (y cuántas había). Lo usa el minijefe C. difficile.</summary>
        public static int CountFreed(out int total)
        {
            int freed = 0;
            total = 0;
            foreach (FriendlyBacteria f in All)
            {
                if (f == null || !f.startsTrapped) continue;
                total++;
                if (!f.trapped) freed++;
            }
            return freed;
        }

        /// <summary>El probiótico: toda la flora ataca a los enemigos durante unos segundos.</summary>
        public static void Rally(float seconds) => rallyUntil = Mathf.Max(rallyUntil, Time.time + seconds);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            All.Clear();
            rallyUntil = 0f;
            warned = false;
            lastVariant = -1;
        }

        public void Configure(MedicationData antibiotic, EnemyHealth cdiffPrefab, EnemyData cdiffData)
        {
            killer = antibiotic;
            replacementPrefab = cdiffPrefab;
            replacementData = cdiffData;
        }

        private void Awake() => health = GetComponent<EnemyHealth>();

        private void OnEnable()
        {
            All.Add(this);
            health.Hit += OnHit;
            health.Died += OnDied;
        }

        private void OnDisable()
        {
            All.Remove(this);
            health.Hit -= OnHit;
            health.Died -= OnDied;
        }

        private void Start()
        {
            // Inmune: las balas la atraviesan (sin hurtbox) y nadie la toma por enemigo.
            health.Friendly = true;
            health.Invulnerable = true;
            if (TryGetComponent(out Combat.Hurtbox box)) box.enabled = false;
            if (startsTrapped) Trap();
            home = transform.position;
            MeasureFloor();
            seed = home.x * 1.37f;
            dir = Mathf.Sin(seed) >= 0f ? 1f : -1f;
            // Diseño al azar en cada partida, sin repetir el de la anterior (así las vecinas no salen iguales).
            if (body != null && variants != null && variants.Length > 1)
            {
                int i = Random.Range(0, variants.Length);
                if (i == lastVariant) i = (i + 1 + Random.Range(0, variants.Length - 1)) % variants.Length;
                lastVariant = i;
                if (variants[i] != null) body.sprite = variants[i];
            }
        }

        private void OnHit(DamageInfo info, HitResult result)
        {
            if (killer != null && info.medication == killer) killedByAntibiotic = true;
        }

        private void OnDied(EnemyHealth _)
        {
            All.Remove(this);
            if (!killedByAntibiotic || replacementPrefab == null) return;
            EnemyHealth bad = Instantiate(replacementPrefab, transform.position + Vector3.up * 0.3f, Quaternion.identity);
            if (replacementData != null) bad.Configure(replacementData, null);
            EnemyBrain brain = bad.GetComponent<EnemyBrain>();
            if (brain != null && replacementData != null) brain.Configure(replacementData);
            ArenaZone.Adopt(bad);
            Sfx.EffectAt("Colmena_Enjambre", transform.position, 0.6f);
            if (!warned) { warned = true; GameplayEvents.RaiseMessage(killMessage); }
        }

        /// <summary>Hasta dónde llega el piso a cada lado (en una plataforma no se sale de la orilla).</summary>
        private void MeasureFloor()
        {
            float limit = wander + leash;
            minX = home.x - limit;
            maxX = home.x + limit;
            for (float d = 0.25f; d <= limit; d += 0.25f)
                if (!Physics2D.Raycast(new Vector2(home.x - d, home.y + 0.3f), Vector2.down, 0.7f, PhysicsLayers.GroundMask)) { minX = home.x - d + 0.45f; break; }
            for (float d = 0.25f; d <= limit; d += 0.25f)
                if (!Physics2D.Raycast(new Vector2(home.x + d, home.y + 0.3f), Vector2.down, 0.7f, PhysicsLayers.GroundMask)) { maxX = home.x + d - 0.45f; break; }
            if (maxX < minX) minX = maxX = home.x;
        }

        private void Trap()
        {
            trapped = true;
            // Burbuja de biopelícula: baba verde-café translúcida con puntitos (las bacterias malas que la hicieron).
            bubble = new GameObject("Biopelícula").transform;
            bubble.SetParent(transform, false);
            bubble.localPosition = new Vector3(0f, 0.6f, 0f);
            CodeSprites.Add(bubble, CodeSprites.Circle, new Color(0.22f, 0.26f, 0.08f, 0.75f), 30, Vector2.zero, new Vector2(1.95f, 1.95f), "Borde");
            CodeSprites.Add(bubble, CodeSprites.Circle, new Color(0.5f, 0.55f, 0.2f, 0.42f), 31, Vector2.zero, new Vector2(1.8f, 1.8f), "Baba");
            CodeSprites.Add(bubble, CodeSprites.Circle, new Color(1f, 1f, 0.85f, 0.5f), 32, new Vector2(-0.45f, 0.45f), new Vector2(0.35f, 0.2f), "Brillo");
            for (int i = 0; i < 5; i++)
            {
                float a = i * 1.257f + 0.4f;
                CodeSprites.Add(bubble, CodeSprites.Capsule, new Color(0.35f, 0.22f, 0.12f, 0.8f), 32,
                    new Vector2(Mathf.Cos(a) * 0.65f, Mathf.Sin(a) * 0.65f), new Vector2(0.28f, 0.12f), "Bacteria mala");
            }
        }

        private void Free()
        {
            trapped = false;
            int trappedTotal = 0, freedTotal = 0;
            foreach (FriendlyBacteria f in All)
            {
                if (f == null || !f.startsTrapped) continue;
                trappedTotal++;
                if (!f.trapped) freedTotal++;
            }
            if (bubble != null) Destroy(bubble.gameObject);
            Vector2 at = (Vector2)transform.position + Vector2.up * 0.6f;
            Effects.ParticleFX.Heal(at);
            Sfx.EffectAt("Recoger_Capsula", at, 0.8f);
            if (freedTotal >= trappedTotal)
            {
                // ¡Todas libres! La flora se recupera.
                PlayerController player = PlayerController.Current;
                if (player != null && player.Health.IsAlive) player.Health.Heal(allFreedHeal);
                Rally(12f);
                GameplayEvents.RaiseMessage($"NODO: ¡Liberaste a toda la flora ({freedTotal}/{trappedTotal})! Tu intestino se recupera: te curas y las bacterias buenas atacan con todo.");
            }
            else if (freedTotal == 1)
                GameplayEvents.RaiseMessage($"NODO: ¡Liberaste un lactobacilo ({freedTotal}/{trappedTotal})! Ahora cuida su zona. Busca a los demás: están atrapados en la baba de las bacterias malas.");
            else GameplayEvents.RaiseMessage($"Flora liberada: {freedTotal}/{trappedTotal}");
        }

        private void Update()
        {
            if (!health.IsAlive) return;
            float dt = Time.deltaTime;
            Vector3 p = transform.position;
            if (trapped)
            {
                // Atrapada: se mece triste dentro de la burbuja hasta que la tocas.
                if (bubble != null) bubble.localScale = Vector3.one * (1f + Mathf.Sin(Time.time * 3f + seed) * 0.04f);
                if (visual != null) visual.localPosition = new Vector3(Mathf.Sin(Time.time * 2f + seed) * 0.06f, 0.05f, 0f);
                PlayerController player = PlayerController.Current;
                if (player != null && player.Health.IsAlive &&
                    Vector2.Distance(player.Position + Vector2.up * 0.5f, (Vector2)p + Vector2.up * 0.6f) < freeRadius)
                    Free();
                return;
            }
            float reach = Rallying ? rallyRange : guardRange;
            EnemyHealth target = NearestEnemy(p, reach);

            float vx;
            if (target != null)
            {
                float dx = target.transform.position.x - p.x;
                vx = Mathf.Clamp(dx * 3f, -rallySpeed, rallySpeed);
                if (!Rallying) vx *= 0.7f;
                hitTimer -= dt;
                if (Mathf.Abs(dx) < 1f && Mathf.Abs(target.transform.position.y - p.y) < 1.5f && hitTimer <= 0f)
                {
                    hitTimer = Rallying ? 0.5f : 0.7f;
                    DamageInfo info = DamageInfo.Create(Rallying ? rallyDamage : guardDamage, DamageKind.Contact, Team.Player, p);
                    info.knockback = 3f;
                    target.ApplyDamage(info);
                }
            }
            else
            {
                // Pasea despacio alrededor de su lugar (o regresa si se alejó persiguiendo).
                if (Mathf.Abs(p.x - home.x) > wander + 0.5f) dir = home.x > p.x ? 1f : -1f;
                else if (p.x > home.x + wander) dir = -1f;
                else if (p.x < home.x - wander) dir = 1f;
                vx = dir * speed;
            }
            // No se amontonan: si otra bacteria buena está muy cerca, se hace a un lado.
            foreach (FriendlyBacteria other in All)
            {
                if (other == this || other == null) continue;
                float d = p.x - other.transform.position.x;
                if (Mathf.Abs(d) < personalSpace && Mathf.Abs(other.transform.position.y - p.y) < 1f)
                {
                    float push = (d >= 0f ? 1f : -1f) * (personalSpace - Mathf.Abs(d)) * 2f;
                    vx += push;
                    if (target == null) dir = Mathf.Sign(push);
                }
            }
            float nx = Mathf.Clamp(p.x + vx * dt, WalkableArea.MinX + 0.5f, WalkableArea.MaxX - 0.5f);
            nx = Mathf.Clamp(nx, minX, maxX);   // no se sale de su plataforma ni se aleja de su lugar
            if (target == null && nx <= minX + 0.001f) dir = 1f;
            else if (target == null && nx >= maxX - 0.001f) dir = -1f;
            transform.position = new Vector3(nx, home.y, 0f);

            if (visual != null)
            {
                float t = Time.time * (Rallying ? 9f : 4f) + seed;
                visual.localPosition = new Vector3(0f, Mathf.Abs(Mathf.Sin(t)) * 0.12f, 0f);
                float face = Mathf.Abs(vx) > 0.05f ? Mathf.Sign(vx) : Mathf.Sign(visual.localScale.x == 0f ? 1f : visual.localScale.x);
                visual.localScale = new Vector3(Mathf.Abs(visual.localScale.x) * face, visual.localScale.y, 1f);
            }
        }

        private EnemyHealth NearestEnemy(Vector3 p, float range)
        {
            EnemyHealth best = null;
            float bestD = range;
            foreach (EnemyHealth e in EnemyHealth.Active)
            {
                if (e == null || !e.IsAlive || e == health || e.Friendly) continue;
                if (Mathf.Abs(e.transform.position.y - p.y) > 2f) continue;   // solo los de su mismo piso
                float d = Vector2.Distance(e.transform.position, p);
                if (d < bestD) { bestD = d; best = e; }
            }
            return best;
        }
    }
}
