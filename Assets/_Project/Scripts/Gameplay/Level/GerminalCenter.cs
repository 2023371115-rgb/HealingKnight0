using System.Collections.Generic;
using HealingKnight.Gameplay.Audio;
using HealingKnight.Gameplay.Effects;
using HealingKnight.Gameplay.Enemies;
using HealingKnight.Gameplay.Player;
using UnityEngine;

namespace HealingKnight.Gameplay.Level
{
    /// <summary>
    /// CENTRO GERMINAL (amígdalas): aquí los linfocitos B aprenden a reconocer al germen.
    /// - Pasa por él con antígenos: los entrega y empieza a FABRICAR ('makeTime' s; las bolitas se van encendiendo).
    /// - Mientras fabrica hay que DEFENDERLO: cada germen pegado al centro le baja la energía. Si llega a 0 se APAGA un
    ///   rato y se pierde lo que estaba fabricando. El Absceso también lo apaga escupiéndole pus (<see cref="Hit"/>).
    /// - Al terminar salen LINFOCITOS B (máximo 'maxAllies' entre todos los centros) que te siguen un rato y disparan
    ///   anticuerpos que MARCAN a los gérmenes (no los matan: tú les haces el doble mientras brillan).
    /// </summary>
    public class GerminalCenter : MonoBehaviour
    {
        private enum State { Idle, Making, Off }

        [SerializeField] private float radius = 2f;
        [SerializeField] private int maxAllies = 2;
        [SerializeField] private float allyLife = 15f;
        [SerializeField] private float makeTime = 4f;
        [SerializeField] private float offTime = 10f;
        [SerializeField] private float maxEnergy = 100f;
        [SerializeField] private float drainPerGerm = 14f;
        [SerializeField] private float germRadius = 3f;
        [SerializeField, TextArea] private string message = "CENTRO GERMINAL: aquí se fabrican anticuerpos. Tráele ANTÍGENOS y DEFIÉNDELO mientras trabaja: si los gérmenes se le pegan, se apaga.";

        private static readonly List<AllyLymphocyte> allies = new List<AllyLymphocyte>();
        private static readonly List<GerminalCenter> all = new List<GerminalCenter>();
        public static IReadOnlyList<GerminalCenter> All => all;

        private Transform visual;
        private SpriteRenderer core, halo;
        private readonly List<SpriteRenderer> beads = new List<SpriteRenderer>();
        private State state;
        private float timer, energy, pulse;
        private int batch;
        private bool said, toldDefend;

        public Vector2 Center => (Vector2)transform.position + Vector2.up * 1.6f;
        public bool IsOff => state == State.Off;

        private void OnEnable() => all.Add(this);
        private void OnDisable() => all.Remove(this);

        private void Start()
        {
            energy = maxEnergy;
            visual = new GameObject("Centro").transform;
            visual.SetParent(transform, false);
            Sprite c = CodeSprites.Circle;
            halo = CodeSprites.Add(visual, c, new Color(0.7f, 0.5f, 1f, 0.25f), -20, new Vector2(0f, 1.6f), new Vector2(4.2f, 4.2f));
            CodeSprites.Add(visual, c, new Color(0.2f, 0.1f, 0.35f), -19, new Vector2(0f, 1.6f), new Vector2(3f, 3f));
            CodeSprites.Add(visual, c, new Color(0.75f, 0.6f, 1f), -18, new Vector2(0f, 1.6f), new Vector2(2.8f, 2.8f));
            for (int i = 0; i < 7; i++)
            {
                float a = Mathf.PI * 0.5f - i * Mathf.PI * 2f / 7f;   // de arriba, en el sentido del reloj
                beads.Add(CodeSprites.Add(visual, c, new Color(0.9f, 0.85f, 1f), -17, new Vector2(Mathf.Cos(a) * 0.9f, 1.6f + Mathf.Sin(a) * 0.9f), new Vector2(0.6f, 0.6f)));
            }
            core = CodeSprites.Add(visual, c, new Color(1f, 0.9f, 0.5f), -16, new Vector2(0f, 1.6f), new Vector2(0.8f, 0.8f));
        }

        /// <summary>Le pegan al centro (el pus del Absceso): le baja la energía; en 0 se apaga.</summary>
        public void Hit(float amount)
        {
            if (state == State.Off) return;
            energy -= amount;
            pulse = 1f;
            ParticleFX.Play(ParticleFX.Kind.Hurt, Center, new Color(1f, 0.95f, 0.7f), 10);
            if (energy <= 0f) TurnOff();
        }

