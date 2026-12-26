using System.Collections.Generic;
using HealingKnight.Core.Combat;
using HealingKnight.Core.Damage;
using HealingKnight.Gameplay.Audio;
using HealingKnight.Gameplay.Combat;
using HealingKnight.Gameplay.Effects;
using HealingKnight.Gameplay.Flight;
using HealingKnight.Gameplay.Level;
using HealingKnight.Gameplay.Player;
using UnityEngine;

namespace HealingKnight.Gameplay.Enemies
{
    /// <summary>
    /// MINIJEFE DEL INTESTINO GRUESO: la COLONIA de C. difficile (colitis pseudomembranosa), con figuras básicas.
    /// FASE 1 (igual que antes):
    ///  - PSEUDOMEMBRANAS: placas amarillas delante y arriba de la colonia que DETIENEN tus cápsulas; se rompen a
    ///    balazos y vuelven a crecer. Con dos o más en pie, la colonia recibe la mitad del daño.
    ///  - LA FLORA IMPORTA: según el PORCENTAJE de bacterias buenas que liberaste en el nivel, la colonia empieza más
    ///    débil (tabla proporcional y con tope; nunca se quitan solas las placas): placas con menos vida, que tardan
    ///    más en volver, que arrancan dañadas, y un poco menos de vida. Las liberadas que estén en la arena les van
    ///    quitando vida a las placas. (Representa la "resistencia a la colonización": una flora sana le deja poco
    ///    lugar a C. difficile. No es un ejército de verdad.)
    ///  - TOXINA A (verde, te frena) y TOXINA B (morada, te lastima): nubes que caen en arco.
    ///  - ESPORAS: si no las rompes, germinan en C. difficile.
    /// FASE 2 (media vida): la colonia TIEMBLA, se le caen las placas y se DISPERSA en grupitos de bacterias que
    /// comparten su vida (le pegas a cualquiera): uno se arrastra y embiste, otro brinca hacia ti y otro flota y lanza
    /// las toxinas. Menos toxinas y esporas que en la fase 1, para que se pueda esquivar y contraatacar.
    /// </summary>
    public class CDifficileBoss : MiniBossBase
    {
        [SerializeField] private EnemyHealth sporePrefab;
        [SerializeField] private EnemyData sporeData;

        [Header("Flora liberada (proporcional y con tope)")]
        [Tooltip("Vida de cada placa sin flora liberada / con TODA la flora liberada.")]
        [SerializeField] private float plateHpNoFlora = 30f, plateHpAllFlora = 16f;
        [Tooltip("Segundos que tarda una placa rota en volver, sin flora / con toda.")]
        [SerializeField] private float plateRegenNoFlora = 6f, plateRegenAllFlora = 12f;
        [Tooltip("Con TODA la flora, las placas EMPIEZAN con este daño (0.6 = 60%). Nunca llegan a 0: no se quitan solas.")]
        [SerializeField, Range(0f, 0.8f)] private float startPlateDamageMax = 0.6f;
        [Tooltip("Con TODA la flora, la colonia empieza con este porcentaje menos de vida.")]
        [SerializeField, Range(0f, 0.3f)] private float startHealthCutMax = 0.12f;

        [Header("Fase 2: la colonia se dispersa")]
        [SerializeField, Range(2, 4)] private int clusterCount = 3;
        [SerializeField] private float phase2ToxinEvery = 4.5f, phase2SporeEvery = 10f;

        /// <summary>Carpeta de sus sonidos (Audio/Resources/SFX): montón de bacilos en forma de palillo de tambor, gas y membranas.</summary>
        private const string Bank = "Jefe_CDifficile";
        protected override string SoundBank => Bank;

        private enum Act { Idle, Toxin, Spores }

        private Act act = Act.Idle;
        private float actTime, nextAct = 2f, nibble;
        private int cycle, freed, totalFlora;
        private bool toxinB;
        private float plateHp = 30f, plateRegen = 6f;
        private float dispersing;          // transición a la fase 2
        private bool dispersed, platesDropped;
        private float toxinTimer, sporeTimer;
        private SpriteRenderer face;
        private readonly List<Plate> plates = new List<Plate>();
        private readonly List<Cluster> clusters = new List<Cluster>();
        private static readonly Vector2[] PlateSpots = { new Vector2(-2.6f, 1.1f), new Vector2(-4.2f, 1.1f), new Vector2(-1.2f, 3.4f), new Vector2(1.6f, 3.1f) };
        private static readonly Color Rod = new Color(0.55f, 0.6f, 0.3f);
        private static readonly Color Membrane = new Color(1f, 0.85f, 0.35f);
        private static readonly Color ToxinA = new Color(0.45f, 0.9f, 0.35f);
        private static readonly Color ToxinBColor = new Color(0.7f, 0.35f, 0.95f);

