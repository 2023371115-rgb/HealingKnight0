using HealingKnight.Core.Damage;
using HealingKnight.Gameplay.Audio;
using HealingKnight.Gameplay.Effects;
using HealingKnight.Gameplay.Enemies.Rules;
using HealingKnight.Gameplay.Hazards;
using HealingKnight.Gameplay.Level;
using HealingKnight.Gameplay.Player;
using UnityEngine;

namespace HealingKnight.Gameplay.Enemies
{
    /// <summary>
    /// N-01 CISTICERCO (minijefe del Cerebro): la larva de la tenia del cerdo (Taenia solium) alojada en el cerebro
    /// (neurocisticercosis), una de las causas más comunes de epilepsia adquirida en Latinoamérica.
    ///  - Fase 1 QUISTE: flota dentro de su quiste; la membrana (barra propia) lo protege: rómpela.
    ///  - Fase 2 REACCIÓN INFLAMATORIA: al morir la larva el cerebro se inflama: ondas inflamatorias, descargas
    ///    eléctricas y convulsiones del entorno (esquiva las descargas).
    ///  - Fase 3 COMBINADA: ataques del parásito (ganchos del escólex) + alteraciones neurológicas, más rápido.
    ///  - Tres medicamentos con efectos DISTINTOS (CysticercusRules): antiparasitario (lo daña, pero sube la
    ///    inflamación), antiinflamatorio (baja la inflamación, ondas más débiles) y anticonvulsivo (bloquea las
    ///    convulsiones y descargas un rato).
    /// Ataques: presión intracraneal, descarga eléctrica, convulsión y onda inflamatoria.
    /// </summary>
    public class CisticercoBoss : ProfiledMiniBoss
    {
        /// <summary>Carpeta de sus sonidos (Audio/Resources/SFX): burbuja de vidrio y agua a presión, chispas y ganchos.</summary>
        private const string Bank = "Jefe_Cisticerco";
        protected override string SoundBank => Bank;

        private enum Attack { Presion, Descarga, Convulsion, Onda, Ganchos }

        [SerializeField] private float hoverHeight = 3.4f;
        [SerializeField] private float membraneAntiparasiticBonus = 1.5f;

        private readonly CysticercusRules rules = new CysticercusRules();
        private ArmorPool membrane;
        private bool bombAbsorbed;   // la bomba de este golpe ya pasó por la membrana en Scale
        private Transform cyst, scolex;
        private SpriteRenderer cystFill, scolexFill;
        private AttackScheduler scheduler;
        private Attack current;
        private bool attacking;
        private float attackTime, attackWindup, convulsionTick;
        private int convulsionLeft;
        private float[] columns = new float[0];
        private Vector2 lungeDir;
        private bool hooksOut;

        public CysticercusRules Rules => rules;
        public ArmorPool Membrane => membrane;
        public bool MembraneIntact => membrane != null && !membrane.Broken;
        public override string StateName =>
            stage == Stage.Waiting ? "Esperando" : stage == Stage.Intro ? "Presentación" : stage == Stage.Dead ? "Vencido" :
            (phase == 1 ? "Quiste" : phase == 2 ? "Reacción inflamatoria" : "Combinada") + (attacking ? ":" + current : "");

        public override bool MeterVisible => stage == Stage.Fight;
        public override float Meter01 => phase == 1 ? (membrane != null ? membrane.Normalized : 1f) : rules.Inflammation01;
        public override string MeterLabel => phase == 1 ? "QUISTE" : "INFLAMACIÓN";
        public override Color MeterColor => phase == 1 ? StatusColors.Armor : StatusColors.Inflammation;

        protected override int ComputePhase() => (int)rules.Resolve(MembraneIntact, health.Health01);
        protected override string PhaseBanner(int newPhase) => newPhase == 2 ? "¡REACCIÓN INFLAMATORIA!" : newPhase == 3 ? "¡FASE COMBINADA!" : null;

        private static readonly Color CystColor = new Color(0.85f, 0.95f, 1f);
        private static readonly Color Larva = new Color(0.98f, 0.92f, 0.78f);
        private static readonly Color Spark = new Color(0.55f, 0.85f, 1f);

        protected override void Awake()
        {
            base.Awake();
            membrane = new ArmorPool(Tuning.resistance, 999f, 0f, 999f) { BombMultiplier = 3f, Passthrough = 0f };
            membrane.Broke += OnCystBurst;
            health.DamageScale = Scale;
        }

