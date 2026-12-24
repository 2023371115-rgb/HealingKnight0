using HealingKnight.Core.Damage;
using HealingKnight.Gameplay.Audio;
using HealingKnight.Gameplay.Effects;
using HealingKnight.Gameplay.Enemies.Rules;
using HealingKnight.Gameplay.Level;
using UnityEngine;

namespace HealingKnight.Gameplay.Enemies
{
    /// <summary>
    /// R-06 NEUMOCOCO ENCAPSULADO (élite de los Pulmones). Su CÁPSULA de polisacárido lo hace resbaloso: los fagocitos
    /// no lo pueden agarrar. La vacuna neumocócica enseña al cuerpo a reconocer esa cápsula.
    ///  - La cápsula tiene ESTADO propio (intacta, agrietada, rota, rehaciéndose) y su barra (ArmorPool).
    ///  - Protege un lado y deja una ABERTURA que cambia: guardia FRONTAL (abierta por detrás) o LATERAL (abierta por
    ///    arriba). Lo que llega del lado protegido casi no le hace nada; por la abertura, daño completo.
    ///  - Las BOMBAS destruyen la cápsula; sin cápsula recibe más daño. El ANTIBIÓTICO lo mata.
    /// Ataques: embestida, deslizamiento (resbaloso: no lo puedes frenar) y proyección de fragmentos de cápsula.
    /// </summary>
    public class CapsuleAbility : EliteAbility
    {
        public enum CapsuleState { Intact, Cracked, Broken, Regrowing }
        public enum Guard { Frontal, Lateral }
        private enum Act { Normal, Windup, Charging, Sliding, Recover }
        private enum Attack { Embestida, Deslizamiento, Fragmentos }

        [SerializeField] private float guardSwap = 5f;
        [SerializeField] private float frontalOpening = 70f;
        [SerializeField] private float lateralOpening = 50f;

        private ArmorPool capsule;
        private bool bombAbsorbed;   // la bomba de este golpe ya pasó por la cápsula en DamageScale
        private Guard guard = Guard.Frontal;
        private Act act;
        private Attack pending;
        private float actTime, guardTimer, facing = 1f;
        private AttackScheduler scheduler;
        private Transform ring, opening;

        public Guard CurrentGuard => guard;
        public ArmorPool Capsule => capsule;
        public CapsuleState State =>
            capsule == null ? CapsuleState.Intact : capsule.Broken ? (capsule.Regenerating ? CapsuleState.Regrowing : CapsuleState.Broken) :
            capsule.Normalized < 0.5f ? CapsuleState.Cracked : CapsuleState.Intact;
        public float Facing => facing;
        public override string StateName => act + " · cápsula " + State + " · guardia " + guard;

        private static readonly Color CapsuleColor = new Color(0.85f, 0.95f, 1f);

        public override void Begin()
        {
            float hp = Tuning.resistance;
            capsule = new ArmorPool(hp, 5f, hp * 0.08f, 8f) { BombMultiplier = 5f, Passthrough = 0f, RestoreFraction = 0.5f };
            capsule.Broke += OnCapsuleBroke;
            capsule.Restored += () => SayOnce("rehecha", "La cápsula se volvió a formar. ¡Otra bomba!");
            scheduler = NewScheduler(1.8f);
            scheduler.Add((int)Attack.Embestida, 1.1f, AttackCooldown("embestida", 4f));
            scheduler.Add((int)Attack.Deslizamiento, 1f, AttackCooldown("deslizamiento", 5f));
            scheduler.Add((int)Attack.Fragmentos, 0.8f, AttackCooldown("fragmentos", 7f), () => !capsule.Broken);
            guardTimer = guardSwap;
            BuildCapsule();
        }

