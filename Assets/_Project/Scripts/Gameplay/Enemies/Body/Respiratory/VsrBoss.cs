using System.Collections.Generic;
using HealingKnight.Core.Combat;
using HealingKnight.Core.Damage;
using HealingKnight.Gameplay.Audio;
using HealingKnight.Gameplay.Combat;
using HealingKnight.Gameplay.Effects;
using HealingKnight.Gameplay.Enemies.Rules;
using HealingKnight.Gameplay.Hazards;
using HealingKnight.Gameplay.Level;
using UnityEngine;

namespace HealingKnight.Gameplay.Enemies
{
    /// <summary>
    /// R-05 VSR, VIRUS SINCITIAL RESPIRATORIO (minijefe de los Pulmones). Su nombre viene de lo que hace: FUSIONA
    /// células en SINCITIOS (una célula gigante con muchos núcleos). Es la causa más común de bronquiolitis en bebés.
    ///  - Empieza con células infectadas SUELTAS que buscan juntarse. Si dos se tocan un rato, se FUSIONAN: un grupo
    ///    más grande con la VIDA COMPARTIDA (FusionPool) y ataques nuevos según cuántas se juntaron.
    ///  - Con suficiente daño el sincitio se FRAGMENTA otra vez (y suelta viriones).
    ///  - Fases: individuos → fusión de 2 → fusión múltiple. Hay que impedir que se junten: cada golpe las separa.
    ///  - El ANTIVIRAL aquí representa FRENAR LA PROPAGACIÓN (la célula golpeada deja de buscar fusión un rato). En la
    ///    vida real casi siempre se trata con soporte (oxígeno, líquidos); no hay un antiviral para todos los casos.
    /// Ataques: golpe de masa sincitial, onda de choque, embestida y fragmentación viral.
    /// </summary>
    public class VsrBoss : ProfiledMiniBoss
    {
        /// <summary>Carpeta de sus sonidos (Audio/Resources/SFX): células de gelatina que se pegan y se despegan.</summary>
        private const string Bank = "Jefe_VSR";
        protected override string SoundBank => Bank;

        private enum Action { None, SlamWindup, ChargeWindup, Charging, WaveWindup, Recover }

        private sealed class GroupState
        {
            public Vector2 pos, vel;
            public float fuseTime, attackTimer = 2f, actionTime, inhibitedUntil, facing = 1f, hop;
            public int fuseWith = -1;
            public Action action;
            public SpriteRenderer membrane;
        }

        [SerializeField] private int unitCount = 4;
        [SerializeField] private float fuseTime = 1.4f;
        [SerializeField] private float splitFraction = 0.35f;
        [SerializeField] private int maxGroupSize = 4;

        private FusionPool pool;
        private readonly Dictionary<int, SyncytialUnit> units = new Dictionary<int, SyncytialUnit>();
        private readonly Dictionary<int, GroupState> groups = new Dictionary<int, GroupState>();
        private readonly Dictionary<int, Vector2> unitStart = new Dictionary<int, Vector2>();
        private readonly List<int> scratch = new List<int>();
        private readonly List<int> fuseIds = new List<int>();
        private int absorbed;
        private float absorbTimer = 5f;

        public FusionPool Pool => pool;
        public int LargestGroup => pool != null ? pool.LargestGroupSize : 0;
        public int FusionsCount { get; private set; }
        public int SplitsCount { get; private set; }

        public override string StateName =>
            stage == Stage.Waiting ? "Esperando" : stage == Stage.Intro ? "Presentación" : stage == Stage.Dead ? "Vencido" :
            LargestGroup <= 1 ? "Individuos" : LargestGroup == 2 ? "Fusión de 2" : "Fusión múltiple";

        public override bool MeterVisible => stage == Stage.Fight;
        public override float Meter01 => maxGroupSize > 1 ? (LargestGroup - 1) / (float)(maxGroupSize - 1) : 0f;
        public override string MeterLabel => "FUSIÓN";
        public override Color MeterColor => StatusColors.Fusion;

        protected override int ComputePhase() => Mathf.Clamp(LargestGroup, 1, 3);
        protected override string PhaseBanner(int newPhase) => newPhase == 2 ? "¡FUSIÓN!" : newPhase == 3 ? "¡SINCITIO GIGANTE!" : null;

