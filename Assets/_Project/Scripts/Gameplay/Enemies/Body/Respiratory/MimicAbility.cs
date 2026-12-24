using System.Collections.Generic;
using HealingKnight.Core.Damage;
using HealingKnight.Gameplay.Audio;
using HealingKnight.Gameplay.Effects;
using HealingKnight.Gameplay.Enemies.Rules;
using HealingKnight.Gameplay.Level;
using HealingKnight.Gameplay.Player;
using UnityEngine;

namespace HealingKnight.Gameplay.Enemies
{
    /// <summary>
    /// R-08 S. PYOGENES IMITADOR (élite de las Amígdalas). El estreptococo tiene proteínas que se parecen a las de tu
    /// cuerpo (mimetismo molecular): aquí se DISFRAZA de corazón de vida.
    ///  - Disfrazado se ve casi igual a un corazón de verdad, con diferencias SUTILES: no echa destellos, late a
    ///    destiempo y cada tanto se le ve la cadena de cocos (parpadeo morado). Si lo tocas, muerde; si le disparas, se
    ///    descubre.
    ///  - Genera COLONIAS pequeñas: corazones falsos que revientan en fiebre si los tocas.
    ///  - Ataques: onda de fiebre, infección faríngea (mancha en el piso) y proyectiles bacterianos en cadena.
    ///  - NODO: la faringitis por estreptococo se trata con antibiótico COMPLETO para evitar la fiebre reumática.
    /// </summary>
    public class MimicAbility : EliteAbility
    {
        public enum Mode { Disguised, Revealed }
        private enum Attack { Fiebre, Faringe, Cadena, Colonia, Disfraz }

        [SerializeField] private float revealDistance = 1.7f;
        [SerializeField] private int maxColonies = 3;

        private Mode mode = Mode.Disguised;
        private Transform disguise;
        private SpriteRenderer[] disguiseFills;
        private float age, attackTime, chainTimer;
        private int chainLeft;
        private Attack? pending;
        private AttackScheduler scheduler;
        private readonly List<FakePickup> colonies = new List<FakePickup>();

        public Mode CurrentMode => mode;
        public override bool HoldsIntro => mode == Mode.Disguised;
        public int ColoniesAlive { get { colonies.RemoveAll(c => c == null); return colonies.Count; } }
        public override string StateName => mode + (pending.HasValue ? ":" + pending.Value : "");

        private static readonly Color Tell = new Color(0.62f, 0.3f, 0.85f);
        private static readonly Color Fever = new Color(1f, 0.45f, 0.2f);

        public override void Begin()
        {
            scheduler = NewScheduler(1.4f);
            scheduler.Add((int)Attack.Fiebre, 1f, AttackCooldown("fiebre", 5f));
            scheduler.Add((int)Attack.Faringe, 1f, AttackCooldown("faringe", 6f));
            scheduler.Add((int)Attack.Cadena, 1.2f, AttackCooldown("cadena", 3.5f));
            scheduler.Add((int)Attack.Colonia, 0.7f, AttackCooldown("colonia", 8f), () => ColoniesAlive < maxColonies);
            scheduler.Add((int)Attack.Disfraz, 0.5f, AttackCooldown("disfraz", 12f), () => PlayerAlive && Mathf.Abs(PlayerX - transform.position.x) > 6f);
            BuildDisguise();
            Disguise();
        }