        private void TurnOff()
        {
            state = State.Off;
            timer = offTime;
            batch = 0;
            energy = 0f;
            Sfx.EffectAt("Gas_Revienta", Center, 0.8f);
            GameplayEvents.RaiseMessage("¡Apagaron el CENTRO GERMINAL! Tardará unos segundos en volver a funcionar. Lo que fabricaba se perdió.");
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            pulse = Mathf.MoveTowards(pulse, 0f, dt * 2f);
            allies.RemoveAll(a => a == null);
            Animate();

            PlayerController p = PlayerController.Current;
            AntigenSystem sys = AntigenSystem.Current;
            Vector2 center = Center;
            float d = p != null ? Vector2.Distance(p.Position + Vector2.up * 0.9f, center) : 99f;
            if (!said && d < 8f && !string.IsNullOrEmpty(message)) { said = true; GameplayEvents.RaiseMessage(message); }

            switch (state)
            {
                case State.Off:
                    timer -= dt;
                    if (timer <= 0f) { state = State.Idle; energy = maxEnergy; pulse = 1f; }
                    return;
                case State.Making:
                {
                    // Los gérmenes pegados al centro le bajan la energía (y lo frenan).
                    int germs = GermsNear(center);
                    if (germs > 0)
                    {
                        energy -= drainPerGerm * germs * dt;
                        if (!toldDefend)
                        {
                            toldDefend = true;
                            GameplayEvents.RaiseMessage("¡Los gérmenes atacan el CENTRO GERMINAL mientras fabrica! Quítaselos o se apaga.");
                        }
                        if (energy <= 0f) { TurnOff(); return; }
                    }
                    else timer -= dt;
                    if (timer <= 0f) Finish(center);
                    return;
                }
            }

            if (p == null || sys == null || sys.CarriedCount == 0 || d > radius + 0.6f) return;
            batch = sys.Deliver();
            if (batch <= 0) return;
            state = State.Making;
            timer = makeTime;
            pulse = 1f;
            Sfx.EffectAt("Recoger_Capsula", center, 0.7f);
            GameplayEvents.RaiseMessage(batch == 1 ? "Fabricando 1 linfocito B... ¡defiende el centro!" : $"Fabricando {batch} linfocitos B... ¡defiende el centro!");
        }

        private void Finish(Vector2 center)
        {
            state = State.Idle;
            energy = Mathf.Min(maxEnergy, energy + 30f);
            pulse = 1f;
            Sfx.EffectAt("Inmune_Activa", center, 0.9f);
            for (int i = 0; i < batch; i++)
            {
                if (allies.Count >= maxAllies && allies.Count > 0) { if (allies[0] != null) Destroy(allies[0].gameObject); allies.RemoveAt(0); }
                var go = new GameObject("LinfocitoB");
                go.transform.position = center + Random.insideUnitCircle * 0.8f;
                AllyLymphocyte ally = go.AddComponent<AllyLymphocyte>();
                ally.Configure(transform, allyLife, 1.2f, 0f, true, true);
                allies.Add(ally);
            }
            GameplayEvents.RaiseMessage(batch == 1 ? "¡Un LINFOCITO B! Sus ANTICUERPOS marcan a los gérmenes: pégales mientras brillan."
                                                   : $"¡{batch} LINFOCITOS B! Sus ANTICUERPOS marcan a los gérmenes: pégales mientras brillan.");
            batch = 0;
        }

        private int GermsNear(Vector2 center)
        {
            int n = 0;
            foreach (EnemyHealth e in EnemyHealth.Active)
            {
                if (e == null || !e.IsAlive || e.Friendly || e.GetComponent<AbscessBoss>() != null) continue;
                if (Vector2.Distance(e.transform.position, center) < germRadius) n++;
            }
            return n;
        }

        private void Animate()
        {
            if (visual == null) return;
            AntigenSystem sys = AntigenSystem.Current;
            float s = 1f + Mathf.Sin(Time.time * 2f) * 0.03f + pulse * 0.2f;
            // Brilla más cuando llegas con antígenos (para que se note que ahí se entregan).
            if (state == State.Idle && sys != null && sys.CarriedCount > 0) s *= 1f + 0.08f * Mathf.Abs(Mathf.Sin(Time.time * 6f));
            visual.localScale = Vector3.one * s;

            float progress = state == State.Making ? 1f - Mathf.Clamp01(timer / makeTime) : 0f;
            for (int i = 0; i < beads.Count; i++)
            {
                bool lit = state == State.Making ? i < Mathf.CeilToInt(progress * beads.Count) : state == State.Idle;
                beads[i].color = state == State.Off ? new Color(0.35f, 0.3f, 0.4f)
                               : state == State.Making ? (lit ? new Color(1f, 0.95f, 0.5f) : new Color(0.5f, 0.45f, 0.6f))
                               : new Color(0.9f, 0.85f, 1f);
            }
            if (core != null) core.color = state == State.Off ? new Color(0.3f, 0.25f, 0.3f) : new Color(1f, 0.9f, 0.5f);
            if (halo != null)
            {
                // El halo se pone rojo cuando le queda poca energía.
                float e = Mathf.Clamp01(energy / maxEnergy);
                Color h = state == State.Off ? new Color(0.3f, 0.3f, 0.35f, 0.15f) : Color.Lerp(new Color(1f, 0.25f, 0.25f, 0.45f), new Color(0.7f, 0.5f, 1f, 0.25f), e);
                halo.color = h;
            }
        }
    }
}