        // ---------------------------------------------------------------- arte provisional

        protected override void BuildArt()
        {
            cyst = new GameObject("Quiste").transform;
            cyst.SetParent(art, false);
            cyst.localPosition = new Vector3(0f, hoverHeight, 0f);
            Sprite shield = profile != null ? profile.visual.shieldSprite : null;
            if (shield != null) cystFill = CodeSprites.AddArt(cyst, shield, 3.6f, 9, Vector2.zero);
            else
            {
                CodeSprites.Add(cyst, CodeSprites.Glow, new Color(CystColor.r, CystColor.g, CystColor.b, 0.35f), 8, Vector2.zero, Vector2.one * 4.6f, "Brillo");
                cystFill = CodeSprites.Add(cyst, CodeSprites.Circle, new Color(CystColor.r, CystColor.g, CystColor.b, 0.4f), 9, Vector2.zero, Vector2.one * 3.6f, "Membrana");
                CodeSprites.Add(cyst, CodeSprites.Ring, new Color(1f, 1f, 1f, 0.8f), 10, Vector2.zero, Vector2.one * 3.6f, "Borde");
                CodeSprites.Add(cyst, CodeSprites.Circle, new Color(1f, 1f, 1f, 0.5f), 11, new Vector2(-0.8f, 0.9f), new Vector2(0.7f, 0.4f), "Reflejo");
            }
            scolex = new GameObject("Escolex").transform;
            scolex.SetParent(art, false);
            scolex.localPosition = new Vector3(0f, hoverHeight, 0f);
            Sprite custom = profile != null ? profile.visual.bodySprite : null;
            if (custom != null) scolexFill = CodeSprites.AddArt(scolex, custom, 1.6f, 13, Vector2.zero);
            else
            {
                scolexFill = CodeSprites.Add(scolex, CodeSprites.Circle, Larva, 13, Vector2.zero, new Vector2(1.3f, 1.1f), "Cabeza");
                for (int i = 0; i < 4; i++)   // ventosas
                {
                    float a = i * Mathf.PI / 2f + Mathf.PI / 4f;
                    CodeSprites.Add(scolex, CodeSprites.Circle, new Color(0.8f, 0.65f, 0.5f), 14, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.38f, Vector2.one * 0.28f, "Ventosa" + i);
                }
                for (int i = 0; i < 8; i++)   // corona de ganchos (rostelo)
                {
                    float a = i * Mathf.PI / 4f;
                    SpriteRenderer hook = CodeSprites.Add(scolex, CodeSprites.Square, new Color(0.6f, 0.5f, 0.4f), 12, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.68f, new Vector2(0.22f, 0.08f), "Gancho" + i);
                    hook.transform.localRotation = Quaternion.Euler(0f, 0f, i * 45f);
                }
                CodeSprites.Add(scolex, CodeSprites.Capsule, Larva, 12, new Vector2(0f, -0.85f), new Vector2(0.9f, 0.45f), "Cuello");
            }
            hurtbox.SetBox(new Vector2(0f, hoverHeight), new Vector2(3.2f, 3.2f));
            health.SetFlashRenderers(scolexFill);
        }

        protected override void Animate(float dt)
        {
            if (cyst == null) return;
            float bob = Mathf.Sin(age * 1.4f) * 0.35f;
            float swell = attacking && current == Attack.Presion ? Mathf.Clamp01(attackTime / Mathf.Max(0.1f, attackWindup)) * 0.18f : 0f;
            cyst.localPosition = new Vector3(0f, hoverHeight + bob, 0f);
            cyst.localScale = Vector3.one * (1f + Mathf.Sin(age * 2.2f) * 0.03f + swell);
            scolex.localPosition = new Vector3(0f, hoverHeight + bob, 0f);
            scolex.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(age * 3f) * 10f);
            hurtbox.SetBox(new Vector2(0f, hoverHeight + bob), MembraneIntact ? new Vector2(3.2f, 3.2f) : new Vector2(1.5f, 1.6f));
        }

        // ---------------------------------------------------------------- daño y medicamentos

