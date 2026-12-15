using System;
using System.Collections;
using HealingKnight.Core.Combat;
using HealingKnight.Core.Damage;
using HealingKnight.Gameplay.Audio;
using HealingKnight.Gameplay.Combat;
using HealingKnight.Gameplay.Effects;
using HealingKnight.Gameplay.Movement;
using HealingKnight.Gameplay.Enemies;
using HealingKnight.Gameplay.Player;
using UnityEngine;

namespace HealingKnight.Gameplay.Hazards
{
    /// <summary>
    /// Bloqueo que se trata con medicamento (GDD 5.12, Pulmones):
    ///  - Mucosidad: tapa el paso y, si la tocas, te frena a la mitad. Mucolítico (efectivo) o antihistamínico (parcial).
    ///  - Inflamación: tejido hinchado que cierra el pasillo. Antiinflamatorio hasta que se contraiga.
    /// La vida y la efectividad las maneja EnemyHealth (con un EnemyData cuyo 'threat' es Mucosidad o Inflamacion);
    /// al llegar a 0 se disuelve. Los sprites por etapas y la altura de la colisión muestran cuánto paso queda.
    /// Estructura esperada: raíz con BoxCollider2D (capa Ground, es la pared), EnemyHealth, Hurtbox y este script;
    /// hijo "Visual" con los sprites (con el pivote abajo para que se encoja hacia el piso).
    /// </summary>
    [RequireComponent(typeof(EnemyHealth))]
    public class TreatableObstacle : MonoBehaviour
    {
        [SerializeField] private Transform visual;
        [Tooltip("Tamaño del dibujo con la vida casi en 0 (1 = no se encoge).")]
        [SerializeField, Range(0.2f, 1f)] private float minScale = 0.55f;
        [Tooltip("Hace que se encoja también a lo ancho (inflamación) o solo se vea más delgado (mucosidad).")]
        [SerializeField] private bool shrinkWidth = true;

        [Header("Frenar al tocarlo (mucosidad)")]
        [SerializeField] private bool slowsOnTouch;
        [SerializeField, Range(0.1f, 1f)] private float slowMultiplier = 0.5f;
        [SerializeField] private float touchPadding = 0.3f;

        [Header("Dibujo (opcional)")]
        [SerializeField] private SpriteRenderer art;
        [SerializeField] private Sprite hurtSprite;
        [SerializeField] private Sprite deadSprite;
        [SerializeField] private float deadWidth = 3.4f;

        [Header("Barreras V2 (arte nuevo en Resources/BarrerasRespiratoriasV2)")]
        [Tooltip("Usa los sprites nuevos con escala uniforme y los ataques de cada barrera. Si faltan sprites se queda el arte anterior.")]
        [SerializeField] private bool useV2Art = true;
        [Tooltip("Altura del cuerpo intacto en unidades. Knight alcanza 4.6 con el doble salto.")]
        [SerializeField] private float v2ClosedHeight = 7.2f;
        [Tooltip("Altura mínima mientras la barrera siga viva.")]
        [SerializeField] private float v2MinHeight = 1.05f;
        [Tooltip("Cuánto puede ensancharse un estado debilitado respecto al cuerpo intacto (1.7 = hasta 70 % más ancho). Siempre con escala uniforme.")]
        [SerializeField, Range(1f, 3f)] private float v2MaxWidthFactor = 1.7f;
        [Tooltip("Un golpe (o golpes seguidos en 0.4 s) que quite más de esta fracción de la vida máxima cancela la anticipación del ataque.")]
        [SerializeField, Range(0.02f, 0.6f)] private float interruptThreshold01 = 0.15f;

