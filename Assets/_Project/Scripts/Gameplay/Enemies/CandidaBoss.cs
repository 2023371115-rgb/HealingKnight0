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
    /// MINIJEFE DE LA BOCA: CANDIDA ALBICANS (algodoncillo), un HONGO blanco pegado a la lengua (figuras básicas).
    ///  - PARCHES BLANCOS: tres placas encima de su cuerpo; mientras tenga alguna, le entra poco. Se arrancan con el
    ///    HILO DENTAL (como el sarro): cada una le quita vida y la marea. Le vuelven a crecer.
    ///  - HIFAS: filamentos que crecen por el piso hacia ti (te atoran y lastiman); se rompen a balazos. En la fase 2
    ///    también bajan del techo.
    ///  - ESPORAS: las lanza en arco; si no las rompes, brotan en hifas nuevas.
    ///  - ANTIBIÓTICO: no le hace nada y además mata a las bacterias buenas de alrededor (los puntitos de colores), que
    ///    eran las que la tenían a raya: entonces CRECE y se cura. Es real: tomar antibióticos puede causar algodoncillo.
    ///  - La SALIVA le baja vida (SalivaWave también pega a los hongos). Es una licencia del juego: en la vida real la
    ///    saliva AYUDA a mantener el equilibrio (arrastra y tiene sustancias antimicrobianas), pero no es un tratamiento.
    /// </summary>
    public class CandidaBoss : MiniBossBase
    {
        [Tooltip("El antibiótico (no le hace daño y la hace crecer).")]
        [SerializeField] private MedicationData antibiotic;

        /// <summary>Carpeta de sus sonidos (Audio/Resources/SFX): hongo esponjoso, hilos que crecen y truenan.</summary>
        private const string Bank = "Jefe_Candida";
        protected override string SoundBank => Bank;

        private enum Act { Idle, Hyphae, Spores, CeilingHyphae }

        private Act act = Act.Idle;
        private float actTime, nextAct = 2f, regrow;
        private float growSound;   // con cápsulas de antibiótico muy seguidas, el sonido de crecer no se repite sin parar
        private int cycle;
        private float growth = 1f;
        private bool ripping, explainedAntibiotic, explainedSaliva;
        private SpriteRenderer core;
        private readonly List<Transform> patches = new List<Transform>();
        private readonly List<SpriteRenderer> flora = new List<SpriteRenderer>();
        private static readonly Vector2[] PatchSpots = { new Vector2(-1.3f, 1.4f), new Vector2(0f, 2.6f), new Vector2(1.3f, 1.5f) };
        private static readonly Color Fungus = new Color(0.97f, 0.96f, 0.9f);

        protected override float IntroTime => 2f;

        // ---------------------------------------------------------------- arte

        protected override void BuildArt()
        {
            Color line = new Color(0.35f, 0.3f, 0.35f);
            // Cuerpo esponjoso: bolitas encimadas.
            Vector2[] puffs = { new Vector2(-1.3f, 0.8f), new Vector2(1.3f, 0.8f), new Vector2(0f, 1.1f), new Vector2(-0.7f, 1.9f), new Vector2(0.7f, 1.9f), new Vector2(0f, 2.4f) };
            float[] sizes = { 1.8f, 1.8f, 2.4f, 1.7f, 1.7f, 1.5f };
            for (int i = 0; i < puffs.Length; i++)
                CodeSprites.Add(art, CodeSprites.Circle, line, 9, puffs[i], Vector2.one * (sizes[i] + 0.16f), "Contorno");
            for (int i = 0; i < puffs.Length; i++)
            {
                SpriteRenderer r = CodeSprites.Add(art, CodeSprites.Circle, Fungus, 10, puffs[i], Vector2.one * sizes[i], "Bolita");
                if (i == 2) core = r;
            }
            // Cara.
            CodeSprites.Add(art, CodeSprites.Circle, line, 12, new Vector2(-0.45f, 1.35f), new Vector2(0.3f, 0.4f), "Ojo");
            CodeSprites.Add(art, CodeSprites.Circle, line, 12, new Vector2(0.45f, 1.35f), new Vector2(0.3f, 0.4f), "Ojo");
            CodeSprites.Add(art, CodeSprites.Capsule, line, 12, new Vector2(0f, 0.8f), new Vector2(0.9f, 0.5f), "Boca");
            CodeSprites.Add(art, CodeSprites.Circle, new Color(1f, 0.7f, 0.75f, 0.6f), 11, new Vector2(-0.85f, 1f), new Vector2(0.4f, 0.25f), "Chapeta");
            CodeSprites.Add(art, CodeSprites.Circle, new Color(1f, 0.7f, 0.75f, 0.6f), 11, new Vector2(0.85f, 1f), new Vector2(0.4f, 0.25f), "Chapeta");

            // Bacterias buenas de la boca (las que la tienen a raya).
            Color[] tints = { new Color(0.45f, 0.85f, 0.55f), new Color(0.45f, 0.7f, 1f), new Color(1f, 0.8f, 0.4f) };
            for (int i = 0; i < 6; i++)
            {
                float a = i / 6f * Mathf.PI * 2f;
                flora.Add(CodeSprites.Add(art, CodeSprites.Capsule, tints[i % 3], 13, new Vector2(Mathf.Cos(a) * 2.6f, 1.3f + Mathf.Sin(a) * 1.6f), new Vector2(0.5f, 0.5f), "FloraBuena"));
            }

            if (hurtbox != null) hurtbox.SetBox(new Vector2(0f, 1.4f), new Vector2(3.6f, 2.8f));
            health.SetFlashRenderers(core);
            health.DamageScale = info => ripping ? 1f : patches.Count > 0 ? 0.45f : 1f;
            health.Hit += OnHit;
        }

        protected override void Awake()
        {
            base.Awake();
            art.localScale = Vector3.one * 0.3f;
        }

        private void OnHit(DamageInfo info, HitResult result)
        {
            // La ola de saliva (daño del entorno, sin medicamento).
            if (!explainedSaliva && stage == Stage.Fight && info.kind == DamageKind.Environment && info.sourceTeam == Team.Neutral && result.Landed)
            {
                explainedSaliva = true;
                GameplayEvents.RaiseMessage("¡La saliva la arrastra! Ayuda a mantener la boca en equilibrio, aunque no es una cura.");
            }
            if (antibiotic == null || info.medication != antibiotic || stage != Stage.Fight) return;
            // El antibiótico no le hace nada... y mata a la flora buena: crece.
            growth = Mathf.Min(1.35f, growth + 0.04f);
            if (Time.time >= growSound) { growSound = Time.time + 1.2f; sfx.Play("Crece", 0.7f, 1.25f - 0.3f * growth); }
            health.Heal(health.Data.maxHealth * 0.025f);
            for (int i = 0; i < flora.Count; i++)
            {
                if (flora[i] == null || !flora[i].enabled) continue;
                flora[i].enabled = false;
                ParticleFX.Play(ParticleFX.Kind.Hurt, flora[i].transform.position, flora[i].color, 6);
                break;
            }
            if (!explainedAntibiotic)
            {
                explainedAntibiotic = true;
                SpeedBanner.Show("¡CRECE!", Fungus, 1f);
                GameplayEvents.RaiseMessage("¡El antibiótico no daña hongos! Y altera la flora que la frenaba: por eso CRECE.");
            }
        }

        // ---------------------------------------------------------------- presentación

        protected override void Idle(float dt) => art.localScale = Vector3.one * (0.3f + Mathf.Sin(age * 2f) * 0.02f);

        protected override void IntroUpdate(float k)
        {
            art.localScale = Vector3.one * Mathf.Lerp(0.3f, 1f, Mathf.SmoothStep(0f, 1f, k));
            if (Random.value < 0.3f) ParticleFX.Play(ParticleFX.Kind.Smoke, (Vector2)transform.position + new Vector2(Random.Range(-1.5f, 1.5f), 1.5f), Fungus, 1);
        }

        protected override void OnFightStart()
        {
            for (int i = 0; i < PatchSpots.Length; i++) GrowPatch(PatchSpots[i]);
            nextAct = 1.5f;
        }

        protected override void OnResetFight()
        {
            foreach (Transform p in patches) if (p != null) Destroy(p.gameObject);
            patches.Clear();
            foreach (SpriteRenderer f in flora) if (f != null) f.enabled = true;
            growth = 1f;
            act = Act.Idle; actTime = 0f; cycle = 0;
            art.localScale = Vector3.one * 0.3f;
        }

        protected override void OnPhaseChanged(int newPhase)
        {
            GameplayEvents.RaiseMessage("¡Se extiende! Ahora le salen hifas del techo.");
        }

        protected override void DefeatUpdate(float k)
        {
            art.localScale = new Vector3(growth * (1f - k * 0.7f), growth * (1f - k), 1f);
            if (Random.value < 0.5f) ParticleFX.Play(ParticleFX.Kind.Smoke, (Vector2)transform.position + Vector2.up * Random.Range(0.5f, 2f), Fungus, 1);
        }

        // ---------------------------------------------------------------- pelea

        protected override void Animate(float dt)
        {
            if (stage == Stage.Fight) art.localScale = new Vector3(growth * (1f + Mathf.Sin(age * 2.5f) * 0.03f), growth * (1f - Mathf.Sin(age * 2.5f) * 0.03f), 1f);
            for (int i = 0; i < flora.Count; i++)
                if (flora[i] != null) flora[i].transform.localRotation = Quaternion.Euler(0f, 0f, age * 60f + i * 30f);
        }

        protected override void Fight(float dt)
        {
            actTime += dt;
            float speed = phase == 2 ? 1.3f : 1f;
            ContactDamage((Vector2)transform.position + Vector2.up * 1.3f, 1.6f * growth, 10f);

            // Le vuelven a crecer los parches.
            if (patches.Count < PatchSpots.Length)
            {
                regrow -= dt;
                if (regrow <= 0f)
                {
                    regrow = phase == 2 ? 8f : 11f;
                    foreach (Vector2 spot in PatchSpots)
                        if (!patches.Exists(p => p != null && (Vector2)p.localPosition == spot)) { GrowPatch(spot); sfx.Play("Crece", 0.8f); break; }
                }
            }
            for (int i = 0; i < patches.Count; i++)
                if (patches[i] != null) patches[i].localScale = Vector3.one * (1f + Mathf.Sin(age * 4f + i) * 0.05f);

            switch (act)
            {
                case Act.Idle:
                    nextAct -= dt * speed;
                    if (nextAct > 0f) return;
                    cycle++;
                    actTime = 0f;
                    act = phase == 2 && cycle % 3 == 0 ? Act.CeilingHyphae : cycle % 2 == 0 ? Act.Spores : Act.Hyphae;
                    sfx.Charge(act == Act.Spores ? "CargaEsporas" : "CargaHifas", act == Act.Spores ? 0.5f : act == Act.Hyphae ? 0.6f : 0.4f, 0.85f);
                    break;
                case Act.Hyphae:
                    if (actTime < 0.6f) return;
                    {
                        float dir = Mathf.Sign(player.Position.x - transform.position.x);
                        Own(Hypha.Grow(new Vector2(transform.position.x + dir * 1.6f, floorY), dir, phase == 2 ? 11f : 8f, false, this).gameObject);
                        if (phase == 2) Own(Hypha.Grow(new Vector2(transform.position.x - dir * 1.6f, floorY), -dir, 6f, false, this).gameObject);
                        sfx.Play("Hifa_Crece");
                    }
                    Done(2.4f);
                    break;
                case Act.Spores:
                    if (actTime < 0.5f) return;
                    for (int i = 0; i < (phase == 2 ? 4 : 3); i++)
                    {
                        float x = ClampArena(player.Position.x + Random.Range(-3.5f, 3.5f), 1.5f);
                        Vector2 from = (Vector2)transform.position + Vector2.up * 2.6f;
                        Lob.Throw(from, new Vector2(x, floorY), 0.9f + i * 0.15f, 6f, Fungus, 0.45f, land => SporeLanded(land)).Sound(Bank, "Espora_Cae");
                    }
                    sfx.Play("Esporas", 0.9f);
                    Done(2.2f);
                    break;
                case Act.CeilingHyphae:
                    if (actTime < 0.4f) return;
                    {
                        float x = ClampArena(player.Position.x, 1.5f);
                        Own(Hypha.Grow(new Vector2(x, floorY + 9.6f), 0f, 7f, true, this).gameObject);
                        sfx.Play("Hifa_Techo", new Vector2(x, floorY + 6f));
                    }
                    Done(2f);
                    break;
            }
        }

        private void Done(float wait)
        {
            act = Act.Idle;
            actTime = 0f;
            nextAct = wait;
        }

        private void SporeLanded(Vector2 at)
        {
            if (stage != Stage.Fight) return;
            var go = new GameObject("EsporaCandida");
            go.transform.position = at + Vector2.up * 0.2f;
            SpriteRenderer r = CodeSprites.Add(go.transform, CodeSprites.Circle, Fungus, 20, Vector2.zero, new Vector2(0.5f, 0.4f), "Espora");
            CodeSprites.Add(go.transform, CodeSprites.Circle, new Color(0.35f, 0.3f, 0.35f), 19, Vector2.zero, new Vector2(0.6f, 0.5f), "Borde");
            Breakable b = Breakable.Add(go, 6f, new Vector2(0.8f, 0.7f), Vector2.zero, true);
            b.SetFlash(r);
            b.broken = br => { sfx.Play("Hifa_Rompe", br.transform.position, 0.6f, 1.3f); Destroy(br.gameObject); };
            go.AddComponent<SporeTimer>().Init(this, 4.5f);
            Own(go);
        }

        private void Sprout(Vector2 at)
        {
            if (stage != Stage.Fight || !PlayerAlive) return;
            float dir = Mathf.Sign(player.Position.x - at.x);
            Own(Hypha.Grow(new Vector2(at.x, floorY), dir, 5f, false, this).gameObject);
            sfx.Play("Hifa_Crece", at, 0.75f, 1.2f);
        }

        private void GrowPatch(Vector2 spot)
        {
            var go = new GameObject("ParcheBlanco");
            go.transform.SetParent(art, false);
            go.transform.localPosition = spot;
            CodeSprites.Add(go.transform, CodeSprites.Circle, new Color(0.55f, 0.5f, 0.45f), 14, Vector2.zero, new Vector2(1.1f, 0.85f), "Borde");
            CodeSprites.Add(go.transform, CodeSprites.Circle, new Color(1f, 1f, 0.95f), 15, Vector2.zero, new Vector2(0.95f, 0.7f), "Parche");
            CodeSprites.Add(go.transform, CodeSprites.Circle, new Color(0.9f, 0.88f, 0.75f), 16, new Vector2(0.15f, -0.1f), new Vector2(0.3f, 0.2f), "Grumo");
            var hookGo = new GameObject("GanchoParche");
            hookGo.transform.SetParent(go.transform, false);
            hookGo.transform.localPosition = new Vector3(0f, 0.55f, 0f);
            FlossHook hook = hookGo.AddComponent<FlossHook>();
            hook.Configure(0.7f, true, 3.6f);
            Transform patch = go.transform;
            hook.Ripped += _ =>
            {
                patches.Remove(patch);
                ParticleFX.Play(ParticleFX.Kind.Burst, patch.position, Fungus, 14);
                sfx.Play("Parche_Arranca", patch.position);
                if (stage == Stage.Fight)
                {
                    ripping = true;
                    health.ApplyDamage(DamageInfo.Create(health.Data.maxHealth * 0.08f, DamageKind.Environment, Team.Player, patch.position));
                    ripping = false;
                    SpeedBanner.Show("¡PARCHE ARRANCADO!", Fungus, 0.8f);
                    if (patches.Count == 0) GameplayEvents.RaiseMessage("¡Sin parches! Ahora sí le entra todo.");
                }
                regrow = Mathf.Max(regrow, phase == 2 ? 8f : 11f);
                Destroy(patch.gameObject);
            };
            patches.Add(patch);
        }

        // ---------------------------------------------------------------- piezas

        /// <summary>Espora en el piso: si no la rompes a tiempo, brota en una hifa.</summary>
        private class SporeTimer : MonoBehaviour
        {
            private CandidaBoss boss;
            private float timer;
            public void Init(CandidaBoss owner, float seconds) { boss = owner; timer = seconds; }
            private void Update()
            {
                timer -= Time.deltaTime;
                transform.localScale = Vector3.one * (1f + Mathf.Max(0f, 1.5f - timer) * 0.3f);
                if (timer > 0f) return;
                if (boss != null) boss.Sprout(transform.position);
                Destroy(gameObject);
            }
        }

        /// <summary>
        /// HIFA: filamento blanco que crece (por el piso hacia 'dir', o colgando del techo) y te atora: te frena y te
        /// lastima mientras la tocas. Se rompe a balazos. Dura unos segundos.
        /// </summary>
        private class Hypha : MonoBehaviour
        {
            private Vector2 origin;
            private float dir, maxLength, length, life = 9f, tick;
            private bool hanging;
            private Transform strand;
            private SpriteRenderer main;

            public static Hypha Grow(Vector2 origin, float dir, float length, bool fromCeiling, CandidaBoss boss)
            {
                var go = new GameObject(fromCeiling ? "HifaTecho" : "Hifa");
                go.transform.position = origin;
                Hypha h = go.AddComponent<Hypha>();
                h.origin = origin;
                h.dir = dir == 0f ? 1f : Mathf.Sign(dir);
                h.maxLength = length;
                h.hanging = fromCeiling;
                h.strand = new GameObject("Filamento").transform;
                h.strand.SetParent(go.transform, false);
                CodeSprites.Add(h.strand, CodeSprites.Square, new Color(0.5f, 0.45f, 0.45f), 17, new Vector2(0.5f, 0f), new Vector2(1f, 0.28f), "Borde");
                h.main = CodeSprites.Add(h.strand, CodeSprites.Square, Fungus, 18, new Vector2(0.5f, 0f), new Vector2(1f, 0.18f), "Hifa");
                for (int i = 0; i < 5; i++)
                {
                    SpriteRenderer twig = CodeSprites.Add(h.strand, CodeSprites.Square, Fungus, 18, new Vector2(0.15f + i * 0.2f, 0.12f), new Vector2(0.05f, 0.3f), "Rama");
                    twig.transform.localRotation = Quaternion.Euler(0f, 0f, i % 2 == 0 ? 35f : -35f);
                }
                Breakable b = Breakable.Add(go, 14f, new Vector2(0.6f, 0.6f), Vector2.zero, true);
                b.SetFlash(h.main);
                b.broken = br => { BossSfx.At(Bank, "Hifa_Rompe", br.transform.position, 0.8f); Destroy(br.gameObject); };
                return h;
            }

            private void Update()
            {
                float dt = Time.deltaTime;
                life -= dt;
                if (life <= 0f) { Destroy(gameObject); return; }
                length = Mathf.MoveTowards(length, maxLength, maxLength / 1.1f * dt);
                // Filamento: escalado sobre su eje (horizontal en el piso; vertical, colgando, desde el techo).
                strand.localRotation = Quaternion.Euler(0f, 0f, hanging ? -90f : (dir > 0f ? 0f : 180f));
                strand.localScale = new Vector3(Mathf.Max(0.01f, length), 1f, 1f);
                Vector2 tipPos = hanging ? origin + Vector2.down * length : origin + Vector2.right * dir * length;
                Hurtbox box = GetComponent<Hurtbox>();
                if (box != null)
                {
                    // En el piso la caja sube hasta la altura de tus cápsulas: se rompe a balazos (y tapa los tiros bajos).
                    Vector2 center = (origin + tipPos) * 0.5f - (Vector2)transform.position + (hanging ? Vector2.zero : Vector2.up * 0.8f);
                    box.SetBox(center, hanging ? new Vector2(0.6f, Mathf.Max(0.5f, length)) : new Vector2(Mathf.Max(0.5f, length), 1.6f));
                }
                if (main != null && main.color != Fungus) main.color = Color.Lerp(main.color, Fungus, dt * 8f);

                PlayerController p = PlayerController.Current;
                if (p == null || !p.Health.IsAlive) return;
                Vector2 pp = p.Position + Vector2.up * 0.5f;
                if (SegmentDistance(pp, origin + Vector2.up * 0.15f, tipPos + Vector2.up * 0.15f) > (hanging ? 0.55f : 0.6f)) return;
                p.ApplySlow(0.5f, 0.25f);
                tick -= dt;
                if (tick > 0f) return;
                tick = 0.8f;
                DamageInfo info = DamageInfo.Create(4f, DamageKind.Environment, Team.Enemy, tipPos);
                info.blockable = false;
                info.knockback = 0f;
                if (p.Health.ApplyDamage(info).outcome == HitOutcome.Damaged) BossSfx.At(Bank, "Hifa_Pica", p.Position, 0.7f);
            }
        }
    }
}