        private int PlatesUp
        {
            get { int n = 0; foreach (Plate p in plates) if (p != null && p.Up) n++; return n; }
        }

        private int MaxMinions => phase == 2 ? 2 : 3;

        // ---------------------------------------------------------------- arte

        protected override void BuildArt()
        {
            Color line = new Color(0.15f, 0.18f, 0.06f);
            // Montón de bacilos (cápsulas) con una cara grande.
            Vector2[] rods = { new Vector2(-1.1f, 0.5f), new Vector2(0.9f, 0.5f), new Vector2(0f, 1.1f), new Vector2(-0.8f, 1.8f), new Vector2(0.8f, 1.8f), new Vector2(0f, 2.5f), new Vector2(1.6f, 1.2f) };
            float[] angles = { 10f, -15f, 0f, 30f, -25f, 5f, 70f };
            for (int i = 0; i < rods.Length; i++)
            {
                SpriteRenderer o = CodeSprites.Add(art, CodeSprites.Capsule, line, 9, rods[i], new Vector2(2.1f, 1.7f), "BaciloBorde");
                o.transform.localRotation = Quaternion.Euler(0f, 0f, angles[i]);
                SpriteRenderer b = CodeSprites.Add(art, CodeSprites.Capsule, Rod, 10, rods[i], new Vector2(1.95f, 1.45f), "Bacilo");
                b.transform.localRotation = Quaternion.Euler(0f, 0f, angles[i]);
                if (i == 2) face = b;
                // Espora en la punta (el "palillo de tambor" de C. difficile).
                Vector2 tip = rods[i] + (Vector2)(Quaternion.Euler(0f, 0f, angles[i]) * new Vector3(0.85f, 0f, 0f));
                CodeSprites.Add(art, CodeSprites.Circle, new Color(0.95f, 0.95f, 0.75f), 11, tip, new Vector2(0.32f, 0.32f), "Espora");
            }
            CodeSprites.Add(art, CodeSprites.Circle, Color.white, 12, new Vector2(-0.4f, 1.3f), new Vector2(0.42f, 0.5f), "Ojo");
            CodeSprites.Add(art, CodeSprites.Circle, Color.white, 12, new Vector2(0.3f, 1.3f), new Vector2(0.42f, 0.5f), "Ojo");
            CodeSprites.Add(art, CodeSprites.Circle, line, 13, new Vector2(-0.46f, 1.26f), new Vector2(0.2f, 0.24f), "Pupila");
            CodeSprites.Add(art, CodeSprites.Circle, line, 13, new Vector2(0.24f, 1.26f), new Vector2(0.2f, 0.24f), "Pupila");
            CodeSprites.Add(art, CodeSprites.Capsule, line, 13, new Vector2(-0.05f, 0.8f), new Vector2(0.8f, 0.4f), "Boca");

            if (hurtbox != null) hurtbox.SetBox(new Vector2(0.2f, 1.4f), new Vector2(3.4f, 2.8f));
            health.SetFlashRenderers(face);
            health.DamageScale = info => PlatesUp >= 2 ? 0.5f : 1f;
        }

        protected override void Awake()
        {
            base.Awake();
            art.localScale = new Vector3(1f, 0.2f, 1f);
        }

        // ---------------------------------------------------------------- presentación

        protected override void IntroUpdate(float k)
        {
            art.localScale = new Vector3(1f, Mathf.Lerp(0.2f, 1f, Mathf.SmoothStep(0f, 1f, k)), 1f);
            if (Random.value < 0.3f) ParticleFX.Play(ParticleFX.Kind.Smoke, (Vector2)transform.position + new Vector2(Random.Range(-2f, 2f), 0.4f), Rod, 1);
        }