        [Header("Mucosidad V2")]
        [SerializeField] private float mucusDetectionRange = 13f;
        [SerializeField] private float mucusAttackInterval = 3f;
        [Tooltip("Segundos de anticipación (mejillas infladas) antes de escupir.")]
        [SerializeField] private float mucusAnticipation = 0.375f;
        [SerializeField] private float mucusProjectileDamage = 5f;
        [SerializeField] private float mucusProjectileFlightTime = 1.1f;
        [SerializeField, Range(0.1f, 1f)] private float mucusHitSlowMultiplier = 0.5f;
        [SerializeField] private float mucusHitSlowSeconds = 1.6f;
        [Tooltip("Cuánto dura pegado el charco que deja cada bola al caer.")]
        [SerializeField] private float mucusPuddleSeconds = 3.5f;
        [Tooltip("Cuánto dura el residuo pegajoso cuando la barrera muere.")]
        [SerializeField] private float mucusResidueSeconds = 6f;

        [Header("Inflamación V2")]
        [SerializeField] private float pulseDetectionRange = 9f;
        [SerializeField] private float pulseAttackInterval = 4f;
        [SerializeField] private float pulseAnticipation = 0.6f;
        [SerializeField] private float pulseDamage = 10f;
        [SerializeField] private float pulseRadius = 4.2f;
        [Tooltip("Fuerza de empuje inicial (unidades por segundo).")]
        [SerializeField] private float pulseKnockback = 6f;
        [Tooltip("Segundos que tarda la onda en expandirse.")]
        [SerializeField] private float pulseExpandTime = 0.5f;
        [Tooltip("Altura del centro de la onda sobre el piso (a ras de suelo para que alcance a Knight de pie).")]
        [SerializeField] private float pulseCenterHeight = 1.2f;

        internal float MucusDetectionRange => mucusDetectionRange;
        internal float MucusAttackInterval => mucusAttackInterval;
        internal float MucusAnticipation => mucusAnticipation;
        internal float PulseDetectionRange => pulseDetectionRange;
        internal float PulseAttackInterval => pulseAttackInterval;
        internal float PulseAnticipation => pulseAnticipation;
        internal float PulseDamage => pulseDamage;
        internal float PulseRadius => pulseRadius;
        internal float PulseKnockback => pulseKnockback;
        internal float PulseExpandTime => pulseExpandTime;
        internal float PulseCenterHeight => pulseCenterHeight;

        private const int FrameCount = 6;
        private const float ClosedHeight = 6.2f;
        private const float PulsePeriod = 2.7f;

        private EnemyHealth health;
        private Hurtbox hurtbox;
        private Sprite[] treatmentFrames;
        private float wallWidth, hitWidth, wallHeight, pulseTime;
        private bool pulseStarted;
        private bool HasTreatmentArt => treatmentFrames != null;
        private Sprite normalSprite;
        private BoxCollider2D wall;
        private Vector3 visualBaseScale = Vector3.one;
        private float wobbleSeed;

        // Arte V2: un único objeto (BarrierV2Visual) controla el SpriteRenderer.
        private BarrierV2Visual v2;
        private BarrierAttackBase attack;
        private MucusCannon spitCannon;
        private float recentDamage, recentDamageStart;
        internal BarrierV2Visual V2 => v2;

        private void Awake()
        {
            health = GetComponent<EnemyHealth>();
            wall = GetComponent<BoxCollider2D>();
            if (visual != null) visualBaseScale = visual.localScale;
            wobbleSeed = UnityEngine.Random.value * 10f;
            if (art != null) normalSprite = art.sprite;
            if (!TryInitV2()) LoadTreatmentArt();
        }

        private void LoadTreatmentArt()
        {
            if (visual == null || wall == null || health.Data == null) return;
            ThreatType threat = health.Data.threat;
            if (threat != ThreatType.Mucosidad && threat != ThreatType.Inflamacion) return;
            string path = $"BarrerasRespiratorias/{threat}";
            Sprite[] frames = Resources.LoadAll<Sprite>(path);
            if (frames.Length != FrameCount) return;
            Array.Sort(frames, (a, b) => string.CompareOrdinal(a.name, b.name));
            treatmentFrames = frames;
            if (art == null) art = CodeSprites.Add(visual, frames[0], Color.white, 5, Vector2.zero, Vector2.one, "Dibujo");
            foreach (SpriteRenderer renderer in visual.GetComponentsInChildren<SpriteRenderer>(true))
                renderer.enabled = renderer == art;
            health.SetFlashRenderers(art);
            wallWidth = wall.size.x;
            hitWidth = wallWidth + 0.9f;
            hurtbox = GetComponent<Hurtbox>();
            ApplyHeight(ClosedHeight, frames[0]);
        }

