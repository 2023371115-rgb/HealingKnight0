using System.Collections.Generic;
using HealingKnight.Core.Damage;
using HealingKnight.Gameplay.Audio;
using HealingKnight.Gameplay.Effects;
using HealingKnight.Gameplay.Flight;
using HealingKnight.Gameplay.Hazards;
using HealingKnight.Gameplay.Level;
using UnityEngine;

namespace HealingKnight.Gameplay.Enemies
{
    /// <summary>
    /// MINIJEFE DEL ESTÓMAGO: la H. pylori MADRE de la colonia (jefe de CONTROL DE ZONA, figuras básicas).
    ///  - MICROAMBIENTE PROTECTOR: su ureasa convierte la urea en amoniaco y neutraliza el ácido a su alrededor. En el
    ///    juego es una burbuja turquesa: mientras la tiene, tus cápsulas le hacen muy poco. Se rompe con una BOMBA,
    ///    con muchas cápsulas seguidas o si la llevas a un CHORRO DE ÁCIDO de la arena (tres glándulas que escupen
    ///    a ritmo: brillan antes). Sin burbuja queda mareada y le entra todo un rato.
    ///  - LATIGAZO con el flagelo (avisa con una línea), se ENTIERRA en el moco y sale debajo de ti (el piso se
    ///    abulta), y suelta CRÍAS.
    ///  - FASE 2 (media vida): muerde la pared y abre ÚLCERAS (charcos que queman) y todo va más rápido.
    /// </summary>
    public class HPyloriMotherBoss : MiniBossBase
    {
        [SerializeField] private EnemyHealth minionPrefab;
        [SerializeField] private EnemyData minionData;

        private enum Act { Move, WhipAim, Whip, Sink, Travel, Rise, Spawn, Ulcer }

        private Act act = Act.Move;
        private float actTime, nextAct = 2f;
        private int cycle;
        private float cloud = 100f, exposed, cloudRegrow;
        private bool CloudUp => cloud > 0f && exposed <= 0f;
        private Vector2 whipDir;
        private float whipAngle;
        private float travelX;
        private bool hidden;   // enterrada en el moco

        private SpriteRenderer body, bodyLine, cloudGlow, cloudRing, whipLine;
        private Transform flagella, dizzy, bulge;
        private readonly List<Transform> tails = new List<Transform>();
        private readonly List<Jet> jets = new List<Jet>();

        private static readonly Color Spiral = new Color(0.35f, 0.75f, 0.55f);
        private static readonly Color CloudColor = new Color(0.35f, 0.95f, 0.9f);
        private static readonly Color Acid = new Color(0.6f, 1f, 0.25f);

        protected override float IntroTime => 2.4f;

        // ---------------------------------------------------------------- arte

