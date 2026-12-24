using HealingKnight.Core.Damage;
using HealingKnight.Gameplay.Audio;
using HealingKnight.Gameplay.Effects;
using HealingKnight.Gameplay.Enemies.Rules;
using HealingKnight.Gameplay.Flight;
using HealingKnight.Gameplay.Level;
using UnityEngine;

namespace HealingKnight.Gameplay.Enemies
{
    /// <summary>
    /// C-03 COXSACKIE (élite del Corazón). Enterovirus que puede inflamar el músculo del corazón (MIOCARDITIS) y causar
    /// ARRITMIAS. Aquí altera el ritmo del nivel (Heartbeat) y con él las plataformas de músculo cardiaco:
    ///  - Alterna RITMO ESTABLE (¡ataca ahora: recibe más daño!) con una arritmia avisada: latido prematuro, latido
    ///    débil (las plataformas pierden altura), taquicardia o fibrilación temporal (CardiacRhythmRules).
    ///  - Dispara viriones al ritmo de los latidos alterados.
    ///  - Al NEUTRALIZARLO el ritmo vuelve a la NORMALIDAD (se restauran los valores originales del latido).
    /// </summary>
    public class CoxsackieAbility : EliteAbility
    {
        [SerializeField] private float stableDamageBonus = 1.5f;
        [SerializeField] private float arrhythmiaDamage = 0.5f;

        private CardiacRhythmRules rules;
        private Heartbeat beat;
        private float savedTachy, savedIrregular, savedStrength = 1f, earlyTimer, warnShown = -1f;
        private bool saved, subscribed;
        private Transform ecg;

        public CardiacRhythmRules Rules => rules;
        public bool RhythmRestored { get; private set; }
        public override string StateName => rules != null ? rules.Current.ToString() + (rules.InTelegraph ? " (avisa " + rules.Upcoming + ")" : "") : "Esperando";

        private static readonly Color Virus = new Color(0.95f, 0.55f, 0.45f);

        public override void Begin()
        {
            rules = new CardiacRhythmRules(GetHashCode() & 0x7fffffff)
            {
                StableDuration = AttackCooldown("estable", 3.5f),
                ArrhythmiaDuration = AttackCooldown("arritmia", 4f),
                TelegraphTime = AttackWindup("arritmia", 1.2f)
            };
            rules.Changed += Apply;
            ecg = new GameObject("ECG").transform;
            ecg.SetParent(transform, false);
            ecg.localPosition = new Vector3(0f, Host.BarTop + 1.2f, 0f);
            for (int i = 0; i < 7; i++)
                CodeSprites.Add(ecg, CodeSprites.Square, new Color(0.4f, 1f, 0.5f, 0.9f), 50, new Vector2(-0.6f + i * 0.2f, 0f), new Vector2(0.18f, 0.05f), "Trazo" + i);
            ecg.gameObject.SetActive(false);
        }

        /// <summary>Toma el latido del nivel y guarda sus valores para restaurarlos después (público para las pruebas).</summary>
        public void Attach(Heartbeat heartbeat)
        {
            if (heartbeat == null || saved) return;
            beat = heartbeat;
            savedTachy = beat.Tachycardia;
            savedIrregular = beat.Irregular;
            savedStrength = beat.Strength;
            saved = true;
            RhythmRestored = false;
            if (!subscribed) { Heartbeat.Beat += OnBeat; subscribed = true; }
        }

        public override void Tick(float dt)
        {
            if (!Alive) return;
            if (!saved) Attach(Heartbeat.Current);
            if (!rules.Running && !rules.Neutralized) rules.Begin();
            rules.Tick(dt);
            UpdateTelegraph();
            if (rules.Current == CardiacRhythmRules.Mode.Premature)
            {
                earlyTimer -= dt;
                if (earlyTimer <= 0f) { earlyTimer = 1.3f; if (beat != null) beat.TriggerEarlyBeat(0.2f); }
            }
            Meters.SetIcon("estable", rules.StableWindow, StatusColors.Vulnerable, "!");
            Meters.SetIcon("arritmia", !rules.StableWindow, StatusColors.Inflammation, "~");
            Host.SetBrainActive(true);
            HurtPlayer(Center, 0.7f, AttackDamage("contacto", 7f), 5f);
        }

