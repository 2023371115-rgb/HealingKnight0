using System.Collections.Generic;
using HealingKnight.Core.Combat;
using HealingKnight.Core.Damage;
using HealingKnight.Core.Flow;
using HealingKnight.Gameplay.Audio;
using HealingKnight.Gameplay.Combat;
using HealingKnight.Gameplay.Effects;
using HealingKnight.Gameplay.Flight;
using HealingKnight.Gameplay.Level;
using HealingKnight.Gameplay.Movement;
using HealingKnight.Gameplay.Player;
using UnityEngine;

namespace HealingKnight.Gameplay.Enemies
{
    /// <summary>
    /// Qué élite es. Los del digestivo traen su habilidad en EliteEnemy.Abilities.cs; los de respiratorio, nervioso y
    /// circulatorio (desde SAureusCoagulasa) la traen en su propio componente EliteAbility (carpeta Enemies/Body).
    /// Los valores nuevos van SIEMPRE al final (las escenas guardan el número).
    /// </summary>
    public enum EliteKind
    {
        Anisakis, BCereus, MutansGloton, Giardia, Rotavirus, Entamoeba, Oxiuro,
        SAureusCoagulasa, InfluenzaNeuraminidasa, NeumococoEncapsulado, TuberculosisGranuloma, SPyogenesImitador,
        Tetanos, VaricelaZoster, MeningococoPurpura, HerpesMemoria, AdenovirusOjoRojo,
        Leishmania, Dengue, Coxsackie, EColiFimbrias
    }

    /// <summary>
    /// ÉLITE: un enemigo común "mejorado" (más vida, más grande y una habilidad especial sacada de su biología).
    /// Se pone encima del prefab normal del patógeno (con su EnemyData de élite: más vida) y le agrega:
    ///  - el mismo SELLO para todos (aura, insignia de rombo y barrita de vida encima), con el COLOR de su patógeno;
    ///  - un aviso de NODO la primera vez que lo ves (qué hace y cómo ganarle);
    ///  - su habilidad (EliteEnemy.Abilities.cs), que a ratos apaga su IA normal (EnemyBrain) y toma el control;
    ///  - un PREMIO al vencerlo (corazón con vida y bombas) y se apunta en el guardado ("elite_&lt;tipo&gt;").
    /// Todo con figuras básicas: el arte final llega después.
    /// </summary>
    [RequireComponent(typeof(EnemyHealth))]
    public partial class EliteEnemy : MonoBehaviour
    {
        [SerializeField] private EliteKind kind;
        [Tooltip("Color del sello (aura, insignia y barra): uno por patógeno.")]
        [SerializeField] private Color aura = Color.white;
        [SerializeField, TextArea] private string introMessage;
        [Header("Premio")]
        [SerializeField] private float rewardHeal = 20f;
        [SerializeField] private int rewardBombs = 1;
        [SerializeField, TextArea] private string rewardMessage;
        [Header("Habilidad")]
        [Tooltip("Lo que suelta (huevos del oxiuro, las mitades de la amiba, las giardias si se escapa).")]
        [SerializeField] private EnemyHealth spawnPrefab;
        [SerializeField] private EnemyData spawnData;
        [Tooltip("Medicamento que lo contrarresta de forma especial (anisakis: el antihistamínico calma su alergia).")]
        [SerializeField] private MedicationData counter;
        [Tooltip("Piso del encuentro.")]
        [SerializeField] private float floorY;
        [Tooltip("Zona del encuentro (de..a). La Giardia huye hasta 'leashTo'; las emboscadas no salen de aquí.")]
        [SerializeField] private float leashFrom, leashTo;

        public static readonly List<EliteEnemy> Active = new List<EliteEnemy>();

        private EnemyHealth health;
        private EnemyBrain brain;
        private CharacterMotor2D motor;
        private PlayerController player;
        private SpriteRenderer[] bodyRenderers;
        private Transform marks, badge;
        private SpriteRenderer auraGlow, barFill;
        private float barTop = 2f, bodyWidth = 1.4f, bodyCenterY = 0.8f, barWidth = 1.5f;
        private bool announced, rewarded, skipReward, engaged;
        private float age;

