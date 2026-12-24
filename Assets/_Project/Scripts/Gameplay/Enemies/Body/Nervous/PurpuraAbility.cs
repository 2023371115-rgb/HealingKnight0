using System.Collections.Generic;
using HealingKnight.Core.Damage;
using HealingKnight.Gameplay.Audio;
using HealingKnight.Gameplay.Effects;
using HealingKnight.Gameplay.Enemies.Rules;
using HealingKnight.Gameplay.Level;
using UnityEngine;

namespace HealingKnight.Gameplay.Enemies
{
    /// <summary>
    /// N-04 MENINGOCOCO DE LA PÚRPURA (élite del Cerebro). Neisseria meningitidis puede pasar a la sangre en pocas
    /// horas (meningococcemia) y dejar MANCHAS (púrpura) que no se borran al presionarlas: es una URGENCIA.
    ///  - Sus embestidas dejan MANCHAS que se van extendiendo y dañan (zonas peligrosas).
    ///  - Si sigue activo mucho tiempo llama REFUERZOS y crea una zona de COLAPSO CIRCULATORIO (la urgencia avanza).
    ///    Hay que eliminarlo RÁPIDO con ANTIBIÓTICO.
    ///  - Ataques: púrpura, lluvia bacteriana, llamada de refuerzos y expansión de lesiones.
    ///  - NODO: manchas que no desaparecen al presionarlas pueden ser señal de alarma, pero la prueba del vaso NO
    ///    descarta la enfermedad: ante fiebre y manchas, al médico de inmediato.
    /// </summary>
    public class PurpuraAbility : EliteAbility
    {
        private enum Attack { Lluvia, Refuerzos, Expansion, Colapso }

        [SerializeField] private float urgencyTime = 22f;
        [SerializeField] private float collapseDelay = 10f;
        [SerializeField] private int maxSpots = 8;
        [SerializeField] private float spotEvery = 1.2f;

        private readonly List<HazardCloud> spots = new List<HazardCloud>();
        private AttackScheduler scheduler;
        private Attack? pending;
        private float engagedTime, attackTime, lastSpotX = float.NaN;
        private Vector2 pendingSpot;
        private bool urgentAnnounced, collapseAnnounced;

        public float EngagedTime => engagedTime;
        public bool Urgent => engagedTime >= urgencyTime;
        public int SpotsAlive { get { spots.RemoveAll(s => s == null || s.Fading); return spots.Count; } }
        public int ReinforcementsAlive => MinionsAlive;
        public override string StateName => (pending.HasValue ? "Ataque:" + pending.Value : "Embiste") + (Urgent ? " (URGENCIA)" : "");

        private static readonly Color Purpura = new Color(0.62f, 0.08f, 0.3f);
        private static readonly Color Collapse = new Color(0.25f, 0.05f, 0.2f);

        public override void Begin()
        {
            scheduler = NewScheduler(2f);
            scheduler.Add((int)Attack.Lluvia, 1f, AttackCooldown("lluvia", 5f));
            scheduler.Add((int)Attack.Expansion, 0.8f, AttackCooldown("expansion", 8f), () => SpotsAlive >= 2);
            scheduler.Add((int)Attack.Refuerzos, 1.3f, AttackCooldown("refuerzos", 14f), () => Urgent && MinionsAlive < Tuning.summonCount + 1);
            scheduler.Add((int)Attack.Colapso, 1f, AttackCooldown("colapso", 12f), () => engagedTime >= urgencyTime + collapseDelay && HazardCloud.Count("colapso", this) == 0);
        }

        public override void Tick(float dt)
        {
            if (!Alive) return;
            engagedTime += dt;
            LeaveSpots();
            Meters.SetBar("urgencia", Mathf.Clamp01(engagedTime / urgencyTime), engagedTime >= urgencyTime ? StatusColors.Contraindicated : StatusColors.Warning, true);
            Meters.SetIcon("urgencia", Urgent, StatusColors.Contraindicated, "!!");
            if (Urgent && !urgentAnnounced)
            {
                urgentAnnounced = true;
                Say("¡URGENCIA! Lleva mucho tiempo activo: la infección avanza y llegan REFUERZOS. Con el meningococo cada minuto cuenta.");
            }
            if (pending.HasValue) { RunPending(dt); return; }
            Host.SetBrainActive(true);   // su IA de siempre: se agazapa y cruza a toda velocidad
            scheduler.Tick(dt);
            if (!scheduler.Ready || !PlayerAlive) return;
            int id = scheduler.Pick(Urgent ? 0.75f : 1f);
            if (id >= 0) StartAttack((Attack)id);
        }

        /// <summary>Al embestir deja manchas en el piso que se extienden.</summary>
        private void LeaveSpots()
        {
            bool charging = Motor != null && Mathf.Abs(Motor.Velocity.x) > (Health.Data != null ? Health.Data.moveSpeed * 1.6f : 6f) && Motor.IsGrounded;
            if (!charging) return;
            float x = transform.position.x;
            if (!float.IsNaN(lastSpotX) && Mathf.Abs(x - lastSpotX) < spotEvery) return;
            lastSpotX = x;
            SpawnSpot(new Vector2(x, GroundY));
        }

