using System.Collections.Generic;
using HealingKnight.Core.Combat;
using HealingKnight.Core.Damage;
using HealingKnight.Core.Flow;
using HealingKnight.Core.Progression;
using HealingKnight.Gameplay.Combat;
using HealingKnight.Gameplay.Enemies;
using HealingKnight.Gameplay.Player;
using UnityEngine;

namespace HealingKnight.Gameplay.Level
{
    // Valores estables: la partida guarda un bit por acción demostrada.
    [System.Flags]
    public enum Practice
    {
        None = 0, Aim = 1, Dash = 2, Switch = 4, Match = 8, Parry = 16,
        Racimo = 32, Cadena = 64, Perfora = 128, Onda = 256, Explosiones = 512,
        Charco = 1024, Calma = 2048, Corriente = 4096, Surf = 8192, Flight = 16384, Hide = 32768
    }

    public static class PracticeHistory
    {
        public static bool Knows(Practice action) => action != Practice.None &&
            (GameSession.Save.learnedPractice & (int)action) == (int)action;

        public static void Used(Practice action)
        {
            if (action == Practice.None || Knows(action)) return;
            GameSession.Save.learnedPractice |= (int)action;
            SaveSystem.Write(GameSession.Save);
        }

        public static Practice Style(BombStyle style)
        {
            switch (style)
            {
                case BombStyle.Racimo: return Practice.Racimo;
                case BombStyle.Cadena: return Practice.Cadena;
                case BombStyle.Perfora: return Practice.Perfora;
                case BombStyle.Onda: return Practice.Onda;
                case BombStyle.Explosiones: return Practice.Explosiones;
                case BombStyle.Charco: return Practice.Charco;
                case BombStyle.Calma: return Practice.Calma;
                case BombStyle.Corriente: return Practice.Corriente;
                default: return Practice.None;
            }
        }
    }

    // El suelo de entrada conserva sus plataformas y cámara. La compuerta se abre al demostrar
    // la acción. Las dianas de práctica nunca atacan, dan puntos ni cuentan para las arenas.
    public class PracticeGate : MonoBehaviour, IDamageable
    {
        [System.Flags]
        public enum Lessons { None = 0, Basics = 1, Bombs = 2, Cover = 4 }

        private readonly Queue<Practice> pending = new Queue<Practice>();
        private PlayerController player;
        private Practice current;
        private MedicationData medicine;
        private SpriteRenderer marker, pulse;
        private float beat;
        private bool pulseRunning;
        public Team Team => Team.Enemy;
        public bool IsAlive => current != Practice.None;
        public static PracticeGate Active { get; private set; }
        public bool SuppliesBombs => medicine != null;
        public bool Teaching(Practice action) => current == action;
        private float observeUntil;
        public void BombHit(MedicationData hit)
        {
            if (medicine != hit || PracticeHistory.Knows(current)) return;
            PracticeHistory.Used(current);
            observeUntil = Time.time + 0.8f;
        }

        public static void Create(PlayerController player, Vector2 spawn, Lessons lessons)
        {
            if (lessons == Lessons.None) return;
            var root = new GameObject("Compuerta de práctica");
            root.transform.position = spawn + new Vector2(5f, -spawn.y);
            var gate = root.AddComponent<PracticeGate>();
            gate.player = player;
            if ((lessons & Lessons.Basics) != 0)
            {
                foreach (Practice p in new[] { Practice.Aim, Practice.Dash, Practice.Switch, Practice.Match, Practice.Parry })
                    gate.pending.Enqueue(p);
            }
            if ((lessons & Lessons.Cover) != 0) gate.pending.Enqueue(Practice.Hide);
            if ((lessons & Lessons.Bombs) != 0)
                foreach (MedicationData m in player.Shooter.Loadout)
                    if (m != null) gate.pending.Enqueue(PracticeHistory.Style(m.bombStyle));

            if (!gate.Next()) return;
            Active = gate;
            var wall = root.AddComponent<BoxCollider2D>();
            wall.offset = new Vector2(1.2f, 10f);
            wall.size = new Vector2(0.4f, 22f);
            CodeSprites.Add(root.transform, CodeSprites.Square, new Color(0.1f, 0.82f, 0.8f, 0.6f),
                26, new Vector2(1.2f, 4f), new Vector2(0.25f, 8f));
            gate.marker = CodeSprites.Add(root.transform, CodeSprites.Ring, Color.white, 27, new Vector2(3f, 1.3f), Vector2.one * 1.4f);
            root.AddComponent<Hurtbox>().SetBox(new Vector2(3f, 1.3f), new Vector2(1.1f, 2.5f));
            if ((lessons & Lessons.Bombs) != 0)
                foreach (float x in new[] { 1.8f, 4.3f, 7.2f })
                    PracticeTarget.Create(gate, new Vector2(x, 0f));
            gate.pulse = CodeSprites.Add(root.transform, CodeSprites.Circle, Color.yellow, 28, Vector2.up, Vector2.one * 0.38f);
            gate.pulse.enabled = false;
            if ((lessons & Lessons.Cover) != 0)
            {
                var cover = new GameObject("Pliegue");
                cover.transform.SetParent(root.transform, false);
                cover.transform.localPosition = Vector2.left * 1.2f;
                cover.AddComponent<HidingSpot>().Configure(2.8f, 2f, false, Vector2.zero, 0f);
            }
        }