        protected override void OnFightStart()
        {
            // Estado inicial según el PORCENTAJE de flora liberada (proporcional y con tope).
            freed = FriendlyBacteria.CountFreed(out totalFlora);
            float f = totalFlora > 0 ? Mathf.Clamp01(freed / (float)totalFlora) : 0f;
            plateHp = Mathf.Lerp(plateHpNoFlora, plateHpAllFlora, f);
            plateRegen = Mathf.Lerp(plateRegenNoFlora, plateRegenAllFlora, f);
            float startHp = plateHp * (1f - startPlateDamageMax * f);
            foreach (Vector2 spot in PlateSpots) plates.Add(Plate.Create(this, (Vector2)transform.position + spot, plateHp, startHp));
            if (f > 0f) health.SetHealth01(1f - startHealthCutMax * f);

            string state = f < 0.25f ? "la colonia está casi intacta." : f < 0.6f ? "sus placas empiezan debilitadas." : "su protección está muy reducida.";
            string flora = totalFlora > 0 ? $" Liberaste {freed} de {totalFlora} bacterias buenas: {state}" : "";
            GameplayEvents.RaiseMessage("Rompe sus placas amarillas para pegarle." + flora + " (Una flora sana hace resistencia a la colonización.)");
            nextAct = 1.5f;
        }

        protected override void OnResetFight()
        {
            foreach (Plate p in plates) if (p != null) Destroy(p.gameObject);
            plates.Clear();
            clusters.Clear();   // los destruye ClearSpawned
            dispersing = 0f;
            dispersed = platesDropped = false;
            art.gameObject.SetActive(true);
            art.localPosition = Vector3.zero;
            if (hurtbox != null) hurtbox.enabled = true;
            act = Act.Idle; actTime = 0f; cycle = 0;
            art.localScale = new Vector3(1f, 0.2f, 1f);
        }

        protected override void OnPhaseChanged(int newPhase)
        {
            if (newPhase != 2 || dispersed || dispersing > 0f) return;
            dispersing = 1.4f;
            health.Invulnerable = true;
            act = Act.Idle;
            sfx.CancelAll();
            sfx.Charge("CargaDispersa", dispersing);   // tiembla cada vez más hasta que se parte
            GameplayEvents.RaiseMessage("¡La colonia se dispersa en grupitos! Pégale a cualquiera: todos comparten la misma vida.");
        }

        protected override void OnDefeated()
        {
            foreach (Cluster c in clusters)
                if (c != null) ParticleFX.Play(ParticleFX.Kind.Burst, c.transform.position + Vector3.up * 0.6f, Rod, 12);
            clusters.Clear();
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            foreach (Plate p in plates) if (p != null) Destroy(p.gameObject);
        }

        protected override void DefeatUpdate(float k)
        {
            if (art.gameObject.activeSelf) art.localScale = new Vector3(1f + k * 0.3f, Mathf.Max(0f, 1f - k), 1f);
            if (k >= 0.99f) foreach (Plate p in plates) if (p != null) Destroy(p.gameObject);
        }

        // ---------------------------------------------------------------- pelea

        protected override void Animate(float dt)
        {
            if (stage != Stage.Fight || dispersed) return;
            if (dispersing > 0f)
            {
                // Tiembla cada vez más fuerte.
                float s = Mathf.Lerp(0.04f, 0.18f, 1f - dispersing / 1.4f);
                art.localPosition = new Vector3(Random.Range(-s, s), Random.Range(-s * 0.5f, s * 0.5f), 0f);
                return;
            }
            art.localScale = new Vector3(1f + Mathf.Sin(age * 3f) * 0.03f, 1f - Mathf.Sin(age * 3f) * 0.03f, 1f);
        }

        protected override void Fight(float dt)
        {
            actTime += dt;
            float speed = phase == 2 ? 1.3f : 1f;

            if (dispersing > 0f) { UpdateDispersal(dt); return; }
            if (dispersed) { UpdateDispersed(dt); return; }

            ContactDamage((Vector2)transform.position + Vector2.up * 1.3f, 1.7f, 10f);

            // La flora liberada que está en la arena les quita vida a las placas.
            nibble -= dt;
            if (nibble <= 0f)
            {
                nibble = 2.5f;
                foreach (FriendlyBacteria f in FriendlyBacteria.All)
                {
                    if (f == null || !f.IsFreed || !InArena(f.transform.position.x)) continue;
                    Plate target = null;
                    foreach (Plate p in plates) if (p != null && p.Up) { target = p; break; }
                    if (target == null) break;
                    target.Nibble(4f, f.transform.position);
                }
            }

            switch (act)
            {
                case Act.Idle:
                    nextAct -= dt * speed;
                    if (nextAct > 0f) return;
                    cycle++;
                    actTime = 0f;
                    act = cycle % 3 == 0 ? Act.Spores : Act.Toxin;
                    sfx.Charge(act == Act.Spores ? "CargaEsporas" : "CargaToxina", 0.5f, 0.85f);
                    break;
                case Act.Toxin:
                    if (actTime < 0.5f) return;
                    ThrowToxin((Vector2)transform.position + Vector2.up * 2.8f, toxinB, 0f);
                    toxinB = !toxinB;
                    Done(2.2f);
                    break;
                case Act.Spores:
                    if (actTime < 0.5f) return;
                    ThrowSpores((Vector2)transform.position + Vector2.up * 2.6f, 3);
                    Done(2.4f);
                    break;
            }
        }