        private static readonly Color CellColor = new Color(0.55f, 0.75f, 0.95f);
        private static readonly Color VirusColor = new Color(0.7f, 0.45f, 1f);

        protected override void Awake()
        {
            base.Awake();
            if (hurtbox != null) hurtbox.enabled = false;   // el controlador no se golpea: se golpean las células
            BuildUnits();
        }

        protected override void BuildArt()
        {
            CodeSprites.Add(art, CodeSprites.Glow, new Color(VirusColor.r, VirusColor.g, VirusColor.b, 0.2f), 4, new Vector2(0f, 0.2f), new Vector2(8f, 1.2f), "Mancha");
        }

        private void BuildUnits()
        {
            pool = new FusionPool { SplitFraction = splitFraction, MaxGroupSize = maxGroupSize };
            pool.Fused += OnFused;
            pool.Split += OnSplit;
            pool.GroupDied += OnGroupDied;
            float total = health.Data != null ? health.Data.maxHealth : 320f;
            float each = total / Mathf.Max(1, unitCount);
            for (int i = 0; i < unitCount; i++)
            {
                int id = pool.AddUnit(each);
                float x = transform.position.x + (i - (unitCount - 1) * 0.5f) * 3.2f;
                Vector2 at = new Vector2(x, floorY + 0.7f);
                unitStart[id] = at;
                units[id] = MakeUnit(id, at);
            }
            foreach (FusionPool.Group g in pool.Groups) groups[g.Id] = new GroupState { pos = PositionOf(g), facing = 1f };
        }

        private SyncytialUnit MakeUnit(int id, Vector2 at)
        {
            var go = new GameObject("CelulaInfectada_" + id);
            go.transform.SetParent(transform, true);
            go.transform.position = at;
            Sprite custom = profile != null ? profile.visual.bodySprite : null;
            SpriteRenderer body;
            if (custom != null) body = CodeSprites.AddArt(go.transform, custom, 1.3f, 12, Vector2.zero);
            else
            {
                CodeSprites.Add(go.transform, CodeSprites.Circle, Color.Lerp(CellColor, Color.black, 0.5f), 11, Vector2.zero, Vector2.one * 1.36f, "Contorno");
                body = CodeSprites.Add(go.transform, CodeSprites.Circle, CellColor, 12, Vector2.zero, Vector2.one * 1.2f, "Celula");
                CodeSprites.Add(go.transform, CodeSprites.Circle, VirusColor, 13, new Vector2(-0.1f, -0.05f), Vector2.one * 0.42f, "Nucleo");
                CodeSprites.Add(go.transform, CodeSprites.Circle, Color.white, 14, new Vector2(0.25f, 0.22f), Vector2.one * 0.24f, "Ojo");
                CodeSprites.Add(go.transform, CodeSprites.Circle, Color.black, 15, new Vector2(0.28f, 0.2f), Vector2.one * 0.11f, "Pupila");
            }
            SyncytialUnit u = go.AddComponent<SyncytialUnit>();
            u.Bind(this, id, body);
            Hurtbox box = go.AddComponent<Hurtbox>();
            box.SetBox(Vector2.zero, Vector2.one * 1.2f);
            return u;
        }

        public bool UnitAlive(int unitId) => pool != null && pool.IsAlive(unitId);

        private Vector2 PositionOf(FusionPool.Group g)
        {
            Vector2 sum = Vector2.zero;
            int n = 0;
            foreach (int u in g.Members)
                if (units.TryGetValue(u, out SyncytialUnit su) && su != null) { sum += (Vector2)su.transform.position; n++; }
            return n > 0 ? sum / n : (Vector2)transform.position;
        }

        private static float Radius(int size) => 0.6f + 0.42f * Mathf.Sqrt(Mathf.Max(1, size));

        // ---------------------------------------------------------------- daño (vida compartida del grupo)