        /// <summary>Mancha de púrpura (pública para las pruebas).</summary>
        public HazardCloud SpawnSpot(Vector2 at)
        {
            if (SpotsAlive >= maxSpots)
            {
                HazardCloud oldest = spots[0];
                spots.RemoveAt(0);
                if (oldest != null) oldest.Clear();
            }
            HazardCloud s = HazardCloud.Spawn("purpura", HazardCloud.Shape.FloorPatch, at, new Vector2(0.5f, 0.25f), Purpura,
                AttackDamage("purpura", 4f), 1f, 0f, this).Grow(0.12f, 1.6f);
            spots.Add(s);
            Own(s);
            SayOnce("manchas", "Deja MANCHAS que se extienden (púrpura). En la vida real, manchas que NO se borran al presionarlas son señal de alarma: ¡al médico de inmediato!");
            return s;
        }

        private void StartAttack(Attack a)
        {
            Host.SetBrainActive(false);
            if (Motor != null) Motor.SetHorizontalVelocity(0f);
            pending = a;
            attackTime = 0f;
            float w = AttackWindup(Key(a), Tuning.windup);
            switch (a)
            {
                case Attack.Lluvia:
                    for (int i = 0; i < 3; i++) Own(Telegraph.Column(Host.ClampToArena(PlayerX + (i - 1) * 1.8f), GroundY, 8f, 1f, w, Purpura));
                    break;
                case Attack.Colapso:
                    pendingSpot = new Vector2(Host.ClampToArena(PlayerX), GroundY);
                    Own(Telegraph.Circle(pendingSpot + Vector2.up * 0.5f, 3f, w + 0.4f, Collapse));
                    break;
                default:
                    Own(Telegraph.Mark(transform, new Vector2(0f, Host.BarTop + 0.9f), w, a == Attack.Refuerzos ? StatusColors.Contraindicated : Purpura, "!"));
                    break;
            }
        }

        private static string Key(Attack a) => a == Attack.Lluvia ? "lluvia" : a == Attack.Refuerzos ? "refuerzos" : a == Attack.Expansion ? "expansion" : "colapso";

        private void RunPending(float dt)
        {
            attackTime += dt;
            Attack a = pending.Value;
            float w = AttackWindup(Key(a), Tuning.windup) + (a == Attack.Colapso ? 0.4f : 0f);
            if (attackTime < w) return;
            switch (a)
            {
                case Attack.Lluvia:
                    int n = AttackCount("lluvia", 9);
                    for (int i = 0; i < n; i++)
                    {
                        float x = Host.ClampToArena(PlayerX + (i % 3 - 1) * 1.8f + Random.Range(-0.5f, 0.5f));
                        Own(PathogenShot.Fire(new Vector2(x, GroundY + 8.5f + (i / 3) * 1.2f), new Vector2(0f, -2f), AttackDamage("lluvia", 6f), new Color(0.95f, 0.45f, 0.65f), 0.26f, 12f, 3f));
                    }
                    break;
                case Attack.Refuerzos:
                    for (int i = 0; i < Tuning.summonCount; i++)
                    {
                        float side = i % 2 == 0 ? -1f : 1f;
                        SpawnMinion(new Vector2(Host.ClampToArena(transform.position.x + side * 2f), GroundY + 0.5f), Tuning.summonCount + 1, new Vector2(side * 3f, 5f));
                    }
                    SayOnce("refuerzos", "¡Llamó REFUERZOS! Cuanto más tarda el tratamiento, peor: elimínalo rápido.");
                    break;
                case Attack.Expansion:
                    foreach (HazardCloud s in spots) if (s != null && !s.Fading) s.Expand(1.5f, 2.2f);
                    SayOnce("expansion", "¡Las lesiones se EXTIENDEN de golpe!");
                    break;
                case Attack.Colapso:
                    HazardCloud c = HazardCloud.Spawn("colapso", HazardCloud.Shape.FloorPatch, pendingSpot, new Vector2(3f, 2.2f), Collapse,
                        AttackDamage("colapso", 3f), 0.6f, Tuning.effectDuration + 4f, this);
                    Own(c);
                    if (!collapseAnnounced)
                    {
                        collapseAnnounced = true;
                        Say("¡Zona de COLAPSO CIRCULATORIO! La infección en la sangre puede bajar la presión de golpe (choque). Sal de ahí.");
                    }
                    break;
            }
            pending = null;
            scheduler.Delay(Tuning.recovery);
        }

        protected override void OnDied()
        {
            foreach (HazardCloud s in spots) if (s != null) s.Clear(0.8f);
            spots.Clear();
            HazardCloud.ClearTagged("colapso", transform.position, 0f);
            Say(profile != null && !string.IsNullOrEmpty(profile.lesson) ? profile.lesson :
                "Ojo: la 'prueba del vaso' NO descarta la enfermedad. Fiebre con manchas o rigidez de cuello = urgencia médica. Hay vacunas contra el meningococo.");
        }
    }
}