        protected override void BuildArt()
        {
            Color line = new Color(0.08f, 0.2f, 0.15f);
            cloudGlow = CodeSprites.Add(art, CodeSprites.Glow, new Color(CloudColor.r, CloudColor.g, CloudColor.b, 0.45f), 2, new Vector2(0f, 1.3f), new Vector2(6.2f, 5.2f), "Microambiente");
            cloudRing = CodeSprites.Add(art, CodeSprites.Ring, new Color(CloudColor.r, CloudColor.g, CloudColor.b, 0.8f), 3, new Vector2(0f, 1.3f), new Vector2(4.6f, 3.8f), "Burbuja");

            flagella = new GameObject("Flagelos").transform;
            flagella.SetParent(art, false);
            flagella.localPosition = new Vector3(1.6f, 1.3f, 0f);
            for (int i = 0; i < 4; i++)
            {
                var t = new GameObject("Flagelo").transform;
                t.SetParent(flagella, false);
                t.localRotation = Quaternion.Euler(0f, 0f, -30f + i * 20f);
                CodeSprites.Add(t, CodeSprites.Capsule, line, 8, new Vector2(0.9f, 0f), new Vector2(1.9f, 0.36f), "Borde");
                CodeSprites.Add(t, CodeSprites.Capsule, new Color(0.6f, 0.9f, 0.7f), 9, new Vector2(0.9f, 0f), new Vector2(1.8f, 0.2f), "Flagelo");
                tails.Add(t);
            }

            // Cuerpo en espiral: cápsulas encimadas un poco giradas (la forma de "S" de la bacteria).
            bodyLine = CodeSprites.Add(art, CodeSprites.Capsule, line, 10, new Vector2(0f, 1.3f), new Vector2(3.6f, 3.2f), "Contorno");
            body = CodeSprites.Add(art, CodeSprites.Capsule, Spiral, 11, new Vector2(0f, 1.3f), new Vector2(3.4f, 2.8f), "Cuerpo");
            for (int i = 0; i < 4; i++)
            {
                SpriteRenderer band = CodeSprites.Add(art, CodeSprites.Square, new Color(0.2f, 0.5f, 0.35f, 0.8f), 12,
                    new Vector2(-1.1f + i * 0.75f, 1.3f), new Vector2(0.2f, 1.1f), "Espira");
                band.transform.localRotation = Quaternion.Euler(0f, 0f, 25f);
            }
            // Cara (mira a la izquierda: hacia ti).
            CodeSprites.Add(art, CodeSprites.Circle, Color.white, 13, new Vector2(-1.05f, 1.55f), new Vector2(0.5f, 0.55f), "Ojo");
            CodeSprites.Add(art, CodeSprites.Circle, Color.white, 13, new Vector2(-0.45f, 1.55f), new Vector2(0.5f, 0.55f), "Ojo");
            CodeSprites.Add(art, CodeSprites.Circle, line, 14, new Vector2(-1.12f, 1.5f), new Vector2(0.22f, 0.26f), "Pupila");
            CodeSprites.Add(art, CodeSprites.Circle, line, 14, new Vector2(-0.52f, 1.5f), new Vector2(0.22f, 0.26f), "Pupila");
            SpriteRenderer brow = CodeSprites.Add(art, CodeSprites.Square, line, 15, new Vector2(-1.05f, 1.86f), new Vector2(0.55f, 0.1f), "Ceja");
            brow.transform.localRotation = Quaternion.Euler(0f, 0f, -18f);
            brow = CodeSprites.Add(art, CodeSprites.Square, line, 15, new Vector2(-0.45f, 1.86f), new Vector2(0.55f, 0.1f), "Ceja");
            brow.transform.localRotation = Quaternion.Euler(0f, 0f, 18f);
            CodeSprites.Add(art, CodeSprites.Capsule, line, 14, new Vector2(-0.8f, 1.05f), new Vector2(0.7f, 0.4f), "Boca");
            // Corona: es la madre.
            for (int i = 0; i < 3; i++)
                CodeSprites.Add(art, CodeSprites.Circle, new Color(1f, 0.85f, 0.3f), 13, new Vector2(-0.4f + i * 0.4f, 2.1f + (i == 1 ? 0.15f : 0f)), new Vector2(0.28f, 0.28f), "Corona");

            dizzy = new GameObject("Mareo").transform;
            dizzy.SetParent(art, false);
            dizzy.localPosition = new Vector3(-0.6f, 2.5f, 0f);
            for (int i = 0; i < 3; i++)
                CodeSprites.Add(dizzy, CodeSprites.Circle, new Color(1f, 0.95f, 0.5f), 20, new Vector2(Mathf.Cos(i * 2.1f) * 0.55f, Mathf.Sin(i * 2.1f) * 0.2f), new Vector2(0.2f, 0.2f), "Estrella");
            dizzy.gameObject.SetActive(false);

            whipLine = CodeSprites.Add(transform, CodeSprites.Square, new Color(1f, 0.3f, 0.3f, 0f), 30, Vector2.zero, new Vector2(1f, 0.12f), "Aviso");

            if (hurtbox != null) hurtbox.SetBox(new Vector2(0f, 1.3f), new Vector2(3.4f, 1.6f));
            health.SetFlashRenderers(body, bodyLine);
            health.DamageScale = info => CloudUp ? 0.2f : 1f;
            health.Hit += OnHit;
        }