        private void BuildCapsule()
        {
            ring = new GameObject("Capsula").transform;
            ring.SetParent(transform, false);
            ring.localPosition = new Vector3(0f, Host.BodyCenterY, 0f);
            float s = Mathf.Max(1.7f, Host.BodyWidth * 1.4f);
            Sprite custom = profile != null ? profile.visual.shieldSprite : null;
            if (custom != null) CodeSprites.AddArt(ring, custom, s, 9, Vector2.zero);
            else
            {
                CodeSprites.Add(ring, CodeSprites.Glow, new Color(CapsuleColor.r, CapsuleColor.g, CapsuleColor.b, 0.35f), 8, Vector2.zero, Vector2.one * s * 1.2f, "Brillo");
                CodeSprites.Add(ring, CodeSprites.Ring, new Color(CapsuleColor.r, CapsuleColor.g, CapsuleColor.b, 0.9f), 9, Vector2.zero, Vector2.one * s, "Anillo");
            }
            opening = new GameObject("Abertura").transform;
            opening.SetParent(ring, false);
            CodeSprites.Add(opening, CodeSprites.Square, new Color(0.15f, 0.08f, 0.2f, 0.95f), 10, new Vector2(0f, s * 0.5f), new Vector2(0.55f, 0.32f), "Hueco");
            CodeSprites.Add(opening, CodeSprites.Glow, new Color(1f, 1f, 0.6f, 0.6f), 11, new Vector2(0f, s * 0.5f), new Vector2(0.8f, 0.8f), "Brillo");
        }

        /// <summary>Dirección (desde su centro) por la que SÍ le entra el daño.</summary>
        public Vector2 OpenDirection => guard == Guard.Frontal ? new Vector2(-facing, 0f) : Vector2.up;

        /// <summary>¿Un golpe que viene de 'from' entra por la abertura?</summary>
        public bool ThroughOpening(Vector2 from)
        {
            Vector2 d = from - Center;
            if (d.sqrMagnitude < 0.01f) return false;
            float limit = guard == Guard.Frontal ? frontalOpening : lateralOpening;
            return Vector2.Angle(d, OpenDirection) <= limit;
        }

        public override float DamageScale(DamageInfo info)
        {
            if (capsule == null) return 1f;
            if (capsule.Broken) return 1.3f;
            if (info.fromBomb)
            {
                bombAbsorbed = true;
                float through = capsule.Absorb(info.amount, true);
                return info.amount > 0f ? Mathf.Clamp01(through / info.amount) : 0f;
            }
            if (ThroughOpening(info.sourcePosition)) return 1f;
            capsule.Absorb(info.amount * 0.3f, false);   // del lado protegido casi rebota (la agrieta un poco)
            return 0.1f;
        }

        protected override void OnHit(DamageInfo info, HitResult result)
        {
            bool alreadyAbsorbed = bombAbsorbed;
            bombAbsorbed = false;
            if (info.sourceTeam != Team.Player || capsule == null) return;
            capsule.Interrupt();
            // Bomba de un medicamento que no le sirve: igual rompe cápsula (una sola vez por golpe).
            if (!alreadyAbsorbed && result.outcome == HitOutcome.Resisted && info.fromBomb && !capsule.Broken) capsule.Absorb(info.amount, true);
            if (!capsule.Broken && !ThroughOpening(info.sourcePosition) && !info.fromBomb)
            {
                ParticleFX.Play(ParticleFX.Kind.Hit, info.sourcePosition, CapsuleColor, 5);
                SayOnce("resbala", "La CÁPSULA lo hace resbaloso: de ese lado casi no le entra nada. Busca la ABERTURA (el brillo) o rómpela con una BOMBA.");
            }
        }

        public override void Tick(float dt)
        {
            if (!Alive) return;
            capsule.Tick(dt);
            if (PlayerAlive && act == Act.Normal) facing = Mathf.Sign(PlayerX - transform.position.x) == 0f ? facing : Mathf.Sign(PlayerX - transform.position.x);
            guardTimer -= dt;
            if (guardTimer <= 0f) SwapGuard();
            UpdateVisual(dt);
            Meters.SetBar("capsula", capsule.Normalized, StatusColors.Armor, !capsule.Broken || capsule.Regenerating);
            Meters.SetIcon("vulnerable", capsule.Broken && !capsule.Regenerating, StatusColors.Vulnerable, "!");
            actTime += dt;
            switch (act)
            {
                case Act.Normal:
                    Host.SetBrainActive(true);
                    scheduler.Tick(dt);
                    if (!scheduler.Ready || !PlayerAlive) break;
                    int id = scheduler.Pick();
                    if (id < 0) break;
                    pending = (Attack)id;
                    if (pending == Attack.Fragmentos) { Fragments(AttackCount("fragmentos", 6)); act = Act.Recover; actTime = 0f; break; }
                    Host.SetBrainActive(false);
                    act = Act.Windup;
                    actTime = 0f;
                    float w = AttackWindup(pending == Attack.Embestida ? "embestida" : "deslizamiento", Tuning.windup);
                    float y = pending == Attack.Embestida ? Center.y : GroundY + 0.3f;
                    Own(Telegraph.Line(new Vector2(transform.position.x, y), new Vector2(Host.ClampToArena(transform.position.x + facing * 9f), y), 0.45f, w, StatusColors.Warning));
                    break;
                case Act.Windup:
                    if (actTime < AttackWindup(pending == Attack.Embestida ? "embestida" : "deslizamiento", Tuning.windup)) break;
                    act = pending == Attack.Embestida ? Act.Charging : Act.Sliding;
                    actTime = 0f;
                    Sfx.EffectAt("Jugador_Dash", transform.position, 0.5f);
                    break;
                case Act.Charging:
                case Act.Sliding:
                    Dash(dt, act == Act.Sliding);
                    break;
                case Act.Recover:
                    if (Motor != null) Motor.SetHorizontalVelocity(0f);
                    if (actTime >= Tuning.recovery) { act = Act.Normal; actTime = 0f; }
                    break;
            }
        }

