using System.Collections.Generic;
using HealingKnight.Core.Combat;
using HealingKnight.Core.Damage;
using HealingKnight.Gameplay.Audio;
using HealingKnight.Gameplay.Effects;
using HealingKnight.Gameplay.Flight;
using HealingKnight.Gameplay.Level;
using HealingKnight.Gameplay.Player;
using UnityEngine;

namespace HealingKnight.Gameplay.Enemies
{
    /// <summary>
    /// MINIJEFE DEL INTESTINO GRUESO: la COLONIA de C. difficile (colitis pseudomembranosa), con figuras básicas.
    ///  - PSEUDOMEMBRANAS: placas amarillas delante y arriba de la colonia que DETIENEN tus cápsulas; se rompen a
    ///    balazos y vuelven a crecer. Con dos o más en pie, la colonia recibe la mitad del daño.
    ///  - LA FLORA IMPORTA: cada bacteria buena que liberaste en el nivel hace las placas más débiles y lentas para
    ///    volver; las liberadas que estén en la arena se las van comiendo. (Es real: C. difficile crece cuando los
    ///    antibióticos acaban con la flora normal; la flora la mantiene a raya.)
    ///  - TOXINA A (verde, te frena) y TOXINA B (morada, te lastima): nubes que caen en arco.
    ///  - ESPORAS: si no las rompes, germinan en C. difficile.
    ///  - FASE 2 (media vida): las dos toxinas a la vez y más esporas.
    /// </summary>
    public class CDifficileBoss : MiniBossBase
    {
        [SerializeField] private EnemyHealth sporePrefab;
        [SerializeField] private EnemyData sporeData;

        private enum Act { Idle, Toxin, Spores }

        private Act act = Act.Idle;
        private float actTime, nextAct = 2f, nibble;
        private int cycle, freed, totalFlora;
        private bool toxinB;
        private float plateHp = 30f, plateRegen = 6f;
        private SpriteRenderer face;
        private readonly List<Plate> plates = new List<Plate>();
        private static readonly Vector2[] PlateSpots = { new Vector2(-2.6f, 1.1f), new Vector2(-4.2f, 1.1f), new Vector2(-1.2f, 3.4f), new Vector2(1.6f, 3.1f) };
        private static readonly Color Rod = new Color(0.55f, 0.6f, 0.3f);
        private static readonly Color Membrane = new Color(1f, 0.85f, 0.35f);
        private static readonly Color ToxinA = new Color(0.45f, 0.9f, 0.35f);
        private static readonly Color ToxinBColor = new Color(0.7f, 0.35f, 0.95f);

        private int PlatesUp
        {
            get { int n = 0; foreach (Plate p in plates) if (p != null && p.Up) n++; return n; }
        }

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
            freed = FriendlyBacteria.CountFreed(out totalFlora);
            plateHp = Mathf.Max(12f, 30f - freed * 4f);
            plateRegen = 6f + freed * 3f;
            foreach (Vector2 spot in PlateSpots) plates.Add(Plate.Create(this, (Vector2)transform.position + spot, plateHp));
            string flora = totalFlora > 0
                ? $"Liberaste {freed} de {totalFlora} bacterias buenas: " + (freed > 0 ? "sus pseudomembranas son más débiles y tardan más en volver." : "sin flora buena, sus placas son durísimas. ¡Libera más!")
                : "";
            GameplayEvents.RaiseMessage("La colonia se esconde tras sus PSEUDOMEMBRANAS (placas amarillas): rómpelas para pegarle. " + flora);
            nextAct = 1.5f;
        }

        protected override void OnResetFight()
        {
            foreach (Plate p in plates) if (p != null) Destroy(p.gameObject);
            plates.Clear();
            act = Act.Idle; actTime = 0f; cycle = 0;
            art.localScale = new Vector3(1f, 0.2f, 1f);
        }

        protected override void OnPhaseChanged(int newPhase)
        {
            GameplayEvents.RaiseMessage("¡Brote! Suelta sus dos toxinas a la vez: la A daña la pared y la B mata sus células. Cuidado con las nubes.");
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            foreach (Plate p in plates) if (p != null) Destroy(p.gameObject);
        }