        protected override void Awake()
        {
            base.Awake();
            art.localScale = Vector3.zero;   // sale del moco en la presentación
        }

        private void OnHit(DamageInfo info, HitResult result)
        {
            if (!CloudUp || info.sourceTeam != Core.Combat.Team.Player) return;
            cloud -= info.fromBomb ? 999f : info.amount * 1.6f;
            if (cloud <= 0f) BreakCloud(info.fromBomb ? "¡La BOMBA rompió su burbuja de amoniaco!" : "¡Tantas cápsulas rompieron su burbuja!");
        }

        private void BreakCloud(string why)
        {
            cloud = 0f;
            exposed = 6f;
            ParticleFX.Play(ParticleFX.Kind.Burst, transform.position + Vector3.up * 1.3f, CloudColor, 22);
            Sfx.EffectAt("Placa_Rompe", transform.position, 0.8f);
            SpeedBanner.Show("¡SIN PROTECCIÓN!", CloudColor, 1f);
            GameplayEvents.RaiseMessage(why + " Sin su microambiente, el ácido y tus cápsulas sí le hacen daño. ¡Ahora!");
        }

        // ---------------------------------------------------------------- presentación y reinicio

        protected override void Idle(float dt)
        {
            art.localScale = Vector3.zero;
        }

        protected override void IntroUpdate(float k)
        {
            float s = k < 0.7f ? Mathf.Lerp(0f, 1.15f, k / 0.7f) : Mathf.Lerp(1.15f, 1f, (k - 0.7f) / 0.3f);
            art.localScale = Vector3.one * s;
            if (Random.value < 0.3f) ParticleFX.Play(ParticleFX.Kind.Smoke, new Vector2(transform.position.x + Random.Range(-1.5f, 1.5f), floorY + 0.1f), new Color(0.7f, 0.9f, 0.8f), 1);
        }

        protected override void OnFightStart()
        {
            BuildJets();
            nextAct = 1.2f;
        }

        protected override void OnResetFight()
        {
            foreach (Jet j in jets) if (j != null) Destroy(j.gameObject);
            jets.Clear();
            if (bulge != null) Destroy(bulge.gameObject);
            cloud = 100f; exposed = 0f;
            act = Act.Move; actTime = 0f; cycle = 0;
            art.localScale = Vector3.zero;
            SetVisible(true);
        }

        protected override void OnPhaseChanged(int newPhase)
        {
            GameplayEvents.RaiseMessage("¡Se enojó! Ahora muerde la pared y abre ÚLCERAS: así daña la H. pylori el estómago de verdad (gastritis y úlceras).");
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            foreach (Jet j in jets) if (j != null) Destroy(j.gameObject);
            if (bulge != null) Destroy(bulge.gameObject);
        }

        protected override void DefeatUpdate(float k)
        {
            art.localRotation = Quaternion.Euler(0f, 0f, k * 540f);
            art.localScale = new Vector3(1f - k, (1f - k) * 0.6f, 1f);
            if (k >= 1f) foreach (Jet j in jets) if (j != null) Destroy(j.gameObject);
        }

        // ---------------------------------------------------------------- pelea

