using System.Collections.Generic;
using HealingKnight.Core.Damage;
using HealingKnight.Core.Flow;
using HealingKnight.Core.Pooling;
using HealingKnight.Gameplay.Audio;
using HealingKnight.Gameplay.Combat;
using HealingKnight.Gameplay.Effects;
using HealingKnight.Gameplay.Flight;
using HealingKnight.Gameplay.Level;
using HealingKnight.Gameplay.Player;
using UnityEngine;
using HealingKnight.Gameplay.Dialogue;

namespace HealingKnight.Gameplay.Enemies
{
    /// <summary>
    /// JEFE de las Amígdalas: EL ABSCESO (absceso periamigdalino). Biología: cuando una infección de garganta no se
    /// controla, se forma una bolsa cerrada llena de pus junto a la amígdala; adentro el medicamento casi no llega.
    ///  - Tus disparos no le hacen nada: solo le hacen daño los ANTICUERPOS de los linfocitos B.
    ///  - Llama estreptococos (sueltan antígenos: llévalos al centro germinal para fabricar más linfocitos).
    ///  - Escupe gotas en arco y late; con poca vida ataca más rápido.
    ///  - Le escupe PUS al centro germinal para apagarlo (defiéndelo o párate a recibir la gota).
    ///  - Cada 25 % de vida se ENCAPSULA: nada le entra (ni anticuerpos) y llama una oleada; se abre cuando la vences.
    /// Al derrotarlo ganas el premio: un linfocito aliado que te acompaña en todos los niveles.
    /// </summary>
    [RequireComponent(typeof(EnemyHealth))]
    public class AbscessBoss : MonoBehaviour
    {
        [SerializeField] private string bossName = "EL ABSCESO";
        [SerializeField, TextArea] private string introMessage = "NODO: ¡Un absceso! Es una bolsa cerrada: tus balas rebotan. Cuando un ANTICUERPO lo MARCA (brilla amarillo), ahí sí le entran tus disparos. Trae linfocitos B del centro germinal.";
        [Tooltip("Segundos que dura marcado (opsonizado) después de cada anticuerpo: mientras tanto tus balas sí le hacen daño.")]
        [SerializeField] private float markTime = 4f;
        [SerializeField, TextArea] private string defeatMessage = "NODO: Absceso drenado. PREMIO: un linfocito B te acompañará en todos los niveles.";
        [SerializeField] private string rewardSecret = "premio_linfocito";
        [SerializeField] private Transform visual;
        [SerializeField] private SpriteRenderer art;
        [SerializeField] private Sprite idleSprite, attackSprite, hurtSprite, deadSprite;
        [SerializeField] private EnemyHealth minionPrefab;
        [SerializeField] private EnemyData minionData;
        [SerializeField] private Projectile projectilePrefab;
        [SerializeField] private LayerMask groundMask = 1 << 6;

        /// <summary>Carpeta de sus sonidos (Audio/Resources/SFX): una bolsa de pus a presión.</summary>
        private const string Bank = "Jefe_Absceso";

        private EnemyHealth health;
        private BossSfx sfx;
        private bool spitWarned;
        private ComponentPool<Projectile> pool;
        private readonly List<EnemyHealth> minions = new List<EnemyHealth>();
        private float spitTimer = 2f, summonTimer = 1.5f, hurtTimer, attackTimer, reminder = 14f, contactCooldown, marked;
        private bool dead, explainedMark, encapsulated, toldPus;
        private float nextShell = 0.75f, shellTimer;
        private int volley;
        private SpriteRenderer shellGlow;
        private readonly HashSet<Projectile> pusShots = new HashSet<Projectile>(), caught = new HashSet<Projectile>();

        private void Awake()
        {
            health = GetComponent<EnemyHealth>();
            sfx = BossSfx.For(this, Bank);
        }
        private void OnEnable() { health.Died += OnDied; Projectile.AnyHit += OnAnyHit; }
        private void OnDisable() { health.Died -= OnDied; Projectile.AnyHit -= OnAnyHit; }

        // Si la gota de pus le pega al jugador antes de caer, ya no le hace nada al centro (la "atrapaste").
        private void OnAnyHit(Projectile p, HitResult r) { if (pusShots.Contains(p)) caught.Add(p); }

        private void OnDestroy()
        {
            if (!dead) GameplayEvents.RaiseBossEnded();
            pool?.Clear();
            foreach (EnemyHealth m in minions) if (m != null) Destroy(m.gameObject);
        }

        private void Start()
        {
            health.Shelled = true;   // sin marcar, las balas rebotan en gris (se nota que no entran)
            health.HealthFloor01 = nextShell;   // no se puede pasar de un 25 % al siguiente sin que se encapsule
            shellGlow = CodeSprites.Add(transform, CodeSprites.Glow, new Color(1f, 0.95f, 0.75f, 0f), 20, new Vector2(0f, 1.8f), new Vector2(6.5f, 6.5f), "Capsula");
            if (projectilePrefab != null) pool = new ComponentPool<Projectile>(projectilePrefab, 8, 30);
            GameplayEvents.RaiseBossStarted(bossName, health);
            if (!string.IsNullOrEmpty(introMessage)) GameplayEvents.RaiseMessage(introMessage);
            sfx.Play("Entra");
        }