        private void OnDestroy() { if (Active == this) Active = null; }

        private bool Next()
        {
            while (pending.Count > 0)
            {
                current = pending.Dequeue();
                if (current == Practice.None || PracticeHistory.Knows(current)) continue;
                medicine = null;
                foreach (var m in player.Shooter.Loadout)
                    if (m != null && PracticeHistory.Style(m.bombStyle) == current) medicine = m;
                return true;
            }
            current = Practice.None;
            medicine = null;
            gameObject.SetActive(false);
            Destroy(gameObject);
            return false;
        }

        private bool announced;
        private void Update()
        {
            if (Time.deltaTime <= 0f || player == null || !player.Health.IsAlive) return;
            if (Time.time < observeUntil) return;
            if (PracticeHistory.Knows(current))
            {
                if (!Next()) return;
                announced = false;
                pulse.enabled = pulseRunning = false;
                beat = 0f;
            }
            if (!announced)
            {
                announced = true;
                GameplayEvents.RaisePractice(current, Hint());
                marker.color = medicine != null ? medicine.color : Color.cyan;
            }
            if (current == Practice.Parry) TickPulse();
        }

        private string Hint()
        {
            switch (current)
            {
                case Practice.Aim: return "Fija con {fijar} y dispara con {disparar} a la diana.";
                case Practice.Dash: return "Cruza la marca con un impulso {dash}.";
                case Practice.Switch: return "Cambia de cápsula con {medicamento}.";
                case Practice.Match: return "Diana bacteriana. Elige Antibiótico y dispara con {disparar}.";
                case Practice.Parry: return "Mira al pulso. Cuando crezca y brille, mantén {escudo}.";
                case Practice.Hide: return "Métete en el pliegue y agáchate con {abajo}.";
            }
            string effect;
            switch (current)
            {
                case Practice.Cadena: effect = "salta entre dianas"; break;
                case Practice.Perfora: effect = "atraviesa dianas"; break;
                case Practice.Onda: effect = "barre un área amplia"; break;
                case Practice.Explosiones: effect = "estalla varias veces"; break;
                case Practice.Charco: effect = "deja gel en el suelo"; break;
                case Practice.Calma: effect = "crea un campo protector"; break;
                case Practice.Corriente: effect = "barre el suelo a ambos lados"; break;
                default: effect = "se divide en bombitas"; break;
            }
            return medicine.displayName + " con {medicamento}. Lanza {bomba}: " + effect + ".";
        }

        private void TickPulse()
        {
            const float speed = 3.4f;
            const float contactRadius = 0.7f;
            Vector2 end = player.Motor.Center;
            Vector2 start = (Vector2)marker.transform.position + Vector2.right * 2.3f;
            if (!pulseRunning)
            {
                beat += Time.deltaTime;
                if (beat < 0.6f) return;
                pulse.transform.position = start;
                pulse.enabled = pulseRunning = true;
            }
            pulse.transform.position = Vector2.MoveTowards(pulse.transform.position, end, speed * Time.deltaTime);
            float distance = Vector2.Distance(pulse.transform.position, end);
            bool ready = distance <= contactRadius + speed * player.Config.parryWindow;
            pulse.color = ready ? Color.white : Color.yellow;
            pulse.transform.localScale = Vector3.one * (ready ? 0.65f : 0.38f);
            if (distance > contactRadius) return;
            // Un pulso fallado se disipa sin invocar PlayerHealth.
            player.Shield.TryBlock(DamageInfo.Create(0f, DamageKind.Projectile, Team.Enemy, start));
            pulse.enabled = pulseRunning = false;
            beat = 0f;
        }

        public HitResult ApplyDamage(DamageInfo info)
        {
            if (info.fromBomb && medicine != null && info.medication != null) BombHit(info.medication);
            if (current == Practice.Aim && !info.fromBomb && player.IsLocked && info.kind == DamageKind.Projectile)
                PracticeHistory.Used(Practice.Aim);
            if (current != Practice.Match || info.kind != DamageKind.Projectile || info.medication == null)
                return HitResult.Ignored;
            var result = Bestiary.Load().table.Evaluate(ThreatType.Bacteria, info.medication);
            if (result == Effectiveness.Effective) PracticeHistory.Used(Practice.Match);
            return new HitResult { outcome = result == Effectiveness.Effective ? HitOutcome.Damaged : HitOutcome.Resisted,
                effectiveness = result };
        }
    }
}