        protected override void Animate(float dt)
        {
            for (int i = 0; i < tails.Count; i++)
                tails[i].localRotation = Quaternion.Euler(0f, 0f, -30f + i * 20f + Mathf.Sin(age * 9f + i) * 12f);
            if (exposed > 0f)
            {
                exposed -= dt;
                if (exposed <= 0f) { cloud = 100f; GameplayEvents.RaiseMessage("Volvió a armar su burbuja de amoniaco."); }
            }
            bool up = CloudUp && !hidden;
            if (cloudGlow != null) cloudGlow.enabled = up;
            if (cloudRing != null)
            {
                cloudRing.enabled = up;
                float k = Mathf.Clamp01(cloud / 100f);
                cloudRing.color = new Color(CloudColor.r, CloudColor.g, CloudColor.b, 0.25f + 0.6f * k);
            }
            if (dizzy != null)
            {
                dizzy.gameObject.SetActive(exposed > 0f && stage == Stage.Fight && !hidden);
                dizzy.localRotation = Quaternion.Euler(0f, 0f, age * 360f);
            }
            if (whipLine != null && act != Act.WhipAim) whipLine.color = new Color(1f, 0.3f, 0.3f, 0f);
        }

        protected override void Fight(float dt)
        {
            actTime += dt;
            float speed = phase == 2 ? 1.35f : 1f;
            ContactDamage((Vector2)transform.position + Vector2.up * 1.3f, 1.4f, 10f);
            CheckJets();

            switch (act)
            {
                case Act.Move:
                {
                    // Se arrastra hacia ti (más despacio si está mareada).
                    float target = ClampArena(player.Position.x + (player.Position.x < transform.position.x ? 3f : -3f), 2f);
                    float v = (exposed > 0f ? 0.8f : 2.2f) * speed;
                    Vector3 p = transform.position;
                    p.x = Mathf.MoveTowards(p.x, target, v * dt);
                    p.y = floorY;
                    transform.position = p;
                    art.localScale = new Vector3(player.Position.x > p.x ? -1f : 1f, 1f, 1f);
                    nextAct -= dt * speed;
                    if (nextAct <= 0f && exposed <= 0f) ChooseAct();
                    break;
                }
                case Act.WhipAim:
                {
                    Vector2 c = (Vector2)transform.position + Vector2.up * 1.3f;
                    whipDir = ((player.Position + Vector2.up * 0.8f) - c).normalized;
                    PlaceWhipLine(c, whipDir, 6f, new Color(1f, 0.3f, 0.3f, 0.25f + Mathf.Abs(Mathf.Sin(actTime * 20f)) * 0.4f));
                    if (actTime >= 0.65f / speed) { act = Act.Whip; actTime = 0f; whipAngle = Mathf.Atan2(whipDir.y, whipDir.x) * Mathf.Rad2Deg + 35f; Sfx.EffectAt("Jugador_Dash", c, 0.5f); }
                    break;
                }
                case Act.Whip:
                {
                    // Barrido de 70° con el flagelo.
                    Vector2 c = (Vector2)transform.position + Vector2.up * 1.3f;
                    float a = (whipAngle - 70f * Mathf.Clamp01(actTime / 0.3f)) * Mathf.Deg2Rad;
                    Vector2 d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                    PlaceWhipLine(c, d, 6f, new Color(0.7f, 1f, 0.8f, 0.9f));
                    if (PlayerAlive && SegmentDistance(player.Position + Vector2.up * 0.8f, c, c + d * 6f) < 0.6f) HurtPlayer(player.Position + Vector2.up * 0.8f, 0.5f, 12f, 6f);
                    if (actTime >= 0.35f) EndAct(1.6f);
                    break;
                }
                case Act.Sink:
                    art.localScale = new Vector3(art.localScale.x, Mathf.Max(0f, 1f - actTime / 0.4f), 1f);
                    if (actTime >= 0.4f)
                    {
                        SetVisible(false);
                        health.Invulnerable = true;
                        travelX = transform.position.x;
                        bulge = MakeBulge();
                        act = Act.Travel; actTime = 0f;
                    }
                    break;
                case Act.Travel:
                    travelX = Mathf.MoveTowards(travelX, ClampArena(player.Position.x, 1.5f), 6.5f * speed * dt);
                    if (bulge != null)
                    {
                        bulge.position = new Vector3(travelX, floorY, 0f);
                        bulge.localScale = Vector3.one * (actTime > 1.4f ? 1.3f + Mathf.Sin(actTime * 40f) * 0.15f : 1f);
                    }
                    if (actTime >= 2f / speed)
                    {
                        transform.position = new Vector3(travelX, floorY, 0f);
                        if (bulge != null) Destroy(bulge.gameObject);
                        SetVisible(true);
                        health.Invulnerable = false;
                        HurtPlayer(new Vector2(travelX, floorY + 0.9f), 1.6f, 14f, 7f);
                        ParticleFX.Play(ParticleFX.Kind.Burst, new Vector2(travelX, floorY + 0.3f), new Color(0.8f, 0.95f, 0.85f), 14);
                        Sfx.EffectAt("Lombriz_Ruge", transform.position, 0.5f);
                        act = Act.Rise; actTime = 0f;
                    }
                    break;
                case Act.Rise:
                    art.localScale = new Vector3(Mathf.Sign(art.localScale.x == 0f ? 1f : art.localScale.x), Mathf.Min(1f, actTime / 0.3f), 1f);
                    if (actTime >= 0.5f) EndAct(1.2f);
                    break;
                case Act.Spawn:
                    if (actTime >= 0.5f)
                    {
                        int alive = 0;
                        foreach (GameObject g in spawned) if (g != null && g.GetComponent<EnemyHealth>() != null && g.GetComponent<EnemyHealth>().IsAlive) alive++;
                        if (minionPrefab != null && alive < 4)
                            for (int i = 0; i < 2; i++)
                            {
                                EnemyHealth m = Instantiate(minionPrefab, new Vector3(ClampArena(transform.position.x + (i == 0 ? -2.2f : 2.2f)), floorY + 0.2f, 0f), Quaternion.identity);
                                if (minionData != null) m.Configure(minionData, health.Table);
                                Own(m.gameObject);
                            }
                        ParticleFX.Play(ParticleFX.Kind.Sparkle, transform.position + Vector3.up * 1.3f, Spiral, 12);
                        EndAct(1.4f);
                    }
                    break;
                case Act.Ulcer:
                    if (actTime >= 0.6f)
                    {
                        for (int i = 0; i < 2; i++)
                        {
                            float x = ClampArena(player.Position.x + (i == 0 ? 0f : Random.Range(-3f, 3f)), 1.5f);
                            Own(FirePatch.Spawn(new Vector2(x, floorY), 2.4f, 6f, 8f, Acid).gameObject);
                        }
                        Sfx.EffectAt("Lombriz_Retumbo", transform.position, 0.6f);
                        EndAct(1.4f);
                    }
                    break;
            }
        }