        private bool InArena(float x) => x > arenaFrom && x < arenaTo;

        private void Done(float wait)
        {
            act = Act.Idle;
            actTime = 0f;
            nextAct = wait;
        }

        // ---------------------------------------------------------------- fase 2: dispersión

        private void UpdateDispersal(float dt)
        {
            dispersing -= dt;
            // A media transición se le caen las placas.
            if (!platesDropped && dispersing <= 0.7f)
            {
                platesDropped = true;
                foreach (Plate p in plates)
                    if (p != null)
                    {
                        ParticleFX.Play(ParticleFX.Kind.Burst, p.transform.position, Membrane, 10);
                        Destroy(p.gameObject);
                    }
                plates.Clear();
                sfx.Play("Membrana_Rompe", 1f, 0.8f);
            }
            if (dispersing > 0f) return;

            // El cuerpo se parte en grupitos.
            dispersed = true;
            art.gameObject.SetActive(false);
            if (hurtbox != null) hurtbox.enabled = false;
            health.Invulnerable = false;
            sfx.Play("Dispersa");
            ParticleFX.Play(ParticleFX.Kind.Explosion, transform.position + Vector3.up * 1.3f, Rod, 24);
            GameplayEvents.RaiseBossNameChanged("MINIJEFE · Colonia dispersa");
            Cluster.Kind[] kinds = { Cluster.Kind.Crawler, Cluster.Kind.Hopper, Cluster.Kind.Floater, Cluster.Kind.Crawler };
            for (int i = 0; i < clusterCount; i++)
            {
                float x = ClampArena(transform.position.x - 2.5f + i * 2.5f, 1.5f);
                Cluster c = Cluster.Create(this, new Vector2(x, floorY), kinds[i % kinds.Length]);
                clusters.Add(c);
                Own(c.gameObject);
            }
            toxinTimer = phase2ToxinEvery * 0.6f;
            sporeTimer = phase2SporeEvery * 0.7f;
        }

        private void UpdateDispersed(float dt)
        {
            clusters.RemoveAll(c => c == null);
            if (clusters.Count == 0) return;

            // Toxinas y esporas, pero menos que en la fase 1: las lanza un grupito (el que flota, si sigue).
            toxinTimer -= dt;
            if (toxinTimer <= 0f)
            {
                toxinTimer = phase2ToxinEvery;
                Cluster from = Thrower();
                ThrowToxin((Vector2)from.transform.position + Vector2.up * 0.8f, toxinB, 0f);
                toxinB = !toxinB;
            }
            sporeTimer -= dt;
            if (sporeTimer <= 0f)
            {
                sporeTimer = phase2SporeEvery;
                ThrowSpores((Vector2)Thrower().transform.position + Vector2.up * 0.8f, 2);
            }

            // La flora liberada en la arena sigue estorbándole (le baja poquito).
            nibble -= dt;
            if (nibble <= 0f)
            {
                nibble = 2.5f;
                foreach (FriendlyBacteria f in FriendlyBacteria.All)
                {
                    if (f == null || !f.IsFreed || !InArena(f.transform.position.x)) continue;
                    Cluster target = clusters[Random.Range(0, clusters.Count)];
                    if (target != null) target.Nibble(2f, f.transform.position);
                }
            }
        }

        private Cluster Thrower()
        {
            foreach (Cluster c in clusters) if (c != null && c.IsFloater) return c;
            return clusters[0];
        }

        /// <summary>Empuja a los grupitos para que no se encimen ni llenen la arena.</summary>
        private Vector2 Separation(Cluster self)
        {
            Vector2 push = Vector2.zero;
            foreach (Cluster c in clusters)
            {
                if (c == null || c == self) continue;
                float dx = self.transform.position.x - c.transform.position.x;
                if (Mathf.Abs(dx) < 2.4f) push.x += (dx >= 0f ? 1f : -1f) * (2.4f - Mathf.Abs(dx));
            }
            return push;
        }

        // ---------------------------------------------------------------- ataques compartidos

