using System.Collections.Generic;
using HealingKnight.Core.Damage;
using HealingKnight.Gameplay.Effects;
using HealingKnight.Gameplay.Player;
using UnityEngine;

namespace HealingKnight.Gameplay.Final
{
    /// <summary>
    /// MANCHA DE NECROSIS (fase 4: el Homúnculo se muere por dentro y el tejido muerto se extiende). Primero burbujea
    /// un momento (aviso, todavía no duele); luego daña mientras estés parado encima y CRECE poco a poco, así la arena
    /// se va achicando. Al final se seca y desaparece.
    /// </summary>
    public class NecrosisPatch : MonoBehaviour
    {
        private static readonly List<NecrosisPatch> all = new List<NecrosisPatch>();
        public static int Count => all.Count;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => all.Clear();

        /// <summary>Se secan todas (rápido): al reaparecer o al llegar la Fórmula Omega.</summary>
        public static void ClearAll()
        {
            foreach (NecrosisPatch p in all) if (p != null) p.life = Mathf.Min(p.life, 0.4f);
        }

        private const float WarnTime = 0.8f;
        private float width, startWidth, maxWidth, growTime, life, maxLife, damage, age, tick, emit;
        private readonly List<SpriteRenderer> blobs = new List<SpriteRenderer>();
        private SpriteRenderer rim;

        public static NecrosisPatch Spawn(Vector2 floorPoint, float startWidth, float maxWidth, float growTime, float life, float damage)
        {
            var go = new GameObject("Necrosis");
            go.transform.position = new Vector3(floorPoint.x, floorPoint.y, 0f);
            var n = go.AddComponent<NecrosisPatch>();
            n.width = n.startWidth = startWidth;
            n.maxWidth = Mathf.Max(startWidth, maxWidth);
            n.growTime = Mathf.Max(0.1f, growTime);
            n.life = n.maxLife = life;
            n.damage = damage;
            n.Build();
            return n;
        }

        /// <summary>¿Está el punto (los pies) encima de alguna mancha que ya duele? (para no poner orbes adentro, por ejemplo)</summary>
        public static bool Covers(float x)
        {
            foreach (NecrosisPatch p in all)
                if (p != null && p.age > WarnTime && Mathf.Abs(x - p.transform.position.x) <= p.width * 0.5f) return true;
            return false;
        }

        private void OnEnable() => all.Add(this);
        private void OnDisable() => all.Remove(this);

        private void Build()
        {
            rim = CodeSprites.Add(transform, CodeSprites.Glow, new Color(0.7f, 0.25f, 0.85f, 0.6f), 1, new Vector2(0f, 0.05f), new Vector2(1f, 0.5f), "Orilla");
            for (int i = 0; i < 5; i++)
                blobs.Add(CodeSprites.Add(transform, CodeSprites.Circle, FinalFX.Necrosis, 2, Vector2.zero, Vector2.one, "Mancha"));
            Layout(0f);
            Audio.BossSfx.At(HomunculusBoss.Bank, "Necrosis", transform.position, 0.6f);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            age += dt;
            life -= dt;
            if (life <= 0f) { Destroy(gameObject); return; }
            bool armed = age > WarnTime;
            if (armed) width = Mathf.Lerp(startWidth, maxWidth, Mathf.Clamp01((age - WarnTime) / growTime));
            float fadeIn = Mathf.Clamp01(age / WarnTime);
            float fadeOut = Mathf.Clamp01(life / 0.6f);
            Layout(armed ? fadeOut : fadeIn * 0.5f);

            emit -= dt;
            if (emit <= 0f)
            {
                emit = armed ? 0.18f : 0.08f;
                Vector2 at = (Vector2)transform.position + new Vector2(Random.Range(-width * 0.45f, width * 0.45f), 0.12f);
                ParticleFX.Play(ParticleFX.Kind.Heal, at, new Color(0.45f, 0.15f, 0.55f), 1);   // burbujas que suben
            }

            if (!armed) return;
            if (tick > 0f) { tick -= dt; return; }
            PlayerController player = FinalFX.AlivePlayer;
            if (player == null) return;
            Vector2 feet = player.Position;
            float y = transform.position.y;
            if (Mathf.Abs(feet.x - transform.position.x) > width * 0.5f || feet.y > y + 0.45f || feet.y < y - 0.6f) return;
            tick = 0.5f;
            DamageInfo info = DamageInfo.Create(damage, DamageKind.Environment, Team.Enemy, transform.position);
            info.blockable = false;
            if (player.Health.ApplyDamage(info).outcome == HitOutcome.Damaged) Audio.BossSfx.At(HomunculusBoss.Bank, "Quema", feet, 0.7f);
            ParticleFX.Play(ParticleFX.Kind.Hurt, feet + Vector2.up * 0.3f, new Color(0.4f, 0.1f, 0.4f), 6);
        }

        private void Layout(float alpha)
        {
            float t = Time.time;
            for (int i = 0; i < blobs.Count; i++)
            {
                float k = (i + 0.5f) / blobs.Count;
                float x = (k - 0.5f) * width * 0.8f;
                float w = width * 0.36f * (1f + Mathf.Sin(t * 2f + i * 1.7f) * 0.06f);
                blobs[i].transform.localPosition = new Vector3(x, 0.04f, 0f);
                blobs[i].transform.localScale = new Vector3(w, 0.32f + (i % 2) * 0.08f, 1f);
                Color c = FinalFX.Necrosis; c.a = 0.95f * alpha; blobs[i].color = c;
            }
            if (rim != null)
            {
                rim.transform.localScale = new Vector3(width * 1.25f, 0.55f, 1f);
                float pulse = age < WarnTime ? 0.5f + Mathf.Sin(t * 20f) * 0.5f : 0.35f;
                rim.color = new Color(0.7f, 0.25f, 0.85f, pulse * Mathf.Max(alpha, 0.3f) * (life > 0.6f ? 1f : life / 0.6f));
            }
        }
    }
}