        private void SwapGuard()
        {
            guard = guard == Guard.Frontal ? Guard.Lateral : Guard.Frontal;
            guardTimer = guardSwap;
            if (!capsule.Broken)
                SayOnce("guardia", guard == Guard.Lateral
                    ? "Cambió su GUARDIA: ahora se cubre de los lados. ¡Pégale desde ARRIBA!"
                    : "Guardia FRONTAL: se cubre de frente. ¡Pégale por DETRÁS!");
        }

        private void Dash(float dt, bool slide)
        {
            float speed = (slide ? 13f : 10f) * Tuning.speedMultiplier;
            if (Motor != null) Motor.SetHorizontalVelocity(facing * speed);
            else transform.position += new Vector3(facing * speed * dt, 0f, 0f);
            Vector2 hit = slide ? new Vector2(transform.position.x, GroundY + 0.35f) : Center;
            float dmg = AttackDamage(slide ? "deslizamiento" : "embestida", Tuning.damage);
            bool landed = HurtPlayer(hit, slide ? 0.6f : 0.9f, dmg, slide ? 5f : 8f);
            float x = transform.position.x;
            bool edge = Host.HasLeashArea && (x <= Host.LeashFrom + 0.8f || x >= Host.LeashTo - 0.8f);
            if (landed || actTime >= (slide ? 0.75f : 0.9f) || edge || (Motor != null && !Motor.HasGroundAhead(0.8f)))
            {
                if (Motor != null) Motor.SetHorizontalVelocity(0f);
                act = Act.Recover;
                actTime = 0f;
            }
            if (slide) SayOnce("desliza", "¡Se DESLIZA! La cápsula resbalosa no deja que lo frenes: sáltalo.");
        }

        private void Fragments(int n)
        {
            for (int i = 0; i < n; i++)
            {
                float a = (15f + i * (150f / Mathf.Max(1, n - 1))) * Mathf.Deg2Rad;
                Own(PathogenShot.Fire(Center, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 7.5f, AttackDamage("fragmentos", 6f), CapsuleColor, 0.26f, 9f, 3f,
                    profile != null ? profile.visual.projectileSprite : null));
            }
            Sfx.EffectAt("Gas_Revienta", Center, 0.6f);
        }

        private void OnCapsuleBroke()
        {
            Fragments(AttackCount("fragmentos", 6));
            ParticleFX.Play(ParticleFX.Kind.Explosion, Center, CapsuleColor, 14);
            Sfx.EffectAt("Escudo_Rompe", Center, 0.8f);
            SayOnce("rota", "¡Le rompiste la CÁPSULA! Ahora está expuesto: dale con ANTIBIÓTICO antes de que se vuelva a formar.");
        }

        private void UpdateVisual(float dt)
        {
            if (ring == null) return;
            ring.gameObject.SetActive(!capsule.Broken || capsule.Regenerating);
            float k = capsule.Broken ? 0.4f : capsule.Normalized;
            ring.localScale = Vector3.one * (0.8f + 0.2f * k);
            Vector2 open = OpenDirection;
            float angle = Mathf.Atan2(open.y, open.x) * Mathf.Rad2Deg - 90f;
            opening.localRotation = Quaternion.RotateTowards(opening.localRotation, Quaternion.Euler(0f, 0f, angle), 360f * dt);
        }
    }
}