        private void ThrowToxin(Vector2 from, bool b, float offset)
        {
            if (!PlayerAlive) return;
            Color c = b ? ToxinBColor : ToxinA;
            float x = ClampArena(player.Position.x + offset, 1.5f);
            Lob.Throw(from, new Vector2(x, floorY), 1f, 5f, c, 0.55f, land =>
            {
                if (stage != Stage.Fight) return;
                Own(ToxinCloud.Spawn(new Vector2(land.x, floorY + 1.1f), b).gameObject);
                sfx.Play("Toxina_Nube", land, 0.8f, b ? 0.85f : 1.1f);
            });
            sfx.Play("Toxina", from, 0.9f, b ? 0.88f : 1.1f);   // la que lastima (morada) suena más grave que la que frena (verde)
        }

        private void ThrowSpores(Vector2 from, int count)
        {
            if (!PlayerAlive) return;
            for (int i = 0; i < count; i++)
            {
                float x = ClampArena(player.Position.x + Random.Range(-4f, 2f), 1.5f);
                Lob.Throw(from, new Vector2(x, floorY), 0.9f + i * 0.12f, 5f, new Color(0.95f, 0.95f, 0.75f), 0.4f, SporeLanded).Sound(Bank, "Espora_Cae");
            }
            sfx.Play("Esporas", from, 0.85f);
        }

        private void SporeLanded(Vector2 at)
        {
            if (stage != Stage.Fight) return;
            var go = new GameObject("EsporaCDiff");
            go.transform.position = new Vector2(at.x, floorY + 0.25f);
            CodeSprites.Add(go.transform, CodeSprites.Circle, new Color(0.3f, 0.3f, 0.15f), 19, Vector2.zero, new Vector2(0.6f, 0.5f), "Borde");
            SpriteRenderer r = CodeSprites.Add(go.transform, CodeSprites.Circle, new Color(0.95f, 0.95f, 0.75f), 20, Vector2.zero, new Vector2(0.48f, 0.38f), "Espora");
            Breakable br = Breakable.Add(go, 6f, new Vector2(0.9f, 1.4f), new Vector2(0f, 0.5f), true);
            br.SetFlash(r);
            br.broken = x => { sfx.Play("Espora_Rompe", x.transform.position, 0.7f); Destroy(x.gameObject); };
            go.AddComponent<Germinate>().Init(this, 4f);
            Own(go);
        }

        private void GerminateAt(Vector2 at)
        {
            if (stage != Stage.Fight || sporePrefab == null) return;
            int alive = 0;
            foreach (GameObject g in spawned)
            {
                if (g == null) continue;
                EnemyHealth h = g.GetComponent<EnemyHealth>();
                if (h != null && h.IsAlive) alive++;
            }
            if (alive >= MaxMinions) return;
            EnemyHealth m = Instantiate(sporePrefab, new Vector3(at.x, floorY + 0.1f, 0f), Quaternion.identity);
            if (sporeData != null) m.Configure(sporeData, health.Table);
            Own(m.gameObject);
            sfx.Play("Espora_Germina", at, 0.8f);
            ParticleFX.Play(ParticleFX.Kind.Sparkle, at, Rod, 8);
        }

        // ---------------------------------------------------------------- piezas

        private class Germinate : MonoBehaviour
        {
            private CDifficileBoss boss;
            private float timer;
            public void Init(CDifficileBoss owner, float seconds) { boss = owner; timer = seconds; }
            private void Update()
            {
                timer -= Time.deltaTime;
                transform.localScale = Vector3.one * (1f + Mathf.Max(0f, 1.2f - timer) * 0.35f);
                if (timer > 0f) return;
                if (boss != null) boss.GerminateAt(transform.position);
                Destroy(gameObject);
            }
        }

        /// <summary>Pseudomembrana: placa amarilla que detiene tus cápsulas; se rompe y vuelve a crecer.</summary>
        private class Plate : MonoBehaviour
        {
            private CDifficileBoss boss;
            private Breakable breakable;
            private SpriteRenderer fill, edge;
            private float maxHp, regen;
            public bool Up => breakable != null && breakable.IsAlive;