        private void OnEnable()
        {
            EnemyHealth enemy = GetComponent<EnemyHealth>();
            enemy.Died += OnDied;
            enemy.Hit += OnHit;
        }

        private void OnDisable()
        {
            EnemyHealth enemy = GetComponent<EnemyHealth>();
            enemy.Died -= OnDied;
            enemy.Hit -= OnHit;
        }

        /// <summary>Deja el charco (mucosidad disuelta / tejido desinflado) en el piso como adorno.</summary>
        private void OnDied(EnemyHealth _)
        {
            if (v2 != null)
            {
                OnDiedV2();
                return;
            }

            if (HasTreatmentArt)
            {
                wall.enabled = false;
                art.enabled = false;
                if (slowsOnTouch)
                {
                    health.DeathAnimTime = 0.85f;
                    StartCoroutine(DropMucus());
                }
                else
                {
                    LeaveResidue(treatmentFrames[FrameCount - 1], transform.position, 0f);
                }
                return;
            }

            if (deadSprite == null) return;
            var go = new GameObject(name + "_Resto");
            go.transform.position = transform.position;
            CodeSprites.Art(go.transform, deadSprite, deadWidth, 2, Vector2.zero);   // pivote abajo
        }

        private void Update()
        {
            if (!health.IsAlive) return;

            if (v2 != null)
            {
                UpdateV2();
                return;
            }

            if (HasTreatmentArt)
            {
                UpdateTreatment();
                if (slowsOnTouch && wall.enabled) SlowPlayerIfTouching();
                return;
            }

            if (visual != null)
            {
                float k = Mathf.Lerp(minScale, 1f, health.Health01);
                float wobble = 1f + Mathf.Sin(Time.time * 2.5f + wobbleSeed) * 0.02f; // late como tejido vivo
                visual.localScale = new Vector3(
                    visualBaseScale.x * (shrinkWidth ? k : Mathf.Lerp(0.8f, 1f, health.Health01)) * wobble,
                    visualBaseScale.y * k,
                    visualBaseScale.z);
            }

            if (art != null && hurtSprite != null)
            {
                Sprite want = health.Health01 < 0.5f ? hurtSprite : normalSprite;
                if (art.sprite != want) art.sprite = want;
            }

            if (slowsOnTouch && wall != null) SlowPlayerIfTouching();
        }

        // ------------------------------------------------------------------------------------------
        //  Arte V2: escala uniforme, collider = cuerpo visible, ataques propios de cada barrera
        // ------------------------------------------------------------------------------------------