        private float Scale(DamageInfo info)
        {
            if (!MembraneIntact) return 1f;
            // La membrana del quiste se lleva el golpe (el antiparasitario la daña más).
            MedicationEffect r = ResponseTo(info);
            bool antiparasitic = r != null && r.response == MedicationResponse.DamageOnly;   // en su perfil, el antiparasitario
            bombAbsorbed = info.fromBomb;
            membrane.Absorb(info.amount * (antiparasitic ? membraneAntiparasiticBonus : 1f), info.fromBomb);
            if (MembraneIntact) sfx.Play("Quiste_Golpe", 0.5f, 0.85f + 0.5f * (1f - membrane.Normalized));   // más agudo entre más cerca está de romperse
            return 0f;
        }

        protected override void OnBossHit(DamageInfo info, HitResult result)
        {
            bool alreadyAbsorbed = bombAbsorbed;
            bombAbsorbed = false;
            if (stage != Stage.Fight || info.sourceTeam != Team.Player) return;
            // Bomba de un medicamento que no le sirve: igual daña la membrana (una sola vez por golpe).
            if (!alreadyAbsorbed && MembraneIntact && info.fromBomb && result.outcome == HitOutcome.Resisted) membrane.Absorb(info.amount, true);
            MedicationEffect r = ResponseTo(info);
            if (r == null) return;
            switch (r.response)
            {
                case MedicationResponse.DamageOnly:   // antiparasitario
                    if (!MembraneIntact && result.Landed)
                    {
                        rules.OnAntiparasitic();
                        SayOnce("antiparasitario", "El ANTIPARASITARIO mata a la larva... y al morir el cerebro se INFLAMA más. Por eso se usa junto con antiinflamatorio.");
                    }
                    break;
                case MedicationResponse.ModifyState:   // antiinflamatorio
                    rules.OnAntiInflammatory();
                    ParticleFX.Play(ParticleFX.Kind.Sparkle, (Vector2)transform.position + Vector2.up * hoverHeight, new Color(1f, 0.8f, 0.6f), 10);
                    SayOnce("antiinflamatorio", "ANTIINFLAMATORIO: baja la inflamación y las ondas pegan menos. No mata al parásito.");
                    break;
                case MedicationResponse.BlockAbility:   // anticonvulsivo
                    rules.OnAnticonvulsant();
                    convulsionLeft = 0;
                    sfx.Cancel("CargaDescarga");
                    ParticleFX.Play(ParticleFX.Kind.Sparkle, (Vector2)transform.position + Vector2.up * hoverHeight, Spark, 10);
                    SayOnce("anticonvulsivo", "ANTICONVULSIVO: por un rato no hay convulsiones ni descargas. Tampoco mata al parásito.");
                    break;
            }
        }

        private void OnCystBurst()
        {
            ParticleFX.Play(ParticleFX.Kind.Explosion, (Vector2)transform.position + Vector2.up * hoverHeight, CystColor, 20);
            sfx.Play("Quiste_Rompe");
            ScreenFeedback.Blast(0.5f);
            if (cyst != null) cyst.gameObject.SetActive(false);
            Say("¡Se rompió el QUISTE! Al morir, la larva provoca INFLAMACIÓN en el cerebro: vienen ondas, descargas y convulsiones.");
        }

        // ---------------------------------------------------------------- pelea

        protected override void OnFightStart()
        {
            membrane.Refill();
            rules.Reset();
            if (cyst != null) cyst.gameObject.SetActive(true);
            scheduler = NewScheduler(1.4f);
            scheduler.Add((int)Attack.Presion, 1f, AttackCooldown("presion", 5f), () => phase == 1 || phase == 3);
            scheduler.Add((int)Attack.Onda, 1.1f, AttackCooldown("onda", 4.5f), () => phase >= 2);
            scheduler.Add((int)Attack.Descarga, 1f, AttackCooldown("descarga", 5f), () => phase >= 2 && rules.SeizuresAllowed);
            scheduler.Add((int)Attack.Convulsion, 0.7f, AttackCooldown("convulsion", 9f), () => phase >= 2 && rules.SeizuresAllowed);
            scheduler.Add((int)Attack.Ganchos, 1f, AttackCooldown("ganchos", 4f), () => phase == 3);
        }

        protected override void OnPhaseChanged(int newPhase)
        {
            attacking = false;
            convulsionLeft = 0;
            sfx.CancelAll();
            scheduler?.Delay(1.2f);
        }