        public HitResult DamageUnit(SyncytialUnit unit, DamageInfo info)
        {
            if (stage != Stage.Fight || info.sourceTeam != Team.Player || pool == null) return HitResult.Ignored;
            FusionPool.Group g = pool.GroupOf(unit.UnitId);
            if (g == null || !g.Alive) return HitResult.Ignored;
            Effectiveness eff = Effectiveness.Effective;
            float amount = info.amount;
            if (info.medication != null && health.Table != null && health.Data != null)
            {
                eff = health.Data.Evaluate(health.Table, info.medication);
                amount *= health.Table.GetMultiplier(eff);
            }
            else if (info.kind == DamageKind.Melee && health.Data != null) amount *= health.Data.meleeDamageTakenMultiplier;

            GroupState gs = State(g);
            gs.fuseTime = 0f;   // golpearlas las separa
            gs.fuseWith = -1;
            Vector2 away = ((Vector2)unit.transform.position - info.sourcePosition);
            gs.vel += new Vector2(Mathf.Sign(away.x == 0f ? 1f : away.x) * 3.5f, 0f);
            MedicationEffect r = ResponseTo(info);
            if (r != null && r.response == MedicationResponse.ReduceSpread)
            {
                gs.inhibitedUntil = Time.time + (r.duration > 0f ? r.duration : 5f);
                SayOnce("antiviral", "Aquí el antiviral representa FRENAR LA PROPAGACIÓN: esa célula deja de buscar a las otras un rato. " +
                    "(En la vida real el VSR casi siempre se trata con soporte: oxígeno y líquidos.)");
            }
            if (info.fromBomb) ScatterAround(unit.transform.position, 4.5f);
            if (amount <= 0f)
            {
                Flash(unit, new Color(0.55f, 0.55f, 0.55f));
                return new HitResult { outcome = HitOutcome.Resisted, effectiveness = eff };
            }
            float dealt = pool.Damage(unit.UnitId, amount);
            Flash(unit, Color.white);
            ParticleFX.Hit(unit.transform.position, info.medication != null ? info.medication.color : Color.white);
            bool killed = !pool.IsAlive(unit.UnitId);
            return new HitResult { outcome = killed ? HitOutcome.Killed : HitOutcome.Damaged, effectiveness = eff, damageDealt = dealt };
        }

        private void Flash(SyncytialUnit u, Color c)
        {
            if (u == null || u.Body == null) return;
            u.Body.color = c;
        }

        /// <summary>Una bomba avienta a todas las células cercanas (rompe los intentos de fusión).</summary>
        private void ScatterAround(Vector2 at, float radius)
        {
            foreach (KeyValuePair<int, GroupState> kv in groups)
            {
                Vector2 d = kv.Value.pos - at;
                if (d.magnitude > radius) continue;
                kv.Value.vel += new Vector2(Mathf.Sign(d.x == 0f ? 1f : d.x) * 6f, 0f);
                kv.Value.fuseTime = 0f;
                kv.Value.fuseWith = -1;
            }
        }

        // ---------------------------------------------------------------- eventos de la fusión

        private void OnFused(FusionPool.Group g)
        {
            FusionsCount++;
            Vector2 p = PositionOf(g);
            if (groups.TryGetValue(g.Id, out GroupState kept))
            {
                kept.pos = p;
                kept.fuseTime = 0f;
                kept.fuseWith = -1;
                kept.action = Action.None;
                kept.attackTimer = 1.6f;
            }
            else groups[g.Id] = new GroupState { pos = p, attackTimer = 1.6f };
            PruneStates();
            HushCharges();
            ParticleFX.Play(ParticleFX.Kind.Sparkle, p, VirusColor, 14);
            sfx.Play("Fusiona", p, 1f, 1.15f - 0.12f * g.Size);   // más grave entre más grande
            SayOnce("fusion", "¡Se FUSIONARON en un SINCITIO! Ahora comparten la vida y pegan más fuerte. Sepáralas a golpes antes de que se junten más.");
        }

        private void OnSplit(FusionPool.Group old, List<FusionPool.Group> parts)
        {
            SplitsCount++;
            Vector2 c = groups.TryGetValue(old.Id, out GroupState os) ? os.pos : PositionOf(old);
            groups.Remove(old.Id);
            if (os != null && os.membrane != null) Destroy(os.membrane.gameObject);
            for (int i = 0; i < parts.Count; i++)
            {
                float side = (i - (parts.Count - 1) * 0.5f);
                groups[parts[i].Id] = new GroupState { pos = c + new Vector2(side * 1.2f, 0f), vel = new Vector2(side * 5f, 0f), attackTimer = 2.5f, inhibitedUntil = Time.time + 2.5f };
            }
            HushCharges();
            // Fragmentación viral: al romperse suelta viriones.
            int n = AttackCount("fragmentacion", 6);
            for (int i = 0; i < n; i++)
            {
                float a = (25f + i * (130f / Mathf.Max(1, n - 1))) * Mathf.Deg2Rad;
                Own(PathogenShot.Fire(c + Vector2.up * 0.6f, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 7f, AttackDamage("fragmentacion", 6f), VirusColor, 0.26f, 9f, 3f).Sound(Bank, "Virion_Choca").gameObject);
            }
            sfx.Play("Separa", c);
            SayOnce("fragmenta", "¡El sincitio se FRAGMENTÓ! Mantenlas separadas.");
        }