        public override float DamageScale(DamageInfo info) =>
            rules == null || rules.StableWindow ? stableDamageBonus : arrhythmiaDamage;

        protected override void OnHit(DamageInfo info, HitResult result)
        {
            if (info.sourceTeam != Team.Player || rules == null) return;
            if (rules.StableWindow) SayOnce("estable", "¡Bien! En el RITMO ESTABLE le entra más daño. Durante la arritmia casi no le haces nada.");
            else SayOnce("arritmia", "Durante la arritmia se protege. Espera el ritmo ESTABLE (la marca amarilla) para atacar.");
        }

        /// <summary>Lleva el modo de arritmia al latido del nivel.</summary>
        private void Apply(CardiacRhythmRules.Mode mode)
        {
            if (beat == null) return;
            CardiacRhythmRules.Effect e = CardiacRhythmRules.EffectOf(mode);
            if (mode == CardiacRhythmRules.Mode.Normal) { RestoreRhythm(); return; }
            beat.Tachycardia = savedTachy + e.ExtraBpm;
            beat.Irregular = Mathf.Max(savedIrregular, e.Irregular);
            beat.Strength = savedStrength * e.Strength;
            if (e.EarlyBeat) { beat.TriggerEarlyBeat(0.2f); earlyTimer = 1.3f; }
            switch (mode)
            {
                case CardiacRhythmRules.Mode.Premature: SayOnce("prematuro", "¡LATIDO PREMATURO! El corazón late antes de tiempo: las plataformas suben de sorpresa."); break;
                case CardiacRhythmRules.Mode.Weak: SayOnce("debil", "¡LATIDO DÉBIL! El músculo inflamado empuja menos: las plataformas casi no suben."); break;
                case CardiacRhythmRules.Mode.Tachycardia: SayOnce("taqui", "¡TAQUICARDIA! El corazón late muy rápido."); break;
                case CardiacRhythmRules.Mode.Fibrillation: SayOnce("fibri", "¡FIBRILACIÓN! Late desordenado y sin fuerza. Aguanta: ya viene el ritmo estable."); break;
            }
        }

        /// <summary>Devuelve el latido a como estaba antes del Coxsackie.</summary>
        public void RestoreRhythm()
        {
            if (beat != null && saved)
            {
                beat.Tachycardia = savedTachy;
                beat.Irregular = savedIrregular;
                beat.Strength = savedStrength;
            }
            RhythmRestored = true;
        }

        private void UpdateTelegraph()
        {
            if (ecg == null) return;
            bool warn = rules.InTelegraph;
            ecg.gameObject.SetActive(warn || !rules.StableWindow);
            for (int i = 0; i < ecg.childCount; i++)
            {
                Transform t = ecg.GetChild(i);
                float spike = !rules.StableWindow ? Mathf.Sin(Time.time * 20f + i * 1.7f) * 0.25f : (i == 3 ? Mathf.Abs(Mathf.Sin(Time.time * 8f)) * 0.3f : 0f);
                t.localPosition = new Vector3(t.localPosition.x, spike, 0f);
            }
            if (warn && warnShown < 0f)
            {
                warnShown = 1f;
                Own(Telegraph.Mark(transform, new Vector2(0f, Host.BarTop + 1.9f), rules.TimeLeft, StatusColors.Warning, "~"));
            }
            if (!warn) warnShown = -1f;
        }

        /// <summary>Dispara un virión en cada latido mientras hay arritmia.</summary>
        private void OnBeat(int count)
        {
            if (!Alive || rules == null || rules.StableWindow || !PlayerAlive || !Host.IsEngaged) return;
            Own(PathogenShot.Fire(Center, DirToPlayer(Center) * 7f, AttackDamage("virion", 5f), Virus, 0.26f));
        }

        protected override void OnDied()
        {
            rules?.Neutralize();
            RestoreRhythm();
            Sfx.Effect("Latido_Lub", 0.7f);
            Say(profile != null && !string.IsNullOrEmpty(profile.lesson) ? profile.lesson :
                "El ritmo volvió a la normalidad. La miocarditis viral suele mejorar con reposo y vigilancia; por eso tras una infección fuerte no se hace ejercicio intenso hasta que el médico lo indique.");
        }

        protected override void OnCleanup()
        {
            if (subscribed) { Heartbeat.Beat -= OnBeat; subscribed = false; }
            RestoreRhythm();
        }
    }
}