            public static Plate Create(CDifficileBoss owner, Vector2 at, float hp, float startHp)
            {
                var go = new GameObject("Pseudomembrana");
                go.transform.position = at;
                Plate p = go.AddComponent<Plate>();
                p.boss = owner;
                p.maxHp = hp;
                p.edge = CodeSprites.Add(go.transform, CodeSprites.Square, new Color(0.45f, 0.35f, 0.08f), 24, Vector2.zero, new Vector2(0.9f, 2.1f), "Borde");
                p.fill = CodeSprites.Add(go.transform, CodeSprites.Square, Membrane, 25, Vector2.zero, new Vector2(0.75f, 1.95f), "Placa");
                for (int i = 0; i < 3; i++)
                    CodeSprites.Add(p.fill.transform, CodeSprites.Circle, new Color(1f, 1f, 0.8f, 0.8f), 26, new Vector2(0f, -0.3f + i * 0.3f), new Vector2(0.4f, 0.08f), "Grumo");
                p.breakable = Breakable.Add(go, hp, new Vector2(0.9f, 2.1f), Vector2.zero, true);
                p.breakable.hp = Mathf.Clamp(startHp, 1f, hp);   // empieza dañada, pero nunca rota
                p.breakable.SetFlash(p.fill);
                p.breakable.broken = _ => p.OnBroken();
                return p;
            }

            public void Nibble(float amount, Vector2 from)
            {
                if (!Up) return;
                ParticleFX.Play(ParticleFX.Kind.Sparkle, transform.position, new Color(0.5f, 1f, 0.6f), 5);
                breakable.ApplyDamage(DamageInfo.Create(amount, DamageKind.Environment, Team.Player, from));
            }

            private void OnBroken()
            {
                regen = boss != null ? boss.plateRegen : 6f;
                if (fill != null) fill.enabled = false;
                if (edge != null) edge.enabled = false;
                BossSfx.At(Bank, "Membrana_Rompe", transform.position, 0.8f);
            }

            private void Update()
            {
                if (fill != null && fill.enabled)
                {
                    // Más pálida cuanto más dañada.
                    float k = maxHp > 0f ? Mathf.Clamp01(breakable.hp / maxHp) : 1f;
                    Color target = Color.Lerp(new Color(0.75f, 0.68f, 0.45f), Membrane, k);
                    fill.color = Color.Lerp(fill.color, target, Time.deltaTime * 8f);
                }
                if (Up || regen <= 0f) return;
                regen -= Time.deltaTime;
                if (regen > 0f) return;
                breakable.hp = maxHp;
                fill.enabled = edge.enabled = true;
                BossSfx.At(Bank, "Membrana_Crece", transform.position, 0.6f);
                ParticleFX.Play(ParticleFX.Kind.Sparkle, transform.position, Membrane, 6);
            }
        }

        /// <summary>
        /// Grupito de bacterias de la fase 2. Comparte la vida de la colonia (el daño que recibe se lo pasa). Tres
        /// formas de moverse, con ataques sencillos que avisan antes: ARRASTRE (se acerca, brilla y embiste), SALTO
        /// (brinca hacia ti; una sombra marca dónde cae) y FLOTANTE (flota a un lado y desde ahí la colonia lanza toxinas).
        /// </summary>
        private class Cluster : MonoBehaviour, IDamageable
        {
            public enum Kind { Crawler, Hopper, Floater }

            private CDifficileBoss boss;
            private Kind kind;
            private int state;
            private float t, dir = -1f;
            private Vector2 hopFrom, hopTo;
            private SpriteRenderer glow, shadow;
            private readonly List<SpriteRenderer> rods = new List<SpriteRenderer>();

            public bool IsFloater => kind == Kind.Floater;
            public Team Team => Team.Enemy;
            public bool IsAlive => boss != null && boss.health != null && boss.health.IsAlive;

            public static Cluster Create(CDifficileBoss owner, Vector2 at, Kind kind)
            {
                var go = new GameObject("GrupoCDiff_" + kind);
                go.transform.position = kind == Kind.Floater ? at + Vector2.up * 3.4f : at;
                Cluster c = go.AddComponent<Cluster>();
                c.boss = owner;
                c.kind = kind;
                Color line = new Color(0.15f, 0.18f, 0.06f);
                float baseY = kind == Kind.Floater ? 0f : 0.55f;
                c.glow = CodeSprites.Add(go.transform, CodeSprites.Glow, new Color(1f, 0.35f, 0.3f, 0f), 8, new Vector2(0f, baseY), new Vector2(2.2f, 1.8f), "Aviso");
                float[] ang = { 20f, -20f, 80f };
                Vector2[] pos = { new Vector2(-0.35f, baseY - 0.1f), new Vector2(0.35f, baseY - 0.1f), new Vector2(0f, baseY + 0.3f) };
                for (int i = 0; i < 3; i++)
                {
                    SpriteRenderer o = CodeSprites.Add(go.transform, CodeSprites.Capsule, line, 9, pos[i], new Vector2(1.15f, 0.95f), "Borde");
                    o.transform.localRotation = Quaternion.Euler(0f, 0f, ang[i]);
                    SpriteRenderer b = CodeSprites.Add(go.transform, CodeSprites.Capsule, Rod, 10, pos[i], new Vector2(1.05f, 0.8f), "Bacilo");
                    b.transform.localRotation = Quaternion.Euler(0f, 0f, ang[i]);
                    c.rods.Add(b);
                }
                CodeSprites.Add(go.transform, CodeSprites.Circle, Color.white, 11, new Vector2(-0.15f, baseY + 0.05f), new Vector2(0.18f, 0.22f), "Ojo");
                CodeSprites.Add(go.transform, CodeSprites.Circle, Color.white, 11, new Vector2(0.15f, baseY + 0.05f), new Vector2(0.18f, 0.22f), "Ojo");
                if (kind == Kind.Hopper)
                {
                    c.shadow = CodeSprites.Add(go.transform, CodeSprites.Circle, new Color(0f, 0f, 0f, 0f), 5, Vector2.zero, new Vector2(1.3f, 0.3f), "Sombra");
                    c.shadow.transform.SetParent(null, true);
                }
                Hurtbox box = go.AddComponent<Hurtbox>();
                box.SetBox(new Vector2(0f, baseY), new Vector2(1.5f, 1.3f));
                c.t = Random.Range(0f, 0.6f);
                return c;
            }