        private void OnGroupDied(FusionPool.Group g)
        {
            foreach (int u in g.Members)
                if (units.TryGetValue(u, out SyncytialUnit su) && su != null)
                {
                    ParticleFX.Burst(su.transform.position, CellColor, 1.2f);
                    sfx.Play("Celula_Truena", su.transform.position, 0.9f);
                    su.gameObject.SetActive(false);
                }
            if (groups.TryGetValue(g.Id, out GroupState gs) && gs.membrane != null) Destroy(gs.membrane.gameObject);
            groups.Remove(g.Id);
            HushCharges();
        }

        /// <summary>Al juntarse, separarse o morir una célula que estaba cargando, su sonido de carga se corta (si ninguna otra carga lo mismo).</summary>
        private void HushCharges()
        {
            bool slam = false, charge = false, wave = false;
            foreach (GroupState s in groups.Values)
            {
                slam |= s.action == Action.SlamWindup;
                charge |= s.action == Action.ChargeWindup;
                wave |= s.action == Action.WaveWindup;
            }
            if (!slam) sfx.Cancel("CargaGolpe");
            if (!charge) sfx.Cancel("CargaEmbiste");
            if (!wave) sfx.Cancel("CargaOnda");
        }

        /// <summary>Borra los estados (y su membrana) de grupos que ya no existen: nada queda huérfano.</summary>
        private void PruneStates()
        {
            scratch.Clear();
            foreach (KeyValuePair<int, GroupState> kv in groups) if (FindGroup(kv.Key) == null) scratch.Add(kv.Key);
            foreach (int id in scratch)
            {
                if (groups[id].membrane != null) Destroy(groups[id].membrane.gameObject);
                groups.Remove(id);
            }
        }

        private GroupState State(FusionPool.Group g)
        {
            if (!groups.TryGetValue(g.Id, out GroupState gs))
            {
                gs = new GroupState { pos = PositionOf(g) };
                groups[g.Id] = gs;
            }
            return gs;
        }

        // ---------------------------------------------------------------- pelea

        protected override void Idle(float dt)
        {
            foreach (KeyValuePair<int, SyncytialUnit> kv in units)
            {
                if (kv.Value == null || !unitStart.TryGetValue(kv.Key, out Vector2 home)) continue;
                kv.Value.transform.position = home + Vector2.up * (Mathf.Sin(age * 2f + kv.Key) * 0.12f);
            }
        }

        protected override void OnFightStart()
        {
            SayOnce("intro", "VSR: sus células infectadas se quieren JUNTAR. ¡No las dejes! Cada golpe las separa.");
        }

        protected override void Fight(float dt)
        {
            if (pool.AllDead) { health.Kill(); return; }
            AbsorbCommons(dt);
            foreach (FusionPool.Group g in new List<FusionPool.Group>(pool.Groups))
            {
                if (!g.Alive) continue;
                GroupState gs = State(g);
                UpdateGroup(g, gs, dt);
            }
            CheckFusions(dt);
            PlaceUnits(dt);
            health.SetHealth01(pool.TotalMax > 0f ? pool.TotalHp / pool.TotalMax : 0f);
            if (pool.AllDead) health.Kill();
        }

