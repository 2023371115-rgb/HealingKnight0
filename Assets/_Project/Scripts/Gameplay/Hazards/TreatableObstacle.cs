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

        private void Awake()
        {
            health = GetComponent<EnemyHealth>();
            wall = GetComponent<BoxCollider2D>();
            if (visual != null) visualBaseScale = visual.localScale;
            wobbleSeed = UnityEngine.Random.value * 10f;
            if (art != null) normalSprite = art.sprite;
            LoadTreatmentArt();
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

        private void OnEnable() => GetComponent<EnemyHealth>().Died += OnDied;
        private void OnDisable() => GetComponent<EnemyHealth>().Died -= OnDied;

        /// <summary>Deja el charco (mucosidad disuelta / tejido desinflado) en el piso como adorno.</summary>
        private void OnDied(EnemyHealth _)
        {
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