        private void BuildDisguise()
        {
            disguise = new GameObject("Disfraz").transform;
            disguise.SetParent(transform, false);
            disguise.localPosition = new Vector3(0f, 1.1f, 0f);
            Color line = new Color(0.25f, 0.02f, 0.08f), red = new Color(0.95f, 0.24f, 0.34f);
            CodeSprites.Add(disguise, CodeSprites.Glow, new Color(1f, 0.5f, 0.6f, 0.42f), 18, Vector2.zero, new Vector2(1.9f, 1.9f), "Brillo");
            CodeSprites.Add(disguise, CodeSprites.Circle, line, 19, new Vector2(-0.2f, 0.12f), new Vector2(0.56f, 0.56f), "BordeIzq");
            CodeSprites.Add(disguise, CodeSprites.Circle, line, 19, new Vector2(0.2f, 0.12f), new Vector2(0.56f, 0.56f), "BordeDer");
            SpriteRenderer tip = CodeSprites.Add(disguise, CodeSprites.Square, line, 19, new Vector2(0f, -0.1f), new Vector2(0.58f, 0.58f), "BordePunta");
            tip.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            SpriteRenderer l = CodeSprites.Add(disguise, CodeSprites.Circle, red, 20, new Vector2(-0.2f, 0.12f), new Vector2(0.46f, 0.46f), "Izq");
            SpriteRenderer r = CodeSprites.Add(disguise, CodeSprites.Circle, red, 20, new Vector2(0.2f, 0.12f), new Vector2(0.46f, 0.46f), "Der");
            SpriteRenderer p = CodeSprites.Add(disguise, CodeSprites.Square, red, 20, new Vector2(0f, -0.1f), new Vector2(0.48f, 0.48f), "Punta");
            p.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            disguiseFills = new[] { l, r, p };
        }

        private void Disguise()
        {
            mode = Mode.Disguised;
            pending = null;
            Host.SetBrainActive(false);
            Host.SetBodyShown(false);
            Host.SetMarksVisible(false);
            Meters.HideAll();
            if (disguise != null) disguise.gameObject.SetActive(true);
        }

        private void Reveal(bool bite)
        {
            if (mode == Mode.Revealed) return;
            mode = Mode.Revealed;
            if (disguise != null) disguise.gameObject.SetActive(false);
            Host.SetBodyShown(true);
            Host.SetMarksVisible(true);
            Host.AnnounceNow();
            ParticleFX.Play(ParticleFX.Kind.Burst, Center, Tell, 14);
            Sfx.EffectAt("Rabia_Chillido", Center, 0.5f);
            if (bite)
            {
                HurtPlayer(Center, revealDistance, AttackDamage("mordida", 12f), 7f);
                Own(RadialWave.Spawn(Center, 7f, 4.5f, 0f, Fever, 8f));
            }
            SayOnce("revelado", "¡Era un S. PYOGENES disfrazado de corazón! Fíjate: los corazones falsos no brillan con destellos, laten a destiempo y a ratos se les ve la cadena morada.");
        }

        protected override void OnHit(DamageInfo info, HitResult result)
        {
            if (info.sourceTeam == Team.Player && mode == Mode.Disguised) Reveal(false);
        }

        public override void IdleTick(float dt) => DisguisedUpdate(dt);

        public override void Tick(float dt)
        {
            if (!Alive) return;
            if (mode == Mode.Disguised) { DisguisedUpdate(dt); return; }
            if (chainLeft > 0) ChainUpdate(dt);
            if (pending.HasValue) { RunPending(dt); return; }
            Host.SetBrainActive(true);
            scheduler.Tick(dt);
            if (!scheduler.Ready || !PlayerAlive) return;
            int id = scheduler.Pick();
            if (id >= 0) StartAttack((Attack)id);
        }

        private void DisguisedUpdate(float dt)
        {
            age += dt;
            if (disguise == null) return;
            // Late a destiempo y cada tanto deja ver su cadena (las "diferencias sutiles").
            disguise.localPosition = new Vector3(0f, 1.1f + Mathf.Sin(age * 2f) * 0.15f + Mathf.Sin(age * 4.7f) * 0.05f, 0f);
            bool tell = Mathf.Repeat(age, 1.9f) < 0.16f;
            Color red = new Color(0.95f, 0.24f, 0.34f);
            foreach (SpriteRenderer s in disguiseFills) if (s != null) s.color = tell ? Tell : red;
            if (!PlayerAlive) return;
            if (Vector2.Distance(Player.Motor.Center, (Vector2)disguise.position) <= revealDistance) Reveal(true);
        }

        // ---------------------------------------------------------------- ataques