        private bool TryInitV2()
        {
            if (!useV2Art || visual == null || wall == null || health.Data == null) return false;
            ThreatType threat = health.Data.threat;
            if (threat != ThreatType.Mucosidad && threat != ThreatType.Inflamacion) return false;

            float closed = Mathf.Max(3f, v2ClosedHeight);
            BarrierV2Clips clips = BarrierV2Clips.Load(threat, v2MinHeight / closed);
            if (clips == null) return false;      // faltan sprites V2: se queda el arte anterior

            Sprite[] spit = null, impact = null, puddle = null;
            if (threat == ThreatType.Mucosidad)
            {
                spit = BarrierArtV2.Get("Mucosidad/Proyectil", 6);
                impact = BarrierArtV2.Get("Mucosidad/Impacto", 6);
                puddle = BarrierArtV2.Get("Mucosidad/Charco", 4);
                if (spit == null || impact == null || puddle == null) return false;
            }
            else if (BarrierArtV2.Get("Inflamacion/Pulso", 6) == null || BarrierArtV2.Get("Inflamacion/Advertencia", 4) == null)
            {
                return false;
            }

            if (art == null) art = CodeSprites.Add(visual, clips.idle[0], Color.white, 5, Vector2.zero, Vector2.one, "Dibujo");
            foreach (SpriteRenderer renderer in visual.GetComponentsInChildren<SpriteRenderer>(true))
                renderer.enabled = renderer == art;       // un solo dueño del SpriteRenderer
            health.SetFlashRenderers(art);
            wallWidth = wall.size.x;
            hitWidth = wallWidth + 0.5f;
            hurtbox = GetComponent<Hurtbox>();
            v2 = new BarrierV2Visual(art, clips, closed, v2MinHeight, threat == ThreatType.Mucosidad ? 5f : 6f, v2MaxWidthFactor);

            if (threat == ThreatType.Mucosidad)
            {
                // El escupitajo usa el sistema de bolas de moco existente (daño, ralentización, charco, medicamentos, tos y estornudo).
                var spitObject = new GameObject("Escupitajo");
                spitObject.transform.SetParent(transform, false);
                spitCannon = spitObject.AddComponent<MucusCannon>();
                spitCannon.SetManualFire();
                spitCannon.ConfigureSpit(mucusProjectileDamage, mucusProjectileFlightTime, mucusPuddleSeconds,
                    mucusHitSlowMultiplier, mucusHitSlowSeconds, transform);
                spitCannon.UseBarrierArt(spit, impact, puddle);
                var mucusAttack = gameObject.AddComponent<MucusBarrierAttack>();
                mucusAttack.Bind(this, spitCannon);
                attack = mucusAttack;
            }
            else
            {
                var pulseAttack = gameObject.AddComponent<InflammationBarrierAttack>();
                pulseAttack.Bind(this);
                attack = pulseAttack;
            }

            RenderV2(v2.HeightForHealth(health.Health01));
            return true;
        }

        /// <summary>Un golpe fuerte interrumpe la anticipación; uno normal solo hace reaccionar al dibujo.</summary>
        private void OnHit(DamageInfo info, HitResult result)
        {
            if (v2 == null || result.outcome != HitOutcome.Damaged || result.damageDealt <= 0f) return;
            if (Time.time - recentDamageStart > 0.4f)
            {
                recentDamageStart = Time.time;
                recentDamage = 0f;
            }
            recentDamage += result.damageDealt;
            float max = health.Data != null ? Mathf.Max(1f, health.Data.maxHealth) : 1f;
            v2.Hurt(recentDamage >= interruptThreshold01 * max);
        }