        protected override void DefeatUpdate(float k)
        {
            art.localScale = new Vector3(1f + k * 0.3f, Mathf.Max(0f, 1f - k), 1f);
            if (k >= 0.99f) foreach (Plate p in plates) if (p != null) Destroy(p.gameObject);
        }

        // ---------------------------------------------------------------- pelea

        protected override void Animate(float dt)
        {
            if (stage == Stage.Fight) art.localScale = new Vector3(1f + Mathf.Sin(age * 3f) * 0.03f, 1f - Mathf.Sin(age * 3f) * 0.03f, 1f);
        }

        protected override void Fight(float dt)
        {
            actTime += dt;
            float speed = phase == 2 ? 1.3f : 1f;
            ContactDamage((Vector2)transform.position + Vector2.up * 1.3f, 1.7f, 10f);

            // La flora liberada que está en la arena se come las placas.
            nibble -= dt;
            if (nibble <= 0f)
            {
                nibble = 2.5f;
                foreach (FriendlyBacteria f in FriendlyBacteria.All)
                {
                    if (f == null || !f.IsFreed) continue;
                    float fx = f.transform.position.x;
                    if (fx < arenaFrom || fx > arenaTo) continue;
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
                    break;
                case Act.Toxin:
                    if (actTime < 0.5f) return;
                    if (phase == 2)
                    {
                        ThrowToxin(false, -1.5f);
                        ThrowToxin(true, 1.5f);
                    }
                    else
                    {
                        ThrowToxin(toxinB, 0f);
                        toxinB = !toxinB;
                    }
                    Done(2.2f);
                    break;
                case Act.Spores:
                    if (actTime < 0.5f) return;
                    for (int i = 0; i < (phase == 2 ? 4 : 3); i++)
                    {
                        float x = ClampArena(player.Position.x + Random.Range(-4f, 2f), 1.5f);
                        Lob.Throw((Vector2)transform.position + Vector2.up * 2.6f, new Vector2(x, floorY), 0.9f + i * 0.12f, 5f,
                            new Color(0.95f, 0.95f, 0.75f), 0.4f, SporeLanded);
                    }
                    Sfx.EffectAt("Virus_Poliovirus_Disparo", transform.position, 0.4f);
                    Done(2.4f);
                    break;
            }
        }

        private void Done(float wait)
        {
            act = Act.Idle;
            actTime = 0f;
            nextAct = wait;
        }

        private void ThrowToxin(bool b, float offset)
        {
            Color c = b ? ToxinBColor : ToxinA;
            float x = ClampArena(player.Position.x + offset, 1.5f);
            Lob.Throw((Vector2)transform.position + Vector2.up * 2.8f, new Vector2(x, floorY), 1f, 5f, c, 0.55f, land =>
            {
                if (stage != Stage.Fight) return;
                Own(ToxinCloud.Spawn(new Vector2(land.x, floorY + 1.1f), b).gameObject);
            });
            Sfx.EffectAt("Virus_Poliovirus_Disparo", transform.position, 0.45f);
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
            br.broken = x => Destroy(x.gameObject);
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
            if (alive >= 3) return;
            EnemyHealth m = Instantiate(sporePrefab, new Vector3(at.x, floorY + 0.1f, 0f), Quaternion.identity);
            if (sporeData != null) m.Configure(sporeData, health.Table);
            Own(m.gameObject);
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

            public static Plate Create(CDifficileBoss owner, Vector2 at, float hp)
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
                Sfx.EffectAt("Placa_Rompe", transform.position, 0.6f);
            }

            private void Update()
            {
                if (fill != null && fill.enabled && fill.color != Membrane) fill.color = Color.Lerp(fill.color, Membrane, Time.deltaTime * 8f);
                if (Up || regen <= 0f) return;
                regen -= Time.deltaTime;
                if (regen > 0f) return;
                breakable.hp = maxHp;
                fill.enabled = edge.enabled = true;
                ParticleFX.Play(ParticleFX.Kind.Sparkle, transform.position, Membrane, 6);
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
                p.Health.ApplyDamage(info);
            }
        }
    }
}