        private void UpdateGroup(FusionPool.Group g, GroupState gs, float dt)
        {
            float r = Radius(g.Size);
            gs.actionTime += dt;
            bool inhibited = Time.time < gs.inhibitedUntil;
            // Movimiento: busca al grupo compatible más cercano (si no está inhibido) o se acerca a Knight.
            if (gs.action == Action.None || gs.action == Action.Recover)
            {
                float targetX = PlayerAlive ? player.Position.x : ArenaMid;
                gs.fuseWith = -1;
                if (!inhibited && EnemyInteractionSettings.Enabled(InteractionKind.VsrFusion))
                {
                    float best = float.MaxValue;
                    foreach (FusionPool.Group o in pool.Groups)
                    {
                        if (o == g || !o.Alive || g.Size + o.Size > maxGroupSize) continue;
                        GroupState os = State(o);
                        if (Time.time < os.inhibitedUntil) continue;
                        float d = Mathf.Abs(os.pos.x - gs.pos.x);
                        if (d < best) { best = d; targetX = os.pos.x; gs.fuseWith = o.Id; }
                    }
                }
                float speed = (inhibited ? 0.8f : 1.8f) * Tuning.speedMultiplier / Mathf.Sqrt(g.Size);
                gs.vel.x = Mathf.MoveTowards(gs.vel.x, Mathf.Sign(targetX - gs.pos.x) * speed, dt * 6f);
                if (gs.action == Action.Recover && gs.actionTime >= Tuning.recovery) gs.action = Action.None;
            }
            gs.vel.x = Mathf.MoveTowards(gs.vel.x, 0f, dt * 2f);
            if (gs.action != Action.Charging) gs.pos.x += gs.vel.x * dt;
            gs.pos.x = Mathf.Clamp(gs.pos.x, arenaFrom + r + 0.4f, arenaTo - r - 0.4f);
            gs.hop = g.Size == 1 ? Mathf.Abs(Mathf.Sin(age * 3f + g.Id)) * 0.5f : 0f;
            gs.pos.y = floorY + r + gs.hop;
            if (PlayerAlive) gs.facing = Mathf.Sign(player.Position.x - gs.pos.x);

            ContactDamage(gs.pos, r * 0.9f, AttackDamage("contacto", 6f) + 3f * (g.Size - 1));
            UpdateMembrane(g, gs, r);
            UpdateAttacks(g, gs, r, dt);
        }

        private void UpdateMembrane(FusionPool.Group g, GroupState gs, float r)
        {
            if (g.Size <= 1)
            {
                if (gs.membrane != null) { Destroy(gs.membrane.gameObject); gs.membrane = null; }
                return;
            }
            if (gs.membrane == null)
                gs.membrane = CodeSprites.Add(transform, CodeSprites.Circle, new Color(VirusColor.r, VirusColor.g, VirusColor.b, 0.35f), 10, Vector2.zero, Vector2.one, "Sincitio");
            gs.membrane.transform.position = gs.pos;
            float pulse = 1f + Mathf.Sin(age * 4f) * 0.04f;
            gs.membrane.transform.localScale = Vector3.one * r * 2.3f * pulse;
        }

        private void UpdateAttacks(FusionPool.Group g, GroupState gs, float r, float dt)
        {
            switch (gs.action)
            {
                case Action.None:
                    gs.attackTimer -= dt;
                    if (gs.attackTimer > 0f || !PlayerAlive) return;
                    gs.attackTimer = Tuning.attackInterval * (g.Size >= 3 ? 0.8f : 1f) + Random.Range(0f, 0.8f);
                    StartGroupAttack(g, gs, r);
                    break;
                case Action.SlamWindup:
                    if (gs.actionTime < AttackWindup("golpe", Tuning.windup)) return;
                    Vector2 at = gs.pos + new Vector2(gs.facing * (r + 0.6f), -r * 0.4f);
                    HurtPlayer(at, 1.2f + 0.2f * g.Size, AttackDamage("golpe", 12f) + 2f * g.Size, 8f);
                    ParticleFX.Play(ParticleFX.Kind.Burst, at, VirusColor, 10);
                    sfx.Play("GolpeMasa", at, 1f, 1.12f - 0.08f * g.Size);
                    ScreenFeedback.Blast(0.25f);
                    gs.action = Action.Recover; gs.actionTime = 0f;
                    break;
                case Action.ChargeWindup:
                    if (gs.actionTime < AttackWindup("embestida", Tuning.windup)) return;
                    gs.action = Action.Charging; gs.actionTime = 0f;
                    sfx.Play("Embiste", gs.pos);
                    break;
                case Action.Charging:
                    gs.pos.x += gs.facing * 9f * Tuning.speedMultiplier * dt;
                    if (HurtPlayer(gs.pos, r, AttackDamage("embestida", 11f) + 2f * g.Size, 9f) || gs.actionTime > 0.8f ||
                        gs.pos.x <= arenaFrom + r + 0.5f || gs.pos.x >= arenaTo - r - 0.5f)
                    { gs.action = Action.Recover; gs.actionTime = 0f; }
                    break;
                case Action.WaveWindup:
                    if (gs.actionTime < AttackWindup("onda", Tuning.windup + 0.2f)) return;
                    float dmg = AttackDamage("onda", 10f);
                    PushWave.Spawn(gs.pos.x + 1f, floorY, 1f, 8f, 1.3f, dmg, VirusColor, 0.2f, 8f);
                    PushWave.Spawn(gs.pos.x - 1f, floorY, -1f, 8f, 1.3f, dmg, VirusColor, 0.2f, 8f);
                    sfx.Play("Onda", gs.pos);
                    gs.action = Action.Recover; gs.actionTime = 0f;
                    break;
            }
        }