            public HitResult ApplyDamage(DamageInfo info)
            {
                if (!IsAlive) return HitResult.Ignored;
                HitResult r = boss.health.ApplyDamage(info);
                if (r.Landed) foreach (SpriteRenderer s in rods) if (s != null) s.color = Color.white;
                return r;
            }

            public void Nibble(float amount, Vector2 from)
            {
                ParticleFX.Play(ParticleFX.Kind.Sparkle, transform.position + Vector3.up * 0.6f, new Color(0.5f, 1f, 0.6f), 4);
                boss.health.ApplyDamage(DamageInfo.Create(amount, DamageKind.Environment, Team.Player, from));
            }

            private void OnDestroy()
            {
                if (shadow != null) Destroy(shadow.gameObject);
            }

            private void Update()
            {
                float dt = Time.deltaTime;
                t += dt;
                foreach (SpriteRenderer s in rods) if (s != null && s.color != Rod) s.color = Color.Lerp(s.color, Rod, dt * 10f);
                PlayerController p = PlayerController.Current;
                if (boss == null || p == null || !p.Health.IsAlive || !IsAlive) return;
                float floor = boss.floorY;
                Vector2 me = transform.position;
                Vector2 push = boss.Separation(this);
                switch (kind)
                {
                    case Kind.Crawler: UpdateCrawler(dt, p, me, floor, push); break;
                    case Kind.Hopper: UpdateHopper(dt, p, me, floor, push); break;
                    default: UpdateFloater(dt, p, me, floor, push); break;
                }
            }

            private void Move(Vector2 to)
            {
                to.x = Mathf.Clamp(to.x, boss.arenaFrom + 1f, boss.arenaTo - 1f);
                transform.position = to;
            }

            // Arrastre: se acerca → brilla (aviso) → embiste corto → descansa.
            private void UpdateCrawler(float dt, PlayerController p, Vector2 me, float floor, Vector2 push)
            {
                float dx = p.Position.x - me.x;
                switch (state)
                {
                    case 0:
                        Move(new Vector2(me.x + (Mathf.Sign(dx) * 2.4f + push.x) * dt, floor));
                        if (Mathf.Abs(dx) < 2.6f && t > 0.8f) { state = 1; t = 0f; dir = Mathf.Sign(dx); BossSfx.At(Bank, "Grupo_Avisa", me, 0.8f); }
                        break;
                    case 1:
                        glow.color = new Color(1f, 0.35f, 0.3f, 0.25f + Mathf.Abs(Mathf.Sin(t * 20f)) * 0.5f);
                        if (t >= 0.55f) { state = 2; t = 0f; BossSfx.At(Bank, "Grupo_Embiste", me, 0.85f); }
                        break;
                    case 2:
                        Move(new Vector2(me.x + dir * 9f * dt, floor));
                        boss.HurtPlayer(me + Vector2.up * 0.6f, 0.9f, 8f, 5f);
                        if (t >= 0.3f) { state = 3; t = 0f; glow.color = new Color(1f, 0.35f, 0.3f, 0f); }
                        break;
                    default:
                        if (t >= 1.4f) { state = 0; t = 0f; }
                        break;
                }
            }