        protected override void Fight(float dt)
        {
            rules.Tick(dt, (CysticercusRules.Phase)phase);
            meters.SetIcon("sin_convulsiones", !rules.SeizuresAllowed, StatusColors.Blocked, "AC");
            meters.SetIcon("antiinflamatorio", rules.AntiInflammatoryLeft > 0f, new Color(1f, 0.8f, 0.6f), "AI");
            // Flota despacio hacia Knight (en fase 1 lo empuja con el cuerpo).
            float target = PlayerAlive ? Mathf.Clamp(player.Position.x, arenaFrom + 2.5f, arenaTo - 2.5f) : ArenaMid;
            float speed = (phase == 1 ? 1.3f : 0.9f) * Tuning.speedMultiplier;
            if (!(attacking && current == Attack.Ganchos))
                transform.position = new Vector3(Mathf.MoveTowards(transform.position.x, target, speed * dt), floorY, 0f);
            ContactDamage((Vector2)transform.position + Vector2.up * hoverHeight, MembraneIntact ? 1.6f : 0.8f, AttackDamage("contacto", 8f));
            if (convulsionLeft > 0) ConvulsionUpdate(dt);
            if (attacking) { RunAttack(dt); return; }
            scheduler.Tick(dt);
            if (!scheduler.Ready) return;
            int id = scheduler.Pick(rules.AttackIntervalMultiplier * (phase == 3 ? 0.8f : 1f));
            if (id >= 0) StartAttack((Attack)id);
        }

        private void StartAttack(Attack a)
        {
            current = a;
            attacking = true;
            attackTime = 0f;
            attackWindup = AttackWindup(Key(a), Tuning.windup + 0.2f);
            hooksOut = false;
            // (en la convulsión el primer rayo cae un poco después de la señal: la carga termina cuando cae)
            sfx.Charge(a == Attack.Presion ? "CargaPresion" : a == Attack.Onda ? "CargaOnda" : a == Attack.Ganchos ? "CargaGanchos" : "CargaDescarga",
                a == Attack.Convulsion ? attackWindup + BoltWarning : attackWindup, 0.9f);
            Vector2 c = (Vector2)transform.position + Vector2.up * hoverHeight;
            switch (a)
            {
                case Attack.Presion:
                    Own(Telegraph.Circle(c, 2.6f, attackWindup, CystColor).gameObject);
                    break;
                case Attack.Onda:
                    Own(Telegraph.Line(new Vector2(arenaFrom, floorY + 0.2f), new Vector2(arenaTo, floorY + 0.2f), 0.3f, attackWindup, StatusColors.Inflammation).gameObject);
                    break;
                case Attack.Descarga:
                    int n = AttackCount("descarga", phase == 3 ? 4 : 3);
                    columns = new float[n];
                    for (int i = 0; i < n; i++)
                    {
                        columns[i] = i == 0 && PlayerAlive ? player.Position.x : Random.Range(arenaFrom + 1.5f, arenaTo - 1.5f);
                        Own(Telegraph.Column(columns[i], floorY, 9f, 1.1f, attackWindup, Spark).gameObject);
                    }
                    break;
                case Attack.Convulsion:
                    Own(Telegraph.Mark(transform, new Vector2(0f, hoverHeight + 2.4f), attackWindup, Spark, "!!").gameObject);
                    SayOnce("convulsion", "¡CONVULSIÓN! La actividad eléctrica del cerebro se desordena: viene una ráfaga de descargas. El ANTICONVULSIVO la bloquea.");
                    break;
                case Attack.Ganchos:
                    lungeDir = PlayerAlive ? (player.Motor.Center - c).normalized : Vector2.right;
                    Own(Telegraph.Line(c, c + lungeDir * 7f, 0.6f, attackWindup, StatusColors.Warning).gameObject);
                    break;
            }
        }

        private static string Key(Attack a) => a == Attack.Presion ? "presion" : a == Attack.Descarga ? "descarga" : a == Attack.Convulsion ? "convulsion" : a == Attack.Onda ? "onda" : "ganchos";