        private void StartGroupAttack(FusionPool.Group g, GroupState gs, float r)
        {
            gs.actionTime = 0f;
            if (g.Size == 1)
            {
                // Individuo: escupe una gotita en arco.
                Lob.Throw(gs.pos + Vector2.up * 0.5f, player.Motor.Center, 0.9f, AttackDamage("escupitajo", 5f), CellColor, 0.32f, null).Sound(Bank, "Gota_Cae");
                sfx.Play("Escupe", gs.pos, 0.7f);
                gs.action = Action.Recover;
                return;
            }
            int roll = Random.Range(0, g.Size >= 3 ? 3 : 2);
            float windup = Tuning.windup;
            sfx.Charge(roll == 0 ? "CargaGolpe" : roll == 1 ? "CargaEmbiste" : "CargaOnda",
                roll == 0 ? AttackWindup("golpe", windup) : roll == 1 ? AttackWindup("embestida", windup) : AttackWindup("onda", windup + 0.2f), 0.85f);
            if (roll == 0)
            {
                gs.action = Action.SlamWindup;
                Own(Telegraph.Circle(gs.pos + new Vector2(gs.facing * (r + 0.6f), -r * 0.4f), 1.2f + 0.2f * g.Size, AttackWindup("golpe", windup), VirusColor).gameObject);
            }
            else if (roll == 1)
            {
                gs.action = Action.ChargeWindup;
                Own(Telegraph.Line(gs.pos, gs.pos + new Vector2(gs.facing * 7f, 0f), r, AttackWindup("embestida", windup), StatusColors.Warning).gameObject);
            }
            else
            {
                gs.action = Action.WaveWindup;
                Own(Telegraph.Line(new Vector2(gs.pos.x - 8f, floorY + 0.2f), new Vector2(gs.pos.x + 8f, floorY + 0.2f), 0.3f, AttackWindup("onda", windup + 0.2f), VirusColor).gameObject);
                SayOnce("onda", "¡Sincitio gigante! Su ONDA DE CHOQUE corre por el piso: brinca.");
            }
        }

        /// <summary>Dos grupos tocándose un rato se fusionan.</summary>
        private void CheckFusions(float dt)
        {
            if (!EnemyInteractionSettings.Enabled(InteractionKind.VsrFusion)) return;
            fuseIds.Clear();
            foreach (KeyValuePair<int, GroupState> kv in groups) fuseIds.Add(kv.Key);
            foreach (int id in fuseIds)
            {
                if (!groups.TryGetValue(id, out GroupState gs) || gs.fuseWith < 0 || !groups.TryGetValue(gs.fuseWith, out GroupState os)) continue;
                FusionPool.Group a = FindGroup(id), b = FindGroup(gs.fuseWith);
                if (a == null || b == null) { gs.fuseTime = 0f; continue; }
                float touch = Radius(a.Size) + Radius(b.Size) + 0.2f;
                if (Mathf.Abs(gs.pos.x - os.pos.x) > touch) { gs.fuseTime = Mathf.Max(0f, gs.fuseTime - dt); continue; }
                gs.fuseTime += dt;
                if (gs.fuseTime < fuseTime) continue;
                pool.Fuse(a.Members[0], b.Members[0]);
            }
        }