        private void StartAttack(Attack a)
        {
            if (a == Attack.Disfraz)
            {
                ParticleFX.Play(ParticleFX.Kind.Smoke, Center, Tell, 12);
                Disguise();
                SayOnce("disfraz", "¡Se volvió a disfrazar de corazón! Mira bien antes de recogerlo.");
                return;
            }
            Host.SetBrainActive(false);
            pending = a;
            attackTime = 0f;
            float w = AttackWindup(Key(a), Tuning.windup);
            if (a == Attack.Faringe && PlayerAlive) Own(Telegraph.Line(new Vector2(PlayerX - 2f, GroundY + 0.15f), new Vector2(PlayerX + 2f, GroundY + 0.15f), 0.35f, w, Fever));
            else Own(Telegraph.Mark(transform, new Vector2(0f, Host.BarTop + 0.9f), w, a == Attack.Fiebre ? Fever : StatusColors.Warning, "!"));
        }

        private static string Key(Attack a) => a == Attack.Fiebre ? "fiebre" : a == Attack.Faringe ? "faringe" : a == Attack.Cadena ? "cadena" : "colonia";

        private void RunPending(float dt)
        {
            attackTime += dt;
            Attack a = pending.Value;
            if (attackTime < AttackWindup(Key(a), Tuning.windup)) return;
            switch (a)
            {
                case Attack.Fiebre:
                    Own(RadialWave.Spawn(Center, 6.5f, 6f, AttackDamage("fiebre", 8f), Fever));
                    SayOnce("fiebre", "¡Onda de FIEBRE! La faringitis por estreptococo da fiebre alta y dolor de garganta.");
                    break;
                case Attack.Faringe:
                    if (HazardCloud.Count("faringe", this) < 2)
                        Own(HazardCloud.Spawn("faringe", HazardCloud.Shape.FloorPatch, new Vector2(Host.ClampToArena(PlayerX), GroundY), new Vector2(2f, 0.5f),
                            new Color(0.95f, 0.3f, 0.3f), AttackDamage("faringe", 5f), 0.7f, Tuning.effectDuration + 2f, this));
                    break;
                case Attack.Cadena:
                    chainLeft = AttackCount("cadena", 3);
                    chainTimer = 0f;
                    break;
                case Attack.Colonia:
                    SpawnColony();
                    break;
            }
            pending = null;
            scheduler.Delay(Tuning.recovery);
        }

        /// <summary>Proyectiles bacterianos en cadena (uno tras otro, como su cadena de cocos).</summary>
        private void ChainUpdate(float dt)
        {
            chainTimer -= dt;
            if (chainTimer > 0f) return;
            chainTimer = 0.18f;
            chainLeft--;
            Vector2 v = DirToPlayer(Center) * 8.5f;
            Own(PathogenShot.Fire(Center, v, AttackDamage("cadena", 6f), Tell, 0.3f, 0f, 3f, profile != null ? profile.visual.projectileSprite : null));
        }

        private void SpawnColony()
        {
            float side = Random.value < 0.5f ? -1f : 1f;
            Vector2 at = new Vector2(Host.ClampToArena(transform.position.x + side * Random.Range(2.5f, 4.5f)), GroundY + 1.1f);
            FakePickup f = FakePickup.Spawn(at, Tell, 20f, p =>
            {
                Hurt(p, AttackDamage("colonia", 6f));
                Own(RadialWave.Spawn(at, 6f, 2.5f, 0f, Fever, 6f));
                SayOnce("colonia", "¡Era una COLONIA de estreptococo, no un corazón! Revienta las que veas con un disparo.");
            });
            colonies.Add(f);
            Own(f);
        }

        private void Hurt(PlayerController p, float damage)
        {
            Combat.Hurtbox box = p.GetComponent<Combat.Hurtbox>();
            if (box == null) return;
            DamageInfo info = DamageInfo.Create(damage, DamageKind.Contact, Team.Enemy, p.Motor.Center);
            info.knockback = 4f;
            box.Damageable.ApplyDamage(info);
        }

        protected override void OnDied()
        {
            foreach (FakePickup c in colonies) if (c != null) c.Pop();
            colonies.Clear();
            Say(profile != null && !string.IsNullOrEmpty(profile.lesson) ? profile.lesson :
                "La faringitis por estreptococo se trata con antibiótico COMPLETO (aunque ya te sientas bien): así se evita la FIEBRE REUMÁTICA, que puede dañar las válvulas del corazón.");
        }

        protected override void OnCleanup()
        {
            if (Host != null) { Host.SetBodyShown(true); Host.SetMarksVisible(true); }
        }
    }
}