        private void ChooseAct()
        {
            cycle++;
            actTime = 0f;
            int pick = cycle % (phase == 2 ? 4 : 3);
            if (pick == 0) { act = Act.WhipAim; return; }
            if (pick == 1) { act = Act.Sink; Sfx.EffectAt("Lombriz_Retumbo", transform.position, 0.5f); return; }
            if (pick == 2) { act = Act.Spawn; return; }
            act = Act.Ulcer;
            SpeedBanner.Show("¡ÚLCERA!", Acid, 0.8f);
        }

        private void EndAct(float wait)
        {
            act = Act.Move;
            actTime = 0f;
            nextAct = wait;
            art.localScale = new Vector3(Mathf.Sign(art.localScale.x == 0f ? 1f : art.localScale.x), 1f, 1f);
        }

        private void PlaceWhipLine(Vector2 from, Vector2 dir, float length, Color color)
        {
            if (whipLine == null) return;
            whipLine.transform.position = from + dir * length * 0.5f;
            whipLine.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
            whipLine.transform.localScale = new Vector3(length, 0.14f, 1f);
            whipLine.color = color;
        }

        private void SetVisible(bool on)
        {
            hidden = !on;
            foreach (SpriteRenderer r in art.GetComponentsInChildren<SpriteRenderer>(true)) r.enabled = on;
        }