        private FusionPool.Group FindGroup(int groupId)
        {
            foreach (FusionPool.Group g in pool.Groups) if (g.Id == groupId && g.Alive) return g;
            return null;
        }

        private void PlaceUnits(float dt)
        {
            foreach (FusionPool.Group g in pool.Groups)
            {
                if (!g.Alive || !groups.TryGetValue(g.Id, out GroupState gs)) continue;
                float r = Radius(g.Size) - 0.55f;
                float scale = 1f + 0.12f * (g.Size - 1);
                for (int i = 0; i < g.Members.Count; i++)
                {
                    if (!units.TryGetValue(g.Members[i], out SyncytialUnit su) || su == null) continue;
                    float a = i * Mathf.PI * 2f / g.Members.Count + age * 0.6f;
                    Vector2 target = g.Size == 1 ? gs.pos : gs.pos + new Vector2(Mathf.Cos(a), Mathf.Sin(a) * 0.8f) * r;
                    su.transform.position = Vector2.Lerp(su.transform.position, target, Mathf.Clamp01(dt * 10f));
                    su.transform.localScale = Vector3.one * scale;
                    if (su.Body != null && su.Body.color != CellColor) su.Body.color = Color.Lerp(su.Body.color, CellColor, dt * 8f);
                }
            }
        }

        /// <summary>Interacción VsrFusion (opcional): absorbe virus comunes cercanos al sincitio (con tope).</summary>
        private void AbsorbCommons(float dt)
        {
            InteractionRule rule = EnemyInteractionSettings.Get(InteractionKind.VsrFusion);
            if (!rule.enabled || !rule.includeCommonEnemies || absorbed >= rule.maxEntities) return;
            absorbTimer -= dt;
            if (absorbTimer > 0f) return;
            absorbTimer = 6f;
            foreach (EnemyHealth e in EnemyHealth.Active)
            {
                if (e == null || e == health || !e.IsAlive || e.Data == null || e.Data.threat != ThreatType.Virus) continue;
                if (e.GetComponent<EliteEnemy>() != null || e.GetComponent<MiniBossBase>() != null) continue;
                float x = e.transform.position.x;
                if (x < arenaFrom || x > arenaTo) continue;
                FusionPool.Group target = null;
                foreach (FusionPool.Group g in pool.Groups)
                    if (g.Alive && g.Size < maxGroupSize && groups.TryGetValue(g.Id, out GroupState gs) && Vector2.Distance(gs.pos, e.transform.position) <= rule.radius)
                    { target = g; break; }
                if (target == null) continue;
                int id = pool.AddUnit(Mathf.Max(5f, e.Health01 * e.Data.maxHealth));
                Vector2 at = e.transform.position;
                units[id] = MakeUnit(id, at);
                groups[pool.GroupOf(id).Id] = new GroupState { pos = at };
                pool.Fuse(id, target.Members[0]);
                e.Retreat();
                Destroy(e.gameObject);
                absorbed++;
                SayOnce("absorbe", "¡El VSR fusionó a otro virus a su sincitio!");
                break;
            }
        }

        // ---------------------------------------------------------------- final y reinicio

        protected override void OnDefeated()
        {
            base.OnDefeated();
            foreach (GroupState gs in groups.Values) if (gs.membrane != null) Destroy(gs.membrane.gameObject);
            Say(profile != null ? profile.lesson : "El VSR es la causa más común de bronquiolitis en bebés. Lavarse las manos y no exponerlos a quien está resfriado los protege.");
        }

        protected override void OnResetFight()
        {
            base.OnResetFight();
            foreach (GroupState gs in groups.Values) if (gs.membrane != null) Destroy(gs.membrane.gameObject);
            groups.Clear();
            foreach (SyncytialUnit u in units.Values) if (u != null) Destroy(u.gameObject);
            units.Clear();
            unitStart.Clear();
            pool.Clear();
            absorbed = 0;
            FusionsCount = SplitsCount = 0;
            BuildUnits();
        }

        protected override void DefeatUpdate(float k)
        {
            foreach (SyncytialUnit u in units.Values)
                if (u != null && u.gameObject.activeSelf) u.transform.localScale = Vector3.one * Mathf.Max(0f, 1f - k);
        }
    }
}