        private void UpdateV2()
        {
            v2.Tick(Time.deltaTime);
            float remaining = health.Health01;

            // Inflamación debilitada: se contrae y deja un hueco por el que se puede pasar (igual que antes).
            float opening = 1f;
            if (!slowsOnTouch && remaining <= 0.52f)
            {
                if (!pulseStarted)
                {
                    pulseStarted = true;
                    Sfx.EffectAt("Tos_Inhala", transform.position, 0.35f);
                }
                pulseTime = Mathf.Repeat(pulseTime + Time.deltaTime, PulsePeriod);
                float open = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.4f, 1f, pulseTime));
                float close = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.95f, 2.65f, pulseTime));
                opening = 1f - (open - close);
            }

            float height = LimitExpansionNearPlayer(v2.HeightForHealth(remaining) * opening);
            RenderV2(height);
            if (slowsOnTouch && wall.enabled) SlowPlayerIfTouching();
        }

        private void RenderV2(float height)
        {
            bool faceLeft = attack != null && attack.FaceLeft;
            Transform parent = art.transform.parent;
            float parentScale = parent != null ? Mathf.Abs(parent.lossyScale.x) : 1f;
            v2.Render(height, faceLeft, wall.offset.x, parentScale);

            // El collider y el Hurtbox miden lo mismo que el cuerpo dibujado.
            float solidHeight = Mathf.Max(v2.ColliderHeight, 0.01f);
            wallHeight = v2.ColliderHeight;
            wallWidth = LimitWidthNearPlayer(v2.ColliderWidth);
            hitWidth = wallWidth + 0.5f;
            wall.size = new Vector2(wallWidth, solidHeight);
            wall.offset = new Vector2(wall.offset.x, solidHeight * 0.5f);
            wall.enabled = v2.ColliderHeight > 0.05f;

            float visibleHeight = Mathf.Max(0.24f, v2.VisibleHeight);
            if (hurtbox != null)
                hurtbox.SetBox(new Vector2(wall.offset.x, visibleHeight * 0.5f), new Vector2(hitWidth, visibleHeight));
        }

        /// <summary>Si la barrera se ensancha (otro estado de tratamiento) no se mete encima de Knight ni lo atrapa.</summary>
        private float LimitWidthNearPlayer(float width)
        {
            if (width <= wallWidth || !wall.enabled) return width;
            PlayerController player = PlayerController.Current;
            if (player == null || player.Motor == null || player.Motor.Collider == null) return width;

            Bounds playerBounds = player.Motor.Collider.bounds;
            float center = transform.TransformPoint(wall.offset).x;
            float half = width * Mathf.Abs(transform.lossyScale.x) * 0.5f;
            float top = transform.position.y + wallHeight * Mathf.Abs(transform.lossyScale.y);
            bool overlaps = playerBounds.max.x > center - half && playerBounds.min.x < center + half &&
                            playerBounds.min.y < top && playerBounds.max.y > transform.position.y;
            return overlaps ? wallWidth : width;
        }

        private void OnDiedV2()
        {
            // Sin ataques nuevos, sin proyectiles en el aire, sin colisión y sin daño.
            if (attack != null) attack.Cancel();
            if (spitCannon != null) spitCannon.PopAll();
            v2.Stop();
            wall.enabled = false;

            Sprite last = art.sprite;
            Vector3 position = art.transform.position;
            float scale = v2.LastScale;
            bool flip = art.flipX;
            art.enabled = false;

            if (slowsOnTouch) SpawnMucusResidueV2(last, position, scale, flip);
            else SpawnTissueResidueV2(last, position, scale, flip);
        }

        /// <summary>No hay hoja de muerte todavía: el último dibujo se desvanece y se hunde (escala uniforme) y queda un charco.</summary>
        private void SpawnMucusResidueV2(Sprite last, Vector3 position, float scale, bool flip)
        {
            Sfx.EffectAt("Moco_Splat", transform.position, 0.6f);
            ParticleFX.Play(ParticleFX.Kind.Burst, transform.position + Vector3.up * 0.6f, new Color(0.78f, 0.88f, 0.32f), 10);
            SpawnFadingCopy(last, position, scale, flip, 0.9f, 0.82f);

            Sprite[] puddle = BarrierArtV2.Get("Mucosidad/Charco", 4);
            if (puddle == null) return;
            var residue = new GameObject(name + "_Resto");
            residue.transform.position = transform.position;
            SpriteClipPlayer clip = SpriteClipPlayer.Create(residue.transform, "Charco", 2);
            clip.Play(puddle, 4f, true);

            // Se puede pisar un rato, igual que el moco de siempre.
            const float stepHeight = 0.46f;
            residue.layer = PhysicsLayers.Ground;
            var top = residue.AddComponent<BoxCollider2D>();
            top.size = new Vector2(1.6f, 0.12f);
            top.offset = new Vector2(0f, stepHeight - top.size.y * 0.5f);
            top.usedByEffector = true;
            var effector = residue.AddComponent<PlatformEffector2D>();
            effector.useOneWay = true;
            effector.surfaceArc = 160f;

            float hold = Mathf.Max(0.5f, mucusResidueSeconds - 1.2f);
            BarrierFx.Setup(residue, clip.Renderer, 0.5f, hold, 0.7f);
        }

        /// <summary>La inflamación no explota: se desinfla y deja tejido relajado como decoración, sin colisión ni daño.</summary>
        private void SpawnTissueResidueV2(Sprite last, Vector3 position, float scale, bool flip)
        {
            Sfx.EffectAt("Alveolo_Desinfla", transform.position, 0.7f);
            SpawnFadingCopy(last, position, scale, flip, 1f, 1f);

            Sprite relaxed = v2.Clips.treatment[BarrierV2Clips.StageCount - 1];
            float s = v2.ScaleFor(relaxed, v2MinHeight);
            BarrierArtV2.Body(relaxed, out Vector3 body);
            var go = new GameObject(name + "_Tejido");
            go.transform.position = transform.position + new Vector3(-body.z * s, 0f, 0f);
            go.transform.localScale = Vector3.one * s;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = relaxed;
            sr.sortingOrder = 2;
            BarrierFx.Setup(go, sr, 1f, -1f, 0f);
        }

        private void SpawnFadingCopy(Sprite sprite, Vector3 position, float scale, bool flip, float fadeSeconds, float endScale)
        {
            var go = new GameObject(name + "_Disolucion");
            go.transform.position = position;
            go.transform.localScale = Vector3.one * scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.flipX = flip;
            sr.sortingOrder = 5;
            BarrierFx.Setup(go, sr, 0f, 0f, fadeSeconds, endScale);
        }

        private void UpdateTreatment()
        {
            float remaining = health.Health01;
            float height = Mathf.Lerp(1.05f, ClosedHeight, remaining);
            int frame = Mathf.Min(FrameCount - 2, Mathf.FloorToInt((1f - remaining) * (FrameCount - 1)));
            if (!slowsOnTouch && remaining <= 0.52f)
            {
                if (!pulseStarted)
                {
                    pulseStarted = true;
                    Sfx.EffectAt("Tos_Inhala", transform.position, 0.35f);
                }
                pulseTime = Mathf.Repeat(pulseTime + Time.deltaTime, PulsePeriod);
                float opening = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.4f, 1f, pulseTime));
                float closing = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.95f, 2.65f, pulseTime));
                height *= 1f - (opening - closing);
            }

            height = LimitExpansionNearPlayer(height);
            int openingFrame = Mathf.FloorToInt((1f - Mathf.Clamp01(height / ClosedHeight)) * FrameCount);
            frame = Mathf.Min(FrameCount - 1, Mathf.Max(frame, openingFrame));
            ApplyHeight(height, treatmentFrames[frame]);
        }

        private float LimitExpansionNearPlayer(float height)
        {
            PlayerController player = PlayerController.Current;
            if (height <= wallHeight || player == null || player.Motor == null || player.Motor.Collider == null)
                return height;

            Bounds playerBounds = player.Motor.Collider.bounds;
            Bounds wallBounds = wall.bounds;
            float halfWidth = wallWidth * Mathf.Abs(transform.lossyScale.x) * 0.5f;
            float center = wall.enabled ? wallBounds.center.x : transform.TransformPoint(wall.offset).x;
            if (playerBounds.max.x <= center - halfWidth || playerBounds.min.x >= center + halfWidth)
                return height;

            float feet = transform.InverseTransformPoint(new Vector3(center, playerBounds.min.y, 0f)).y;
            return Mathf.Min(height, Mathf.Max(wallHeight, feet - 0.05f));
        }

        private void ApplyHeight(float height, Sprite sprite)
        {
            wallHeight = height;
            float solidHeight = Mathf.Max(height, 0.01f);
            wall.size = new Vector2(wallWidth, solidHeight);
            wall.offset = new Vector2(wall.offset.x, solidHeight * 0.5f);
            wall.enabled = height > 0.05f;

            // La franja baja sigue visible y se puede tratar incluso cuando el paso está abierto.
            float visibleHeight = Mathf.Max(0.24f, height);
            if (hurtbox != null)
                hurtbox.SetBox(new Vector2(wall.offset.x, visibleHeight * 0.5f), new Vector2(hitWidth, visibleHeight));
            art.sprite = sprite;
            Bounds bounds = sprite.bounds;
            float width = Mathf.Lerp(wallWidth * 1.25f, wallWidth * 1.65f, 1f - Mathf.Clamp01(height / ClosedHeight));
            Vector3 scale = new Vector3(width / bounds.size.x, visibleHeight / bounds.size.y, 1f);
            art.transform.localScale = scale;
            art.transform.localPosition = new Vector3(wall.offset.x - bounds.center.x * scale.x, -bounds.min.y * scale.y, 0f);
        }

        private IEnumerator DropMucus()
        {
            Vector2 at = transform.position;
            Sprite dropSprite = Resources.Load<Sprite>("MocoRespiratorio/BolaMoco_Vuelo");
            var drop = new GameObject("Moco que se desprende");
            drop.transform.SetParent(transform, true);
            float fromHeight = Mathf.Clamp(wallHeight, 1.3f, 3f);
            drop.transform.position = at + Vector2.up * fromHeight;
            SpriteRenderer dropping = CodeSprites.Art(drop.transform, dropSprite != null ? dropSprite : treatmentFrames[3], 0.86f, 8, Vector2.zero);
            dropping.color = new Color(1f, 1f, 1f, 0.7f);
            Sfx.EffectAt("Moco_Dispara", drop.transform.position, 0.4f);
            yield return new WaitForSeconds(0.28f);

            dropping.color = Color.white;
            bool hit = false;
            const float fallTime = 0.24f;
            for (float elapsed = 0f; elapsed < fallTime; elapsed += Time.deltaTime)
            {
                drop.transform.position = at + Vector2.up * Mathf.Lerp(fromHeight, 0.45f, elapsed / fallTime);
                PlayerController player = PlayerController.Current;
                if (!hit && player != null && player.TryGetComponent(out Hurtbox box) &&
                    box.IsAlive && box.OverlapsCircle(drop.transform.position, 0.45f))
                {
                    hit = true;
                    DamageInfo damage = DamageInfo.Create(4f, DamageKind.Contact, Team.Enemy, drop.transform.position);
                    box.Damageable.ApplyDamage(damage);
                    player.ApplySlow(0.65f, 0.7f);
                }
                yield return null;
            }

            Destroy(drop);
            ParticleFX.Play(ParticleFX.Kind.Burst, at, new Color(0.78f, 0.88f, 0.32f), 10);
            Sfx.EffectAt("Moco_Splat", at, 0.6f);
            LeaveResidue(treatmentFrames[FrameCount - 1], at, 0.46f);
        }

        private void LeaveResidue(Sprite sprite, Vector2 at, float stepHeight)
        {
            var residue = new GameObject(name + "_Resto");
            residue.transform.position = at;
            SpriteRenderer residueArt = CodeSprites.Art(residue.transform, sprite, 2f, 2, Vector2.zero);
            Bounds bounds = sprite.bounds;
            Transform spriteTransform = residueArt.transform;
            if (stepHeight > 0f)
            {
                spriteTransform.localScale = new Vector3(spriteTransform.localScale.x, stepHeight / bounds.size.y, 1f);
                residue.layer = PhysicsLayers.Ground;
                var top = residue.AddComponent<BoxCollider2D>();
                top.size = new Vector2(1.6f, 0.12f);
                top.offset = new Vector2(0f, stepHeight - top.size.y * 0.5f);
                top.usedByEffector = true;
                var effector = residue.AddComponent<PlatformEffector2D>();
                effector.useOneWay = true;
                effector.surfaceArc = 160f;
                Destroy(residue, 6f);
            }
            spriteTransform.localPosition = Vector3.up * (-bounds.min.y * spriteTransform.localScale.y);
        }

        private void SlowPlayerIfTouching()
        {
            PlayerController player = PlayerController.Current;
            if (player == null) return;
            Hurtbox box = player.GetComponent<Hurtbox>();
            if (box == null) return;

            Bounds b = wall.bounds;
            Rect area = new Rect(b.min.x - touchPadding, b.min.y, b.size.x + touchPadding * 2f, b.size.y);
            if (box.OverlapsRect(area)) player.ApplySlow(slowMultiplier, 0.2f);
        }
    }
}