        private Transform MakeBulge()
        {
            var go = new GameObject("Bulto");
            CodeSprites.Add(go.transform, CodeSprites.Circle, new Color(0.25f, 0.35f, 0.3f), 25, Vector2.zero, new Vector2(2.2f, 0.9f), "Borde");
            CodeSprites.Add(go.transform, CodeSprites.Circle, new Color(0.55f, 0.8f, 0.65f), 26, new Vector2(0f, 0.03f), new Vector2(2f, 0.75f), "Bulto");
            return go.transform;
        }

        // ---------------------------------------------------------------- chorros de ácido de la arena

        private void BuildJets()
        {
            foreach (Jet j in jets) if (j != null) Destroy(j.gameObject);
            jets.Clear();
            float w = arenaTo - arenaFrom;
            float[] xs = { arenaFrom + w * 0.22f, arenaFrom + w * 0.5f, arenaFrom + w * 0.78f };
            for (int i = 0; i < xs.Length; i++) jets.Add(Jet.Create(new Vector2(xs[i], floorY), 5.5f, i * 1.6f));
        }

        private void CheckJets()
        {
            foreach (Jet j in jets)
            {
                if (j == null || !j.Firing) continue;
                if (PlayerAlive && Mathf.Abs(player.Position.x - j.X) < 0.75f && player.Position.y < floorY + 5f)
                    HurtPlayer(player.Position + Vector2.up * 0.8f, 0.6f, 9f, 4f, false);
                if (CloudUp && act != Act.Travel && Mathf.Abs(transform.position.x - j.X) < 1.6f)
                    BreakCloud("¡La llevaste al CHORRO DE ÁCIDO y se le deshizo la burbuja!");
            }
        }

        /// <summary>Glándula del estómago que escupe un chorro de ácido a ritmo (brilla antes de disparar).</summary>
        private class Jet : MonoBehaviour
        {
            private float height, timer, cycleTime = 4.8f;
            private SpriteRenderer column, glow, mouth;
            public bool Firing { get; private set; }
            public float X => transform.position.x;

            public static Jet Create(Vector2 at, float height, float phase)
            {
                var go = new GameObject("ChorroAcido");
                go.transform.position = at;
                Jet j = go.AddComponent<Jet>();
                j.height = height;
                j.timer = phase;
                j.mouth = CodeSprites.Add(go.transform, CodeSprites.Circle, new Color(0.3f, 0.45f, 0.1f), 6, new Vector2(0f, 0.05f), new Vector2(1.2f, 0.4f), "Glandula");
                j.glow = CodeSprites.Add(go.transform, CodeSprites.Glow, new Color(Acid.r, Acid.g, Acid.b, 0f), 7, new Vector2(0f, 0.3f), new Vector2(1.6f, 1.2f), "Aviso");
                j.column = CodeSprites.Add(go.transform, CodeSprites.Capsule, new Color(Acid.r, Acid.g, Acid.b, 0.85f), 33, new Vector2(0f, height * 0.5f), new Vector2(height, 1.8f), "Chorro");
                j.column.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                j.column.enabled = false;
                return j;
            }

            private void Update()
            {
                timer += Time.deltaTime;
                float t = timer % cycleTime;
                bool warn = t > 2.4f && t < 3.4f;
                Firing = t >= 3.4f && t < 4.8f;
                glow.color = new Color(Acid.r, Acid.g, Acid.b, warn ? 0.3f + Mathf.Abs(Mathf.Sin(timer * 16f)) * 0.5f : Firing ? 0.6f : 0f);
                column.enabled = Firing;
                if (Firing)
                {
                    column.transform.localScale = new Vector3(height, 1.8f + Mathf.Sin(timer * 30f) * 0.16f, 1f);
                    if (Random.value < 0.4f) ParticleFX.Play(ParticleFX.Kind.Sparkle, (Vector2)transform.position + new Vector2(Random.Range(-0.4f, 0.4f), Random.Range(0.5f, height)), Acid, 1);
                }
            }
        }
    }
}
