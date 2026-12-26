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
    ///  - La burbuja muestra GRIETAS según la protección que le queda (no según su vida) y siempre se rompe con la misma
    ///    secuencia (aro que estalla y pedazos), la rompa una bomba, los disparos o un chorro.
    ///  - LATIGAZO con el flagelo (avisa con una línea), se ENTIERRA en el moco y sale debajo de ti (el piso se
    ///    abulta), y suelta CRÍAS.
    ///  - FASE 2 (media vida): transición (tiembla y no le entra nada), PIERDE la burbuja para siempre y abre ÚLCERAS
    ///    en puntos fijos del piso (avisan antes, nunca se activan debajo de ti y siempre dejan piso seguro: las
    ///    plataformas quedan encima de dos de ellas). Ataca más: latigazo doble, se entierra más rápido y los chorros
    ///    van más seguido.
    /// </summary>
    public class HPyloriMotherBoss : MiniBossBase
    {
        [SerializeField] private EnemyHealth minionPrefab;
        [SerializeField] private EnemyData minionData;

        /// <summary>Carpeta de sus sonidos (Audio/Resources/SFX): espiral que taladra el moco, burbuja y ácido.</summary>
        private const string Bank = "Jefe_HPyloriMadre";
        protected override string SoundBank => Bank;

        private enum Act { Move, WhipAim, Whip, Sink, Travel, Rise, Spawn }

        private Act act = Act.Move;
        private float actTime, nextAct = 2f;
        private int cycle;
        private float cloud = 100f, exposed;
        private bool cloudGone;          // fase 2: la perdió para siempre
        private float transition;        // transición a la fase 2
        private bool secondSweep;        // fase 2: el latigazo es doble
        private bool CloudUp => !cloudGone && cloud > 0f && exposed <= 0f;
        private static readonly float[] UlcerSpots = { 0.1f, 0.36f, 0.64f, 0.9f };   // fracción de la arena (lejos de los chorros)
        private Vector2 whipDir;
        private float whipAngle;
        private float travelX;
        private bool hidden;   // enterrada en el moco

        private SpriteRenderer body, bodyLine, cloudGlow, cloudRing, whipLine;
        private Transform flagella, dizzy, bulge, cracksSmall, cracksBig;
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

            cracksSmall = Cracks("GrietasChicas", new[] { 20f, 140f, 260f }, 0.5f);
            cracksBig = Cracks("GrietasGrandes", new[] { 60f, 100f, 190f, 230f, 310f }, 0.85f);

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

        /// <summary>Grietas dibujadas sobre la burbuja (rayitas en zigzag en su orilla).</summary>
        private Transform Cracks(string name, float[] angles, float length)
        {
            var root = new GameObject(name).transform;
            root.SetParent(art, false);
            root.localPosition = new Vector3(0f, 1.3f, 0f);
            Color c = new Color(0.1f, 0.4f, 0.45f, 0.95f);
            foreach (float a in angles)
            {
                float rad = a * Mathf.Deg2Rad;
                Vector2 edge = new Vector2(Mathf.Cos(rad) * 2.25f, Mathf.Sin(rad) * 1.85f);
                Vector2 inward = -edge.normalized;
                for (int k = 0; k < 2; k++)
                {
                    Vector2 p = edge + inward * (k * length * 0.5f + length * 0.25f);
                    SpriteRenderer seg = CodeSprites.Add(root, CodeSprites.Square, c, 4, p, new Vector2(length * 0.55f, 0.07f), "Grieta");
                    seg.transform.localRotation = Quaternion.Euler(0f, 0f, a + 90f + (k == 0 ? 25f : -25f));
                }
            }
            root.gameObject.SetActive(false);
            return root;
        }

        private void OnHit(DamageInfo info, HitResult result)
        {
            if (!CloudUp || info.sourceTeam != Team.Player) return;
            cloud -= info.fromBomb ? 999f : info.amount * 1.6f;
            if (cloud > 0f) sfx.Play("Burbuja_Golpe", 0.45f, 0.9f + 0.5f * (1f - cloud / 100f));   // más agudo entre más cerca está de romperse
            if (cloud <= 0f) BreakCloud(info.fromBomb ? "¡La bomba rompió su burbuja!" : "¡Rompiste su burbuja a disparos!");
        }

        private void BreakCloud(string why)
        {
            cloud = 0f;
            exposed = 6f;
            PopBubble();
            SpeedBanner.Show("¡SIN PROTECCIÓN!", CloudColor, 1f);
            GameplayEvents.RaiseMessage(why + " ¡Ataca ahora!");
        }

        /// <summary>La MISMA ruptura para todas las causas: el aro se infla y estalla en pedazos.</summary>
        private void PopBubble()
        {
            Vector2 c = (Vector2)transform.position + Vector2.up * 1.3f;
            BubblePop.Spawn(c, CloudColor);
            ParticleFX.Play(ParticleFX.Kind.Burst, c, CloudColor, 22);
            sfx.Play("Burbuja_Rompe", c);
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
            cloudGone = false; transition = 0f; secondSweep = false;
            act = Act.Move; actTime = 0f; cycle = 0;
            art.localScale = Vector3.zero;
            SetVisible(true);
        }

        protected override void OnPhaseChanged(int newPhase)
        {
            if (newPhase != 2) return;
            // Corta lo que estuviera haciendo y vuelve a la superficie.
            sfx.CancelAll();
            if (bulge != null) Destroy(bulge.gameObject);
            SetVisible(true);
            art.localScale = new Vector3(Mathf.Sign(art.localScale.x == 0f ? 1f : art.localScale.x), 1f, 1f);
            act = Act.Move; actTime = 0f; secondSweep = false;
            // Pierde su burbuja PARA SIEMPRE (misma ruptura de siempre).
            if (!cloudGone && (cloud > 0f || exposed > 0f)) PopBubble();
            cloudGone = true;
            exposed = 0f;
            transition = 1.6f;
            health.Invulnerable = true;
            foreach (Jet j in jets) if (j != null) j.SetFast();
            // Úlceras en puntos fijos, nunca debajo del jugador.
            int made = 0;
            foreach (float f in UlcerSpots)
            {
                float x = arenaFrom + (arenaTo - arenaFrom) * f;
                if (PlayerAlive && Mathf.Abs(player.Position.x - x) < 2.6f) continue;
                if (made >= 3) break;
                Own(UlcerZone.Create(new Vector2(x, floorY), 2.6f).gameObject);
                made++;
            }
            GameplayEvents.RaiseMessage("¡Perdió su burbuja y abre ÚLCERAS en el piso (así daña el estómago)! Cuida dónde pisas: arriba de las plataformas estás a salvo.");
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
            if (transition > 0f && art != null)
                art.localPosition = new Vector3(Random.Range(-0.08f, 0.08f), Random.Range(-0.05f, 0.05f), 0f);
            else if (art != null) art.localPosition = Vector3.zero;
            for (int i = 0; i < tails.Count; i++)
                tails[i].localRotation = Quaternion.Euler(0f, 0f, -30f + i * 20f + Mathf.Sin(age * 9f + i) * 12f);
            if (exposed > 0f)
            {
                exposed -= dt;
                if (exposed <= 0f && !cloudGone) { cloud = 100f; sfx.Play("Burbuja_Arma", 0.8f); GameplayEvents.RaiseMessage("Volvió a armar su burbuja."); }
            }
            bool up = CloudUp && !hidden;
            if (cloudGlow != null) cloudGlow.enabled = up;
            if (cloudRing != null)
            {
                cloudRing.enabled = up;
                float k = Mathf.Clamp01(cloud / 100f);
                cloudRing.color = new Color(CloudColor.r, CloudColor.g, CloudColor.b, 0.25f + 0.6f * k);
                // Muy dañada: tiembla (inestable).
                float wobble = up && cloud < 34f ? 1f + Mathf.Sin(age * 28f) * 0.04f : 1f;
                cloudRing.transform.localScale = new Vector3(4.6f * wobble, 3.8f / wobble, 1f);
            }
            // Grietas según la PROTECCIÓN que le queda (no según su vida).
            if (cracksSmall != null) cracksSmall.gameObject.SetActive(up && cloud < 67f);
            if (cracksBig != null) cracksBig.gameObject.SetActive(up && cloud < 34f);
            if (dizzy != null)
            {
                dizzy.gameObject.SetActive(exposed > 0f && stage == Stage.Fight && !hidden);
                dizzy.localRotation = Quaternion.Euler(0f, 0f, age * 360f);
            }
            if (whipLine != null && act != Act.WhipAim) whipLine.color = new Color(1f, 0.3f, 0.3f, 0f);
        }

        protected override void Fight(float dt)
        {
            if (transition > 0f)
            {
                transition -= dt;
                if (transition <= 0f)
                {
                    health.Invulnerable = false;
                    nextAct = 0.8f;
                    SpeedBanner.Show("¡SIN BURBUJA!", Acid, 0.9f);
                }
                return;
            }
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
                    if (actTime >= 0.65f / speed) { act = Act.Whip; actTime = 0f; whipAngle = Mathf.Atan2(whipDir.y, whipDir.x) * Mathf.Rad2Deg + 35f; sfx.Play("Latigo", c, 1f, secondSweep ? 1.12f : 1f); }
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
                    if (actTime >= 0.35f)
                    {
                        if (phase == 2 && !secondSweep)
                        {
                            // Fase 2: segundo latigazo con un aviso más corto.
                            secondSweep = true;
                            act = Act.WhipAim;
                            actTime = 0.3f;
                            sfx.Charge("CargaLatigo", 0.65f / speed - actTime, 0.7f);
                            break;
                        }
                        secondSweep = false;
                        EndAct(phase == 2 ? 1.2f : 1.6f);
                    }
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
                        sfx.Charge("Excava", 2f / speed);   // taladra cada vez más fuerte hasta que sale debajo de ti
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
                        sfx.Play("Sale");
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
                        sfx.Play("Crias", 0.9f);
                        EndAct(1.4f);
                    }
                    break;
            }
        }

        private void ChooseAct()
        {
            cycle++;
            actTime = 0f;
            int pick = cycle % 3;
            if (pick == 0) { act = Act.WhipAim; sfx.Charge("CargaLatigo", 0.65f / (phase == 2 ? 1.35f : 1f), 0.9f); return; }
            if (pick == 1) { act = Act.Sink; sfx.Play("Entierra", 0.9f); return; }
            act = Act.Spawn;
            sfx.Charge("CargaCrias", 0.5f, 0.8f);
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
                    HurtPlayer(player.Position + Vector2.up * 0.8f, 0.6f, 9f, 4f, false, "Quema");
                if (CloudUp && act != Act.Travel && Mathf.Abs(transform.position.x - j.X) < 1.6f)
                    BreakCloud("¡El chorro de ácido deshizo su burbuja!");
            }
        }

        /// <summary>Ruptura de la burbuja: el aro se infla y se desvanece, y salen pedazos que caen.</summary>
        private class BubblePop : MonoBehaviour
        {
            private SpriteRenderer ring;
            private readonly List<Transform> shards = new List<Transform>();
            private readonly List<Vector2> velocity = new List<Vector2>();
            private float t;
            private Color color;

            public static void Spawn(Vector2 at, Color color)
            {
                var go = new GameObject("BurbujaRota");
                go.transform.position = at;
                BubblePop p = go.AddComponent<BubblePop>();
                p.color = color;
                p.ring = CodeSprites.Add(go.transform, CodeSprites.Ring, color, 40, Vector2.zero, new Vector2(4.6f, 3.8f), "Aro");
                for (int i = 0; i < 9; i++)
                {
                    float a = i / 9f * Mathf.PI * 2f;
                    SpriteRenderer s = CodeSprites.Add(go.transform, CodeSprites.Square, color, 41,
                        new Vector2(Mathf.Cos(a) * 2.2f, Mathf.Sin(a) * 1.8f), new Vector2(0.5f, 0.12f), "Pedazo");
                    s.transform.localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg + 90f);
                    p.shards.Add(s.transform);
                    p.velocity.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Random.Range(3f, 5f));
                }
            }

            private void Update()
            {
                float dt = Time.deltaTime;
                t += dt;
                float k = Mathf.Clamp01(t / 0.6f);
                ring.transform.localScale = new Vector3(4.6f, 3.8f, 1f) * (1f + k * 0.6f);
                ring.color = new Color(color.r, color.g, color.b, 1f - k);
                for (int i = 0; i < shards.Count; i++)
                {
                    velocity[i] += Vector2.down * 9f * dt;
                    shards[i].localPosition += (Vector3)(velocity[i] * dt);
                    shards[i].Rotate(0f, 0f, 400f * dt);
                    SpriteRenderer s = shards[i].GetComponent<SpriteRenderer>();
                    s.color = new Color(color.r, color.g, color.b, 1f - k);
                }
                if (t >= 0.6f) Destroy(gameObject);
            }
        }

        /// <summary>
        /// ÚLCERA de la fase 2: un cráter en un punto fijo del piso. Primero avisa (borde que parpadea, sin daño); si
        /// estás parado encima cuando termina el aviso, espera a que te quites. Activa, quema mientras la pisas.
        /// </summary>
        private class UlcerZone : MonoBehaviour
        {
            private float width, warn = 1.6f, tick;
            private bool active;
            private SpriteRenderer edge, crater, glow;

            public static UlcerZone Create(Vector2 at, float width)
            {
                var go = new GameObject("Ulcera");
                go.transform.position = at;
                UlcerZone u = go.AddComponent<UlcerZone>();
                u.width = width;
                u.edge = CodeSprites.Add(go.transform, CodeSprites.Circle, new Color(0.9f, 0.2f, 0.2f, 0f), 7, new Vector2(0f, 0.05f), new Vector2(width + 0.3f, 0.6f), "Borde");
                u.crater = CodeSprites.Add(go.transform, CodeSprites.Circle, new Color(0.35f, 0.04f, 0.06f, 0f), 8, new Vector2(0f, 0.05f), new Vector2(width, 0.45f), "Crater");
                u.glow = CodeSprites.Add(go.transform, CodeSprites.Glow, new Color(Acid.r, Acid.g, Acid.b, 0f), 9, new Vector2(0f, 0.35f), new Vector2(width * 1.2f, 1f), "Acido");
                return u;
            }

            private bool PlayerInside(out Player.PlayerController p)
            {
                p = Player.PlayerController.Current;
                if (p == null || !p.Health.IsAlive) return false;
                Vector2 d = p.Position - (Vector2)transform.position;
                return Mathf.Abs(d.x) < width * 0.5f - 0.15f && d.y < 0.5f && d.y > -0.5f;
            }

            private void Update()
            {
                float dt = Time.deltaTime;
                if (!active)
                {
                    warn -= dt;
                    edge.color = new Color(0.9f, 0.2f, 0.2f, 0.3f + Mathf.Abs(Mathf.Sin(Time.time * 12f)) * 0.6f);
                    if (warn > 0f || PlayerInside(out _)) return;   // nunca se activa debajo de ti
                    active = true;
                    BossSfx.At(Bank, "Ulcera_Abre", transform.position, 0.8f);
                    crater.color = new Color(0.35f, 0.04f, 0.06f, 0.95f);
                    edge.color = new Color(0.9f, 0.25f, 0.25f, 0.9f);
                    ParticleFX.Play(ParticleFX.Kind.Burst, transform.position, new Color(0.8f, 0.2f, 0.2f), 10);
                    return;
                }
                glow.color = new Color(Acid.r, Acid.g, Acid.b, 0.35f + Mathf.Sin(Time.time * 6f) * 0.12f);
                if (Random.value < 0.15f) ParticleFX.Play(ParticleFX.Kind.Sparkle, (Vector2)transform.position + new Vector2(Random.Range(-width * 0.4f, width * 0.4f), 0.2f), Acid, 1);
                tick -= dt;
                if (tick > 0f || !PlayerInside(out Player.PlayerController player)) return;
                tick = 0.8f;
                DamageInfo info = DamageInfo.Create(8f, DamageKind.Environment, Team.Enemy, transform.position);
                info.blockable = false;
                info.knockback = 3f;
                if (player.Health.ApplyDamage(info).outcome == HitOutcome.Damaged) BossSfx.At(Bank, "Quema", player.Position, 0.8f);
            }
        }

        /// <summary>Glándula del estómago que escupe un chorro de ácido a ritmo (brilla antes de disparar).</summary>
        private class Jet : MonoBehaviour
        {
            private float height, timer, cycleTime = 4.8f, warnAt = 2.4f, fireAt = 3.4f;
            private SpriteRenderer column, glow, mouth;
            public bool Firing { get; private set; }
            public float X => transform.position.x;
            private bool warned;

            /// <summary>El chorro de junto se oye claro; los de lejos, apenas.</summary>
            private void Sound(string evento, float volume)
            {
                Player.PlayerController p = Player.PlayerController.Current;
                float near = p != null ? Mathf.Clamp01(1.25f - Mathf.Abs(p.Position.x - X) / 9f) : 0.5f;
                BossSfx.At(Bank, evento, (Vector2)transform.position + Vector2.up, volume * near);
            }

            /// <summary>Fase 2: mismo aviso de 1 s, pero menos descanso entre chorros.</summary>
            public void SetFast() { cycleTime = 3.8f; warnAt = 1.4f; fireAt = 2.4f; }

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
                bool warn = t > warnAt && t < fireAt;
                bool wasFiring = Firing;
                Firing = t >= fireAt && t < cycleTime;
                if (warn && !warned) Sound("Chorro_Avisa", 0.6f);
                if (Firing && !wasFiring) Sound("Chorro", 0.8f);
                warned = warn;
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