        public EliteKind Kind => kind;
        /// <summary>Medicamento que lo contrarresta (el editor lo agrega a los medicamentos del nivel).</summary>
        public MedicationData Counter => counter;
        public EnemyHealth Health => health;
        private bool Alive => health != null && health.IsAlive;
        private bool PlayerAlive => player != null && player.Health.IsAlive;
        private float GroundY => floorY;
        private bool HasLeash => leashTo > leashFrom + 1f;

        public void Configure(EliteKind eliteKind, Color color, string intro, float floor, float from, float to)
        {
            kind = eliteKind;
            aura = color;
            introMessage = intro;
            floorY = floor;
            leashFrom = from;
            leashTo = to;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Active.Clear();

        private void Awake()
        {
            health = GetComponent<EnemyHealth>();
            brain = GetComponent<EnemyBrain>();
            motor = GetComponent<CharacterMotor2D>();
        }

        private void OnEnable()
        {
            Active.Add(this);
            health.Died += OnDied;
        }

        private void OnDisable()
        {
            Active.Remove(this);
            health.Died -= OnDied;
            AbilityCleanup();
        }

        private void Start()
        {
            // Medidas del dibujo (antes de agregar el sello).
            bodyRenderers = GetComponentsInChildren<SpriteRenderer>(true);
            bool any = false;
            Bounds b = default;
            foreach (SpriteRenderer r in bodyRenderers)
            {
                if (r == null) continue;
                if (!any) { b = r.bounds; any = true; }
                else b.Encapsulate(r.bounds);
            }
            if (any)
            {
                barTop = b.max.y - transform.position.y + 0.45f;
                bodyWidth = Mathf.Clamp(b.size.x, 1f, 3.2f);
                bodyCenterY = b.center.y - transform.position.y;
            }
            BuildMarks();
            AbilityStart();
        }

        // ---------------------------------------------------------------- sello

        private void BuildMarks()
        {
            marks = new GameObject("SelloElite").transform;
            marks.SetParent(transform, false);
            auraGlow = CodeSprites.Add(marks, CodeSprites.Glow, new Color(aura.r, aura.g, aura.b, 0.5f), -10,
                new Vector2(0f, bodyCenterY), new Vector2(bodyWidth * 2f, Mathf.Max(1.6f, barTop * 1.3f)), "Aura");

            barWidth = Mathf.Clamp(bodyWidth * 0.9f, 1.2f, 2.4f);
            Color dark = new Color(0.12f, 0.04f, 0.1f, 0.95f);
            CodeSprites.Add(marks, CodeSprites.Square, dark, 40, new Vector2(0.15f, barTop), new Vector2(barWidth + 0.12f, 0.26f), "BarraFondo");
            barFill = CodeSprites.Add(marks, CodeSprites.Square, aura, 41, new Vector2(0.15f, barTop), new Vector2(barWidth, 0.16f), "BarraVida");

            // Insignia (rombo) a la izquierda de la barra: el mismo diseño para todos los élites.
            badge = new GameObject("Insignia").transform;
            badge.SetParent(marks, false);
            badge.localPosition = new Vector3(-barWidth * 0.5f - 0.2f, barTop, 0f);
            badge.localRotation = Quaternion.Euler(0f, 0f, 45f);
            CodeSprites.Add(badge, CodeSprites.Square, dark, 42, Vector2.zero, new Vector2(0.44f, 0.44f), "Borde");
            CodeSprites.Add(badge, CodeSprites.Square, aura, 43, Vector2.zero, new Vector2(0.32f, 0.32f), "Rombo");
            CodeSprites.Add(badge, CodeSprites.Square, Color.white, 44, Vector2.zero, new Vector2(0.12f, 0.12f), "Brillo");
        }

        private void UpdateMarks()
        {
            if (marks == null) return;
            float h01 = Alive ? health.Health01 : 0f;
            if (barFill != null)
            {
                float w = barWidth * Mathf.Clamp01(h01);
                barFill.transform.localScale = new Vector3(Mathf.Max(0.001f, w), 0.16f, 1f);
                barFill.transform.localPosition = new Vector3(0.15f - barWidth * 0.5f + w * 0.5f, barTop, 0f);
            }
            if (auraGlow != null)
            {
                float pulse = 0.38f + Mathf.Sin(age * 4f) * 0.12f;
                auraGlow.color = new Color(aura.r, aura.g, aura.b, Alive ? pulse : 0f);
            }
            if (badge != null) badge.localScale = Vector3.one * (1f + Mathf.Sin(age * 6f) * 0.08f);
        }

        // ---------------------------------------------------------------- ciclo

        private void Update()
        {
            float dt = Time.deltaTime;
            age += dt;
            player = PlayerController.Current;
            UpdateMarks();
            if (!Alive) return;

            if (!announced && PlayerAlive && !ModuleHoldsIntro && Vector2.Distance(player.Position, transform.position) < 13f && OnScreen())
                Announce();
            if (!engaged) { ModuleIdle(dt); return; }
            AbilityUpdate(dt);
        }

        private void Announce()
        {
            announced = true;
            engaged = true;
            SpeedBanner.Show("¡ÉLITE!", aura, 1.1f);
            if (!string.IsNullOrEmpty(introMessage)) GameplayEvents.RaiseMessage(introMessage);
            Sfx.Effect("Lombriz_Ruge", 0.35f);
            AdaptiveMusic.EliteAppeared(health);   // remate corto en el compás y la música sube
        }

        private bool OnScreen()
        {
            Camera cam = Camera.main;
            if (cam == null) return true;
            Vector3 v = cam.WorldToViewportPoint(transform.position);
            return v.z > 0f && v.x > 0.02f && v.x < 0.98f && v.y > -0.1f && v.y < 1.1f;
        }

        private void OnDied(EnemyHealth _)
        {
            if (announced) AdaptiveMusic.EliteDefeated(health);
            AbilityOnDied();
            if (skipReward) return;
            GiveReward(transform.position);
        }

        private void GiveReward(Vector2 at)
        {
            if (rewarded) return;
            rewarded = true;
            ParticleFX.Play(ParticleFX.Kind.Sparkle, at + Vector2.up, aura, 26);
            Sfx.Effect("Secuencia_Correcta", 0.8f);
            GameSession.FindSecret("elite_" + kind.ToString().ToLowerInvariant());   // queda en el guardado (y da puntos la 1ª vez)
            SpawnReward(new Vector2(at.x, GroundY + 1.2f), rewardHeal, rewardBombs,
                string.IsNullOrEmpty(rewardMessage) ? "NODO: ¡Élite vencido! Te dejó un corazón: +Vida y +1 bomba." : rewardMessage);
        }

        // ---------------------------------------------------------------- utilidades compartidas

        /// <summary>Corazón de premio (figuras básicas) que cura y da bombas al tocarlo. Lo usan élites y minijefes.</summary>
        public static GameObject SpawnReward(Vector2 at, float heal, int bombs, string message)
        {
            var go = new GameObject("PremioElite");
            go.transform.position = at;
            Transform art = new GameObject("Dibujo").transform;
            art.SetParent(go.transform, false);
            Color line = new Color(0.25f, 0.02f, 0.08f);
            Color red = new Color(0.98f, 0.25f, 0.35f);
            CodeSprites.Add(art, CodeSprites.Glow, new Color(1f, 0.5f, 0.6f, 0.45f), 18, Vector2.zero, new Vector2(1.9f, 1.9f), "Brillo");
            CodeSprites.Add(art, CodeSprites.Circle, line, 19, new Vector2(-0.2f, 0.12f), new Vector2(0.56f, 0.56f), "BordeIzq");
            CodeSprites.Add(art, CodeSprites.Circle, line, 19, new Vector2(0.2f, 0.12f), new Vector2(0.56f, 0.56f), "BordeDer");
            SpriteRenderer tip = CodeSprites.Add(art, CodeSprites.Square, line, 19, new Vector2(0f, -0.1f), new Vector2(0.58f, 0.58f), "BordePunta");
            tip.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            CodeSprites.Add(art, CodeSprites.Circle, red, 20, new Vector2(-0.2f, 0.12f), new Vector2(0.46f, 0.46f), "Izq");
            CodeSprites.Add(art, CodeSprites.Circle, red, 20, new Vector2(0.2f, 0.12f), new Vector2(0.46f, 0.46f), "Der");
            SpriteRenderer fill = CodeSprites.Add(art, CodeSprites.Square, red, 20, new Vector2(0f, -0.1f), new Vector2(0.48f, 0.48f), "Punta");
            fill.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            CodeSprites.Add(art, CodeSprites.Circle, new Color(1f, 1f, 1f, 0.8f), 21, new Vector2(-0.25f, 0.22f), new Vector2(0.14f, 0.1f), "Reflejo");
            HealPickup pickup = go.AddComponent<HealPickup>();
            pickup.Configure(art, heal, bombs, message);
            pickup.SetConvertExcess(true);   // con vida o bombas al máximo, esa parte se vuelve puntos
            return go;
        }

        /// <summary>Golpe al jugador si su hurtbox toca el círculo.</summary>
        private bool HurtPlayerAt(Vector2 center, float radius, float damage, float knockback)
        {
            if (!PlayerAlive) return false;
            Hurtbox box = player.GetComponent<Hurtbox>();
            if (box == null || !box.OverlapsCircle(center, radius)) return false;
            DamageInfo info = DamageInfo.Create(damage, DamageKind.Contact, Team.Enemy, center);
            info.knockback = knockback;
            box.Damageable.ApplyDamage(info);
            return true;
        }

        /// <summary>Apaga o prende su IA normal (para que la habilidad tome el control).</summary>
        private void SetBrain(bool on)
        {
            if (brain == null) return;
            if (!on)
            {
                if (brain.enabled) brain.enabled = false;
                if (motor != null) motor.SetVelocity(Vector2.zero);
            }
            else if (Alive && !brain.enabled) brain.enabled = true;
        }

        /// <summary>Esconde o muestra su dibujo (no el sello).</summary>
        private void SetBodyVisible(bool visible)
        {
            if (bodyRenderers == null) return;
            foreach (SpriteRenderer r in bodyRenderers) if (r != null) r.enabled = visible;
        }

        private void MoveTo(Vector2 p)
        {
            if (motor != null) motor.Teleport(p);
            else transform.position = p;
        }

        /// <summary>Bala de élite con figuras (gota de ácido, espina, glob): vuela, puede caer en arco y avisa al tocar piso.</summary>
        private class EliteShot : MonoBehaviour
        {
            private Vector2 velocity;
            private float damage, gravity, radius, life = 4f;
            private System.Action<Vector2> landed;

            public static EliteShot Fire(Vector2 from, Vector2 velocity, float damage, Color color, float gravity, float size, System.Action<Vector2> onLand = null)
            {
                var go = new GameObject("BalaElite");
                go.transform.position = from;
                EliteShot s = go.AddComponent<EliteShot>();
                s.velocity = velocity;
                s.damage = damage;
                s.gravity = gravity;
                s.radius = size * 0.5f;
                s.landed = onLand;
                CodeSprites.Add(go.transform, CodeSprites.Glow, new Color(color.r, color.g, color.b, 0.45f), 29, Vector2.zero, Vector2.one * size * 2f, "Brillo");
                CodeSprites.Add(go.transform, CodeSprites.Circle, Color.Lerp(color, Color.black, 0.55f), 30, Vector2.zero, Vector2.one * size * 1.15f, "Contorno");
                CodeSprites.Add(go.transform, CodeSprites.Circle, color, 31, Vector2.zero, Vector2.one * size, "Bala");
                CodeSprites.Add(go.transform, CodeSprites.Circle, new Color(1f, 1f, 1f, 0.7f), 32, new Vector2(-size * 0.2f, size * 0.2f), Vector2.one * size * 0.3f, "Reflejo");
                return s;
            }

            private void Update()
            {
                float dt = Time.deltaTime;
                life -= dt;
                if (life <= 0f) { Destroy(gameObject); return; }
                velocity.y -= gravity * dt;
                Vector2 from = transform.position;
                Vector2 to = from + velocity * dt;
                if (gravity > 0f && velocity.y < 0f)
                {
                    RaycastHit2D hit = Physics2D.Linecast(from, to, 1 << 6);
                    if (hit.collider != null)
                    {
                        landed?.Invoke(hit.point);
                        ParticleFX.Play(ParticleFX.Kind.Sparkle, hit.point, new Color(0.9f, 1f, 0.5f), 6);
                        Destroy(gameObject);
                        return;
                    }
                }
                transform.position = to;
                PlayerController p = PlayerController.Current;
                if (p == null || !p.Health.IsAlive) return;
                Hurtbox box = p.GetComponent<Hurtbox>();
                if (box == null || !box.OverlapsCircle(to, radius)) return;
                DamageInfo info = DamageInfo.Create(damage, DamageKind.Projectile, Team.Enemy, to);
                info.knockback = 2.5f;
                box.Damageable.ApplyDamage(info);
                Destroy(gameObject);
            }
        }
    }
}