            // Salto: espera → brinca hacia ti (la sombra marca dónde cae) → al caer, golpe alrededor.
            private void UpdateHopper(float dt, PlayerController p, Vector2 me, float floor, Vector2 push)
            {
                switch (state)
                {
                    case 0:
                        Move(new Vector2(me.x + push.x * dt, floor));
                        if (t < 1.5f) break;
                        hopFrom = me;
                        float dx = Mathf.Clamp(p.Position.x - me.x, -4f, 4f);
                        hopTo = new Vector2(Mathf.Clamp(me.x + dx, boss.arenaFrom + 1f, boss.arenaTo - 1f), floor);
                        state = 1; t = 0f;
                        BossSfx.At(Bank, "Grupo_Salta", me, 0.7f);
                        break;
                    case 1:
                        float k = Mathf.Clamp01(t / 0.75f);
                        Move(new Vector2(Mathf.Lerp(hopFrom.x, hopTo.x, k), floor + Mathf.Sin(k * Mathf.PI) * 2.6f));
                        if (shadow != null)
                        {
                            shadow.transform.position = new Vector3(hopTo.x, floor + 0.02f, 0f);
                            shadow.color = new Color(0.9f, 0.2f, 0.2f, 0.25f + k * 0.4f);
                        }
                        if (k >= 1f)
                        {
                            boss.HurtPlayer(hopTo + Vector2.up * 0.5f, 1.1f, 8f, 5f);
                            ParticleFX.Play(ParticleFX.Kind.Smoke, hopTo, Rod, 6);
                            BossSfx.At(Bank, "Grupo_Cae", hopTo, 0.8f);
                            if (shadow != null) shadow.color = new Color(0f, 0f, 0f, 0f);
                            state = 0; t = 0f;
                        }
                        break;
                }
            }

            // Flotante: flota a un lado del jugador (desde aquí la colonia lanza toxinas y esporas).
            private void UpdateFloater(float dt, PlayerController p, Vector2 me, float floor, Vector2 push)
            {
                float side = me.x < p.Position.x ? -1f : 1f;
                float targetX = p.Position.x + side * 3.2f;
                float x = Mathf.MoveTowards(me.x, targetX, 2.4f * dt) + push.x * dt;
                Move(new Vector2(x, floor + 3.4f + Mathf.Sin(t * 2.2f) * 0.25f));
            }
        }

        /// <summary>Nube de toxina: la A (verde) te frena; la B (morada) te lastima poco a poco.</summary>
        private class ToxinCloud : MonoBehaviour
        {
            private bool b;
            private float life = 5f, tick;
            private SpriteRenderer glow;
            private const float Radius = 1.7f;

            public static ToxinCloud Spawn(Vector2 at, bool toxinB)
            {
                var go = new GameObject(toxinB ? "ToxinaB" : "ToxinaA");
                go.transform.position = at;
                ToxinCloud c = go.AddComponent<ToxinCloud>();
                c.b = toxinB;
                Color col = toxinB ? ToxinBColor : ToxinA;
                c.glow = CodeSprites.Add(go.transform, CodeSprites.Glow, new Color(col.r, col.g, col.b, 0.55f), 28, Vector2.zero, Vector2.one * Radius * 2.4f, "Nube");
                for (int i = 0; i < 4; i++)
                    CodeSprites.Add(go.transform, CodeSprites.Circle, new Color(col.r, col.g, col.b, 0.45f), 29,
                        new Vector2(Mathf.Cos(i * 1.6f) * 0.8f, Mathf.Sin(i * 1.6f) * 0.5f), new Vector2(0.9f, 0.7f), "Bolita");
                return c;
            }

            private void Update()
            {
                float dt = Time.deltaTime;
                life -= dt;
                if (life <= 0f) { Destroy(gameObject); return; }
                if (glow != null) glow.transform.localScale = Vector3.one * Radius * 2.4f * (1f + Mathf.Sin(Time.time * 4f) * 0.06f) * Mathf.Clamp01(life);
                PlayerController p = PlayerController.Current;
                if (p == null || !p.Health.IsAlive) return;
                if (Vector2.Distance(p.Position + Vector2.up * 0.8f, transform.position) > Radius) return;
                if (!b) { p.ApplySlow(0.5f, 0.25f); return; }
                tick -= dt;
                if (tick > 0f) return;
                tick = 0.8f;
                DamageInfo info = DamageInfo.Create(4f, DamageKind.Environment, Team.Enemy, transform.position);
                info.blockable = false;
                info.knockback = 0f;
                if (p.Health.ApplyDamage(info).outcome == HitOutcome.Damaged) BossSfx.At(Bank, "Toxina_Quema", p.Position, 0.7f);
            }
        }
    }
}