        /// <summary>Un anticuerpo lo alcanzó: le hace daño y lo MARCA (opsonización): unos segundos tus balas sí entran.</summary>
        public void AntibodyHit(float amount, Vector2 at)
        {
            if (dead) return;
            if (encapsulated) { ParticleFX.Play(ParticleFX.Kind.Hit, at, new Color(0.7f, 0.7f, 0.7f), 6); return; }   // rebota en la cápsula
            health.Shelled = false;
            if (amount > 0f) health.ApplyDamage(DamageInfo.Create(amount, DamageKind.Projectile, Team.Player, at));
            hurtTimer = 0.25f;
            reminder = 18f;
            if (dead) return;
            if (marked <= 0f) sfx.Play("Marcado");   // ¡ahora sí le entran tus disparos!
            marked = markTime;
            health.SetTint(new Color(1f, 0.9f, 0.3f), 0.45f);
            DialogueEvents.Raise(health, "marcado");
            if (!explainedMark)
            {
                explainedMark = true;
                GameplayEvents.RaiseMessage("¡Lo MARCÓ un anticuerpo! Mientras brille amarillo, ¡DISPÁRALE con todo!");
            }
        }

        private void Update()
        {
            if (dead) { UpdateArt(); return; }
            float dt = Time.deltaTime;
            float rate = health.Health01 < 0.4f ? 1.5f : 1f;
            hurtTimer -= dt; attackTimer -= dt; reminder -= dt;
            if (marked > 0f)
            {
                marked -= dt;
                if (marked <= 0f) { health.Shelled = true; health.SetTint(Color.white, 0f); }
            }
            UpdateCapsule(dt);
            if (contactCooldown > 0f) contactCooldown -= dt;
            PlayerController player = PlayerController.Current;

            sfx.Idle("Late", 2.6f, 4.6f);
            spitTimer -= dt * rate;
            if (!spitWarned && spitTimer <= 0.6f * rate && player != null && player.Health.IsAlive)
            {
                spitWarned = true;
                sfx.Charge("CargaEscupe", Mathf.Max(0.05f, spitTimer / rate), 0.85f);
            }
            if (spitTimer <= 0f && player != null && player.Health.IsAlive)
            {
                spitWarned = false;
                spitTimer = 2.8f;
                attackTimer = 0.5f;
                volley++;
                GerminalCenter target = volley % 2 == 0 ? NearestCenter() : null;
                sfx.Play(target != null ? "EscupeGrande" : "Escupe");
                if (target != null) SpitAt(target);
                else for (int i = -1; i <= 1; i++) Spit(player, i);
            }

            summonTimer -= dt;
            if (summonTimer <= 0f && !encapsulated)
            {
                summonTimer = 9f;
                minions.RemoveAll(m => m == null || !m.IsAlive);
                if (minions.Count < 3) Summon();
            }

            if (reminder <= 0f)
            {
                reminder = 18f;
                GameplayEvents.RaiseMessage("Recuerda: recoge antígenos de los estreptococos, pásalos por el centro germinal y dispárale cuando un anticuerpo lo marque.");
            }

            if (visual != null)
            {
                float beat = Mathf.Abs(Mathf.Sin(Time.time * 2.4f * rate));
                visual.localScale = new Vector3(1f + beat * 0.05f, 1f + beat * 0.08f, 1f);
                visual.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 0.9f) * 4f);
            }
            UpdateArt();
            TryContact(player);
        }

        private void UpdateArt()
        {
            if (art == null) return;
            Sprite s = dead ? deadSprite : hurtTimer > 0f ? hurtSprite : attackTimer > 0f ? attackSprite : idleSprite;
            if (s == null) s = idleSprite;
            if (s != null && art.sprite != s) art.sprite = s;
        }

        private void Spit(PlayerController player, int spread)
        {
            if (pool == null) return;
            Vector2 from = (Vector2)transform.position + new Vector2(0f, 3.2f);
            float dist = Mathf.Clamp(player.Position.x - from.x + spread * 2f, -12f, 12f);
            Vector2 dir = new Vector2(dist >= 0f ? 1f : -1f, 1.3f).normalized;
            float speed = Mathf.Clamp(Mathf.Sqrt(Mathf.Abs(dist) * 16f), 5f, 13f);
            Projectile p = pool.Get();
            p.Launch(new ProjectileShot
            {
                origin = from, direction = dir, speed = speed, range = 30f, damage = 8f, knockback = 3f, radius = 0.35f,
                sourceTeam = Team.Enemy, targetTeam = Team.Player, color = new Color(1f, 0.95f, 0.75f),
                groundMask = groundMask, gravity = 16f, soundBank = Bank, impactSound = "Gota_Cae"
            }, done => pool.Release(done));
        }

        /// <summary>Cada 25 %: se cierra (nada le entra) y llama una oleada. Se abre al vencerla (o a los 14 s).</summary>
        private void UpdateCapsule(float dt)
        {
            if (!encapsulated && nextShell > 0f && health.Health01 <= nextShell + 0.001f)
            {
                encapsulated = true;
                sfx.Play("Encapsula");
                shellTimer = 14f;
                marked = 0f;
                health.Shelled = true;
                health.SetTint(new Color(1f, 0.95f, 0.75f), 0.5f);
                minions.RemoveAll(m => m == null || !m.IsAlive);
                Summon(4);
                SpeedBanner.Show("¡SE ENCAPSULÓ!", new Color(1f, 0.95f, 0.75f), 1.4f);
                DialogueEvents.Raise(health, "encapsula");
                GameplayEvents.RaiseMessage("¡El absceso se ENCAPSULÓ! Ahora nada le entra. Vence a la oleada y se volverá a abrir.");
            }
            if (!encapsulated)
            {
                if (shellGlow != null) shellGlow.color = new Color(1f, 0.95f, 0.75f, Mathf.MoveTowards(shellGlow.color.a, 0f, dt * 2f));
                return;
            }
            if (shellGlow != null) shellGlow.color = new Color(1f, 0.95f, 0.75f, 0.35f + Mathf.Sin(Time.time * 5f) * 0.1f);
            shellTimer -= dt;
            minions.RemoveAll(m => m == null || !m.IsAlive);
            if (minions.Count > 0 && shellTimer > 0f) return;
            encapsulated = false;
            nextShell -= 0.25f;
            health.HealthFloor01 = Mathf.Max(0f, nextShell);
            health.SetTint(Color.white, 0f);
            summonTimer = 9f;
            sfx.Play("SeAbre");
            GameplayEvents.RaiseMessage("¡La cápsula se abrió! Que lo marquen los anticuerpos y dispárale.");
        }

        private GerminalCenter NearestCenter()
        {
            GerminalCenter best = null;
            float bestD = 18f;
            foreach (GerminalCenter c in GerminalCenter.All)
            {
                if (c == null || c.IsOff) continue;
                float d = Mathf.Abs(c.Center.x - transform.position.x);
                if (d < bestD) { bestD = d; best = c; }
            }
            return best;
        }

        /// <summary>Una gota grande de PUS en arco al centro germinal: si cae encima, le baja mucha energía.</summary>
        private void SpitAt(GerminalCenter center)
        {
            if (pool == null) return;
            Vector2 from = (Vector2)transform.position + new Vector2(0f, 3.2f);
            Vector2 to = center.Center;
            const float g = 16f, t = 1.2f;
            Vector2 v = new Vector2((to.x - from.x) / t, (to.y - from.y) / t + 0.5f * g * t);
            Projectile p = pool.Get();
            p.Launch(new ProjectileShot
            {
                origin = from, direction = v.normalized, speed = v.magnitude, range = 40f, damage = 10f, knockback = 4f, radius = 0.55f,
                sourceTeam = Team.Enemy, targetTeam = Team.Player, color = new Color(0.95f, 0.9f, 0.55f),
                groundMask = groundMask, gravity = g, soundBank = Bank, impactSound = "Gota_Cae"
            }, done =>
            {
                bool blocked = caught.Remove(done);
                pusShots.Remove(done);
                if (!blocked && center != null && Vector2.Distance(done.transform.position, center.Center) < 2.6f) center.Hit(55f);
                pool.Release(done);
            });
            pusShots.Add(p);
            DialogueEvents.Raise(health, "centro");
            if (!toldPus)
            {
                toldPus = true;
                GameplayEvents.RaiseMessage("¡Le escupe PUS al centro germinal! Dos gotas y lo apaga: párate en medio para recibirla tú o defiéndelo.");
            }
        }

        private void Summon() => Summon(2);

        private void Summon(int count)
        {
            if (minionPrefab == null) return;
            sfx.Play("Llama", 0.8f);
            for (int i = 0; i < count; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                Vector3 pos = transform.position + new Vector3(side * (2.5f + (i / 2) * 1.5f), 2f, 0f);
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

        private void TryContact(PlayerController player)
        {
            if (player == null || contactCooldown > 0f) return;
            Hurtbox box = player.GetComponent<Hurtbox>();
            Vector2 center = (Vector2)transform.position + Vector2.up * 1.8f;
            if (box == null || !box.IsAlive || !box.OverlapsCircle(center, 1.9f)) return;
            DamageInfo info = DamageInfo.Create(12f, DamageKind.Contact, Team.Enemy, center);
            info.knockback = 8f;
            if (box.Damageable.ApplyDamage(info).outcome == HitOutcome.Damaged) sfx.Play("Golpea", box.Center);
            contactCooldown = 1f;
        }

        private void OnDied(EnemyHealth _)
        {
            dead = true;
            foreach (EnemyHealth m in minions) if (m != null) m.Kill();
            minions.Clear();
            GameSession.FindSecret(rewardSecret);
            GameplayEvents.RaiseBossEnded();
            if (!string.IsNullOrEmpty(defeatMessage)) GameplayEvents.RaiseMessage(defeatMessage);
        }
    }
}