        private void RunAttack(float dt)
        {
            attackTime += dt;
            if (current == Attack.Ganchos && attackTime >= attackWindup)
            {
                // Ganchos del escólex: se lanza (dura 0.45 s).
                if (!hooksOut) { hooksOut = true; sfx.Play("Ganchos"); }
                transform.position += (Vector3)(new Vector2(lungeDir.x, 0f) * 12f * dt);
                transform.position = new Vector3(Mathf.Clamp(transform.position.x, arenaFrom + 2f, arenaTo - 2f), floorY, 0f);
                HurtPlayer((Vector2)transform.position + Vector2.up * hoverHeight, 1f, AttackDamage("ganchos", 11f), 7f);
                if (attackTime >= attackWindup + 0.45f) Finish();
                return;
            }
            if (attackTime < attackWindup) return;
            Vector2 c = (Vector2)transform.position + Vector2.up * hoverHeight;
            switch (current)
            {
                case Attack.Presion:
                    Own(RadialWave.Spawn(c, 8f, 7.5f, AttackDamage("presion", 7f), CystColor, 10f).gameObject);
                    sfx.Play("Presion", c);
                    ScreenFeedback.Blast(0.3f);
                    SayOnce("presion", "¡PRESIÓN INTRACRANEAL! El quiste ocupa espacio dentro del cráneo y empuja todo.");
                    break;
                case Attack.Onda:
                    float k = rules.WaveStrength;
                    float dmg = AttackDamage("onda", 9f) * k;
                    sfx.Play("Onda", 0.6f + 0.4f * Mathf.Clamp01(k));
                    PushWave.Spawn(transform.position.x + 1f, floorY, 1f, 7.5f, 0.8f + 0.7f * k, dmg, StatusColors.Inflammation, 0.2f, 8f);
                    PushWave.Spawn(transform.position.x - 1f, floorY, -1f, 7.5f, 0.8f + 0.7f * k, dmg, StatusColors.Inflammation, 0.2f, 8f);
                    break;
                case Attack.Descarga:
                    if (rules.SeizuresAllowed) foreach (float x in columns) Bolt(x);
                    break;
                case Attack.Convulsion:
                    if (rules.SeizuresAllowed) { convulsionLeft = AttackCount("convulsion", 4); convulsionTick = 0f; }
                    break;
            }
            Finish();
        }

        private void Finish()
        {
            attacking = false;
            scheduler.Delay(Tuning.recovery);
        }

        private void Bolt(float x)
        {
            ParticleFX.Electric(new Vector2(x, floorY + 2f), 10);
            sfx.Play("Descarga", new Vector2(x, floorY + 1f), 0.85f, convulsionLeft > 0 ? 1.15f : 1f);
            if (PlayerAlive && Mathf.Abs(player.Position.x - x) < 0.8f)
                HurtPlayer(new Vector2(player.Position.x, player.Motor.Center.y), 0.6f, AttackDamage("descarga", 10f), 5f);
        }

        /// <summary>Aviso de cada rayo de la convulsión.</summary>
        private const float BoltWarning = 0.45f;

        /// <summary>Convulsión: ráfaga de descargas rápidas (con aviso corto) y todo tiembla.</summary>
        private void ConvulsionUpdate(float dt)
        {
            if (!rules.SeizuresAllowed) { convulsionLeft = 0; return; }
            convulsionTick -= dt;
            if (convulsionTick > 0f) return;
            convulsionTick = 0.55f;
            convulsionLeft--;
            float x = PlayerAlive && convulsionLeft % 2 == 0 ? player.Position.x : Random.Range(arenaFrom + 1.5f, arenaTo - 1.5f);
            Own(Telegraph.Column(x, floorY, 9f, 1f, BoltWarning, Spark).gameObject);
            ScreenFeedback.Blast(0.15f);
            float captured = x;
            StartCoroutine(DelayedBolt(captured, BoltWarning));
        }

        private System.Collections.IEnumerator DelayedBolt(float x, float delay)
        {
            yield return new WaitForSeconds(delay);
            if (stage == Stage.Fight && rules.SeizuresAllowed) Bolt(x);
        }

        // ---------------------------------------------------------------- final y reinicio

        protected override void OnDefeated()
        {
            base.OnDefeated();
            StopAllCoroutines();
            convulsionLeft = 0;
            Say(profile != null && !string.IsNullOrEmpty(profile.lesson) ? profile.lesson :
                "La neurocisticercosis se contrae al tragar HUEVOS de Taenia solium (manos y verduras mal lavadas). Se trata con antiparasitario, antiinflamatorio y, si hay crisis, anticonvulsivo.");
        }

        protected override void OnResetFight()
        {
            base.OnResetFight();
            StopAllCoroutines();
            membrane.Refill();
            rules.Reset();
            attacking = false;
            convulsionLeft = 0;
            if (cyst != null) cyst.gameObject.SetActive(true);
        }
    }
}
